// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Adds, replaces and removes the fixed Bearer token of an in-process HTTPS server, the account
// whose user name is empty, and checks after each step which tokens it accepts.
// Run: dotnet run rotate-token.cs [-- rotate|refusals|recorded|reopen|anonymous]
//   rotate    add, replace and remove the token (the default)
//   refusals  a second Add, then SetPassword and Remove with no token set
//   recorded  look for the token in the recorded exchanges
//   reopen    remove the token, then ResetAsync
//   anonymous the same server started with AllowAnonymous
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Options.Authentication;
using Curl.Api.Options.Http;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

string mode = args.Length > 0 ? args[0] : "rotate";

// An HTTPS server with no account, its own throwaway certificate, and a record of what it judged.
var log = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    SelfSigned = true,
    AllowAnonymous = mode == "anonymous",
    RecordExchanges = true,
    Log = TextWriter.Synchronized(log),
    LogLevel = LogLevel.Info,
};
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
string helloUrl = server.BoundUrls[0] + "hello.txt";
byte[] serverCertificate = Encoding.ASCII.GetBytes(server.SelfSignedCertificatePem!);
var trustTheServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = serverCertificate },
};

switch (mode)
{
    case "refusals":
        await PrintRefusalsAsync();
        return 0;
    case "recorded":
        await PrintWhereTheTokenWasRecordedAsync();
        return 0;
    case "reopen":
        await PrintReopeningByResetAsync();
        return 0;
    case "anonymous":
        await PrintAnonymousLoginsAsync();
        return 0;
}

// 1. With no account the server needs no login. Adding the token closes it.
Console.WriteLine($"no token, no account: {await GetAsync(null)}");
server.Accounts.Add("", "token-one");
Console.WriteLine($"no token: {await GetAsync(null)}");
Console.WriteLine($"token-one: {await GetAsync("token-one")}");

// 2. Replace it: the old token is refused from the next request on.
server.Accounts.SetPassword("", "token-two");
Console.WriteLine($"token-one: {await GetAsync("token-one")}");
Console.WriteLine($"token-two: {await GetAsync("token-two")}");

// 3. What the server judged: every token login is the account "bearer token", never the token.
PrintJudgedLogins();

// 4. Remove it: the old token is refused, and the server, with no account left, still asks for a login.
Console.WriteLine($"Remove: {server.Accounts.Remove("")}");
Console.WriteLine($"HasAccounts: {server.Accounts.HasAccounts}");
Console.WriteLine($"token-two: {await GetAsync("token-two")}");
Console.WriteLine($"no token: {await GetAsync(null)}");
PrintNoAccountLeftWarning();
bool isEitherTokenInTheLog = LogContains("token-one") || LogContains("token-two");
Console.WriteLine($"tokens in the log: {isEitherTokenInTheLog}");
return 0;

async Task PrintRefusalsAsync()
{
    server.Accounts.Add("", "token-one");
    Console.WriteLine($"Add again: {Refusal(() => server.Accounts.Add("", "token-two"))}");
    Console.WriteLine($"token-one: {await GetAsync("token-one")}");
    server.Accounts.Remove("");
    Console.WriteLine($"Remove, none set: {server.Accounts.Remove("")}");
    Console.WriteLine($"SetPassword, none set: {Refusal(() => server.Accounts.SetPassword("", "token-two"))}");
}

async Task PrintWhereTheTokenWasRecordedAsync()
{
    server.Accounts.Add("", "token-one");
    Console.WriteLine($"token-one: {await GetAsync("token-one")}");
    bool isRecorded = server.Exchanges.Any(SentTokenOne);
    Console.WriteLine($"token in the recorded exchanges: {isRecorded}");
    Console.WriteLine($"token in the log: {LogContains("token-one")}");
}

static bool SentTokenOne(SurlExchangeRecord exchange)
{
    string received = Encoding.Latin1.GetString(exchange.Received);
    return received.Contains("Authorization: Bearer token-one");
}

async Task PrintReopeningByResetAsync()
{
    server.Accounts.Add("", "token-one");
    server.Accounts.Remove("");
    Console.WriteLine($"no token, removed: {await GetAsync(null)}");
    await server.ResetAsync(CancellationToken.None);
    Console.WriteLine($"no token, reset: {await GetAsync(null)}");
}

async Task PrintAnonymousLoginsAsync()
{
    server.Accounts.Add("", "token-one");
    Console.WriteLine($"no token: {await GetAsync(null)}");
    Console.WriteLine($"wrong token: {await GetAsync("wrong")}");
}

void PrintJudgedLogins()
{
    var everyLogin = new SurlEventQuery { Kind = SurlEventKind.LoginJudged };
    IEnumerable<LoginJudgedEvent> judgedLogins = server
        .FindEvents(everyLogin)
        .Cast<LoginJudgedEvent>();
    foreach (LoginJudgedEvent login in judgedLogins)
    {
        string verdict = login.IsAccepted ? "accepted" : "refused";
        Console.WriteLine($"judged: {login.Mechanism} {login.Account} {verdict}");
    }
}

void PrintNoAccountLeftWarning()
{
    string warning = log
        .ToString()
        .Split('\n')
        .Single(line => line.Contains("account left"));
    Console.WriteLine(warning.TrimEnd());
}

bool LogContains(string text) => log.ToString().Contains(text);

// A GET over HTTPS, with the token as a Bearer header or with none; the status code.
async Task<int> GetAsync(string? token)
{
    var request = new CurlRequest(HttpMethod.Get, helloUrl) { Tls = trustTheServerCertificate };
    if (mode == "recorded")
    {
        // HTTP/1.1, so the recorded headers are readable text; HTTP/2 compresses them.
        request = request with { Http = new CurlHttpOptions { HttpVersion = HttpVersion.Http11 } };
    }

    if (token is not null)
    {
        request = request with
        {
            Authentication = new CurlAuthenticationOptions
            {
                XOAuth2Bearer = token,
                HttpAuthentication = HttpAuthenticationMethods.Bearer,
            },
        };
    }

    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
    return response.StatusCode;
}

// The type of the exception a call throws, or "no exception".
static string Refusal(Action call)
{
    try
    {
        call();
        return "no exception";
    }
    catch (ArgumentException refused)
    {
        return refused.GetType().Name;
    }
}
