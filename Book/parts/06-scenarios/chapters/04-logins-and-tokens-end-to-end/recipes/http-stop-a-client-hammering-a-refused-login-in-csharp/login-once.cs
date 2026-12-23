// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Refuses every login of one account on an in-process server, runs a client with a retry policy
// against it, and counts from the server's recorded events how many times the client tried.
// Run: dotnet run login-once.cs [-- careful|hammering|no-rule]
//   careful    the client retries a 503 but stops at a 401 (the default)
//   hammering  the client retries every failed status, the 401 included
//   no-rule    the careful client against the same server without the rule
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Protocol.Abstractions;

const int MaximumRetries = 3;

string mode = args.Length > 0 ? args[0] : "careful";

// Two accounts; the rule refuses every login of app, whatever its password.
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    Accounts = { new SurlAccount("app", "s3cret"), new SurlAccount("other", "o-secret") },
    RecordExchanges = true,
};
if (mode != "no-rule")
{
    options.Faults.Add(SurlFault.RefuseLogin() with { Account = "app" });
}

options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

// The client under test: up to three retries, and a rule for which statuses are worth one.
await using CurlClient client = CurlClient.Create();
Func<int, bool> isWorthRetrying = mode == "hammering" ? IsAnyFailure : IsTemporaryFailure;
(int appStatus, int appRetries) = await GetWithRetriesAsync("app", "s3cret", isWorthRetrying);
Console.WriteLine($"app: {appStatus} after {appRetries} retries");
(int otherStatus, int _) = await GetWithRetriesAsync("other", "o-secret", isWorthRetrying);
Console.WriteLine($"other: {otherStatus}");

PrintWhatTheServerSaw();
return appStatus == 200 ? 0 : 22;

bool IsAnyFailure(int status) => status >= 400;

bool IsTemporaryFailure(int status) => status is 429 or 503;

// What the server saw: every login it judged for app, and how many the rule refused.
void PrintWhatTheServerSaw()
{
    List<LoginJudgedEvent> appLogins = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged, Account = "app" })
        .Cast<LoginJudgedEvent>()
        .ToList();
    int refusedByTheRule = appLogins.Count(login => login.IsRefusedByFault);
    Console.WriteLine($"logins judged for app: {appLogins.Count}, refused by the rule: {refusedByTheRule}");
}

// One GET with Digest, retried while the policy says so; the last status and the retries made.
async Task<(int Status, int Retries)> GetWithRetriesAsync(string user, string password, Func<int, bool> isWorthRetrying)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt")
    {
        Authentication = new CurlAuthenticationOptions
        {
            UserName = user,
            Password = password,
            HttpAuthentication = HttpAuthenticationMethods.Digest,
        },
    };
    int retriesMade = 0;
    while (true)
    {
        int status = await SendAndDrainAsync(request);
        bool hasSucceeded = status < 400;
        bool hasRetriesLeft = retriesMade < MaximumRetries;
        if (hasSucceeded || !hasRetriesLeft || !isWorthRetrying(status))
        {
            return (status, retriesMade);
        }

        retriesMade++;
    }
}

async Task<int> SendAndDrainAsync(CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
    return response.StatusCode;
}
