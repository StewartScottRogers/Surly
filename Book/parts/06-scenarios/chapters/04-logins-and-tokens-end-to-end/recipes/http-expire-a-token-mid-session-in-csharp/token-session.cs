// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Tests a client that keeps a Bearer token between calls against an in-process registry: the
// test revokes every token between two calls, and the client must see 401, log in again for a new
// token and retry once. Then it waits for the logins the server recorded.
// Run: dotnet run token-session.cs [-- <mode>]
//   (no argument)  two calls with a revocation between them
//   steady         two calls, no revocation
//   broken         a fault answers every API call 401, even after a new login
//   guess          the client starts with a stale token and a wrong password
//   endpoint       what the token endpoint answers, and a call with no token
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using System.Text.Json;
using Curl.Api;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Protocol.Abstractions;

string mode = args.Length > 0 ? args[0] : "";

// The server: a registry over TLS, whose token endpoint issues a new token at every login.
var options = new SurlServerOptions
{
    ListenUrls = { "oci://127.0.0.1:0" },
    SelfSigned = true,
    Accounts = { new SurlAccount("app", "s3cret") },
    RecordExchanges = true,
};
if (mode == "broken")
{
    options.Faults.Add(SurlFault.ProtocolError("401 UNAUTHORIZED") with { Scheme = "oci", Path = "/v2/" });
}

await using SurlServer server = await SurlServer.StartAsync(options);
string baseUrl = $"https://127.0.0.1:{server.BoundUrl.Port}/";

// The client trusts exactly the certificate the server made, so verification stays on.
var trustTheServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = Encoding.ASCII.GetBytes(server.SelfSignedCertificatePem!) },
};
await using CurlClient curl = CurlClient.Create();

bool isGuessing = mode == "guess";
string password = isGuessing ? "guess" : "s3cret";
var client = new TokenClient(curl, trustTheServerCertificate, baseUrl, "app", password)
{
    Token = isGuessing ? "tok-from-yesterday" : null,
};

if (mode == "endpoint")
{
    await ShowTheTokenEndpointAsync();
    return 0;
}

int exitCode = await client.CallAsync();
bool shouldCallTwice = mode is "" or "steady";
if (exitCode == 0 && shouldCallTwice)
{
    if (mode == "")
    {
        await server.ResetAsync();
        Console.WriteLine("reset: every token revoked");
    }

    exitCode = await client.CallAsync();
}

await WaitForEveryLoginAsync();
PrintRecordedLogins();
return exitCode;

// What the token endpoint answers, and what a call with no token gets.
async Task ShowTheTokenEndpointAsync()
{
    var basicLogin = new CurlAuthenticationOptions
    {
        UserName = "app",
        Password = "s3cret",
        HttpAuthentication = HttpAuthenticationMethods.Basic,
    };
    (CurlResponse _, string tokenAnswer) = await GetAsync("token?service=surl", basicLogin);
    using (JsonDocument answer = JsonDocument.Parse(tokenAnswer))
    {
        Console.WriteLine($"token endpoint: expires_in {answer.RootElement.GetProperty("expires_in")}");
    }

    (CurlResponse callWithNoToken, string _) = await GetAsync("v2/", null);
    string challenge = callWithNoToken.Headers
        .First(header => header.Key.Equals("WWW-Authenticate", StringComparison.OrdinalIgnoreCase))
        .Value;
    Console.WriteLine($"no token: {callWithNoToken.StatusCode} {challenge}");
}

// The logins the server judged: wait, at most 10 seconds each, for as many as were made.
async Task WaitForEveryLoginAsync()
{
    long lastSequence = 0;
    for (int loginNumber = 0; loginNumber < client.LoginCount; loginNumber++)
    {
        var nextLogin = new SurlEventQuery { Kind = SurlEventKind.LoginJudged, AfterSequence = lastSequence };
        SurlEvent judged = await server.WaitForEventAsync(nextLogin, TimeSpan.FromSeconds(10));
        lastSequence = judged.Sequence;
    }
}

void PrintRecordedLogins()
{
    IEnumerable<LoginJudgedEvent> judgedLogins = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged })
        .Cast<LoginJudgedEvent>();
    foreach (LoginJudgedEvent login in judgedLogins)
    {
        string verdict = login.IsAccepted ? "accepted" : "refused";
        Console.WriteLine($"recorded: {login.Account} {login.Mechanism} {verdict}");
    }
}

async Task<(CurlResponse Response, string Body)> GetAsync(string path, CurlAuthenticationOptions? login)
{
    var request = new CurlRequest(HttpMethod.Get, baseUrl + path)
    {
        Tls = trustTheServerCertificate,
        Authentication = login,
    };
    CurlResponse response = await curl.SendAsync(request, CancellationToken.None);
    await using Stream bodyStream = response.Body;
    string body = await new StreamReader(bodyStream).ReadToEndAsync();
    return (response, body);
}

// The client under test: it keeps its token; with none it logs in for one, and when a call is
// answered 401 it logs in again for a new token and retries the call once.
sealed class TokenClient(CurlClient curl, CurlTlsOptions trust, string baseUrl, string user, string password)
{
    public string? Token { get; set; }

    public int LoginCount { get; private set; }

    public async Task<int> CallAsync()
    {
        if (Token is null && !await LoginAsync())
        {
            return 1;
        }

        int status = await SendAsync();
        Console.WriteLine($"call: {status}");
        if (status != 401)
        {
            return status == 200 ? 0 : 1;
        }

        if (!await LoginAsync())
        {
            return 1;
        }

        int retryStatus = await SendAsync();
        Console.WriteLine($"retry: {retryStatus}");
        return retryStatus == 200 ? 0 : 1;
    }

    // GET /token with Basic: the JSON answer's token, or false when the login is refused.
    async Task<bool> LoginAsync()
    {
        LoginCount++;
        var tokenRequest = new CurlRequest(HttpMethod.Get, baseUrl + "token?service=surl")
        {
            Tls = trust,
            Authentication = new CurlAuthenticationOptions
            {
                UserName = user,
                Password = password,
                HttpAuthentication = HttpAuthenticationMethods.Basic,
            },
        };
        CurlResponse response = await curl.SendAsync(tokenRequest, CancellationToken.None);
        await using Stream body = response.Body;
        if (response.StatusCode != 200)
        {
            Console.WriteLine($"login: {response.StatusCode}");
            return false;
        }

        using JsonDocument answer = await JsonDocument.ParseAsync(body);
        string? previousToken = Token;
        Token = answer.RootElement.GetProperty("token").GetString();
        Console.WriteLine(DescribeLogin(previousToken));
        return true;
    }

    string DescribeLogin(string? previousToken)
    {
        if (previousToken is null)
        {
            return "login: token issued";
        }

        return previousToken == Token ? "login: same token" : "login: new token";
    }

    // The API call with the kept token as a Bearer token: the status.
    async Task<int> SendAsync()
    {
        var apiRequest = new CurlRequest(HttpMethod.Get, baseUrl + "v2/")
        {
            Tls = trust,
            Authentication = new CurlAuthenticationOptions
            {
                XOAuth2Bearer = Token,
                HttpAuthentication = HttpAuthenticationMethods.Bearer,
            },
        };
        CurlResponse response = await curl.SendAsync(apiRequest, CancellationToken.None);
        await using Stream body = response.Body;
        return response.StatusCode;
    }
}
