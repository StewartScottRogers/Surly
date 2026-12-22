// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An in-process SFTP server that refuses the first login attempts, and an upload that retries a
// refused login once. Prints each try, what the server stored and every login it judged.
// Run: dotnet run deploy-with-retry.cs [-- retry|no-retry|one-attempt|wrong-password]
//   retry          refuse two attempts; the client retries a refused login once (the default)
//   no-retry       the same server; the client tries once
//   one-attempt    refuse one attempt; the client tries once
//   wrong-password refuse two attempts; the client retries once with a wrong password
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Text;
using Curl.Api;
using Curl.Api.Codes;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Curl.Api.Options.Tls;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "retry";
bool isWrongPassword = scenario == "wrong-password";
bool shouldRetryOnce = scenario is "retry" or "wrong-password";
int refusalCount = scenario == "one-attempt" ? 1 : 2;

// surl --throwaway-hostkey -u alice:s3cret --allow-uploads --fault "refuse-login;times=N" sftp://127.0.0.1:0
var options = new SurlServerOptions
{
    ListenUrls = { "sftp://127.0.0.1:0" },
    ThrowawayHostKey = true,
    Accounts = { new SurlAccount("alice", "s3cret") },
    AllowUploads = true,
    RecordExchanges = true,
};
options.Faults.Add(SurlFault.RefuseLogin() with { Times = refusalCount });
await using SurlServer server = await SurlServer.StartAsync(options);

// curl -k -u alice:s3cret -T release.txt sftp://.../release.txt
await using CurlClient client = CurlClient.Create();
string password = isWrongPassword ? "wrong" : "s3cret";
var upload = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}release.txt")
{
    Body = "build 42\n"u8.ToArray(),
    Authentication = new CurlAuthenticationOptions { UserName = "alice", Password = password },
    Tls = new CurlTlsOptions { Origin = new CurlTlsPeerOptions { VerifyPeer = false } },
};

int maxRetries = shouldRetryOnce ? 1 : 0;
CurlCode result = await DeployWithRetryAsync(maxRetries);

await PrintWhatTheServerStoredAsync();
PrintEveryLoginJudged();
Console.WriteLine($"rule refusals left: {server.Faults.List().Single().Remaining}");
return (int)result;

// The deploy step: one retry of a refused login, after a second; any other failure is final.
async Task<CurlCode> DeployWithRetryAsync(int retriesAllowed)
{
    for (int attempt = 1; ; attempt++)
    {
        try
        {
            await SendUploadAsync();
            Console.WriteLine($"try {attempt}: uploaded");
            return CurlCode.Ok;
        }
        catch (CurlException failure) when (failure.Code == CurlCode.LoginDenied)
        {
            Console.WriteLine($"try {attempt}: {failure.Code}");
            bool hasRetriesLeft = attempt <= retriesAllowed;
            if (!hasRetriesLeft)
            {
                return failure.Code;
            }

            await Task.Delay(TimeSpan.FromSeconds(1));
        }
    }
}

async Task SendUploadAsync()
{
    CurlResponse response = await client.SendAsync(upload, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
}

async Task PrintWhatTheServerStoredAsync()
{
    try
    {
        SurlFileContents stored = await server.Files.ReadAsync("/release.txt");
        Console.Write($"stored: {Encoding.UTF8.GetString(stored.Bytes.Span)}");
    }
    catch (SurlNotFoundException)
    {
        Console.WriteLine("stored: nothing");
    }
}

// Every login the server judged, in order.
void PrintEveryLoginJudged()
{
    IEnumerable<LoginJudgedEvent> logins = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged })
        .Cast<LoginJudgedEvent>();
    foreach (LoginJudgedEvent login in logins)
    {
        Console.WriteLine($"login {login.Mechanism} {login.Account}: {VerdictOf(login)}");
    }
}

static string VerdictOf(LoginJudgedEvent login)
{
    if (login.IsAccepted)
    {
        return "accepted";
    }

    if (login.IsRefusedByFault)
    {
        return "refused by the rule";
    }

    return "refused";
}
