// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run lock-out.cs -- SCENARIO`.
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using Curl.Api;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "lift";
bool shouldLockOutBob = scenario != "calm";
bool shouldApplyRuleOnce = scenario == "once";

// Two accounts, and a rule that refuses bob's login whatever his password. "calm" leaves the rule out.
var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
options.Accounts.Add(new SurlAccount("alice", "a1-secret"));
options.Accounts.Add(new SurlAccount("bob", "b2-secret"));
if (shouldLockOutBob)
{
    int? allowedUses = shouldApplyRuleOnce ? 1 : null;
    options.Faults.Add(SurlFault.RefuseLogin() with { Account = "bob", Times = allowedUses });
}

await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();

switch (scenario)
{
    case "lift":
        await LockOutAndLiftAsync();
        break;
    case "wrong":
        Console.WriteLine($"bob, right password: {await FetchAsync("bob", "b2-secret")}");
        Console.WriteLine($"bob, wrong password: {await FetchAsync("bob", "not-his-password")}");
        break;
    case "calm":
        Console.WriteLine($"bob: {await FetchAsync("bob", "b2-secret")}");
        break;
    case "once":
        Console.WriteLine($"bob: {await FetchAsync("bob", "b2-secret")}");
        Console.WriteLine($"bob: {await FetchAsync("bob", "b2-secret")}");
        Console.WriteLine($"uses left: {server.Faults.List().Single().Remaining}");
        break;
    case "rule":
        ShowRule();
        break;
    case "events":
        await ShowEventsAsync();
        break;
}

return 0;

// One request, logged in with Digest as the named account; the answer is the status line.
async Task<string> FetchAsync(string user, string password)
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
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
    return $"{(int)response.StatusCode} {response.ReasonPhrase}";
}

async Task LockOutAndLiftAsync()
{
    Console.WriteLine($"alice: {await FetchAsync("alice", "a1-secret")}");
    Console.WriteLine($"bob: {await FetchAsync("bob", "b2-secret")}");

    string faultId = server.Faults.List().Single().Id;
    bool wasLifted = server.Faults.Remove(faultId);
    Console.WriteLine($"lifted {faultId}: {wasLifted}");

    Console.WriteLine($"bob: {await FetchAsync("bob", "b2-secret")}");
}

void ShowRule()
{
    SurlFaultRule rule = server.Faults.List().Single();
    string remaining = rule.Remaining?.ToString() ?? "no limit";
    Console.WriteLine($"{rule.Id}: {rule.Item}, remaining {remaining}");
}

async Task ShowEventsAsync()
{
    await FetchAsync("alice", "a1-secret");
    await FetchAsync("bob", "b2-secret");

    IEnumerable<LoginJudgedEvent> loginEvents = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged })
        .Cast<LoginJudgedEvent>();
    foreach (LoginJudgedEvent loginEvent in loginEvents)
    {
        string verdict = loginEvent.IsAccepted ? "accepted" : "refused";
        Console.WriteLine($"{loginEvent.Mechanism} {loginEvent.Account}: {verdict}");
    }

    int exchangesWithBob = server.FindExchanges(new SurlEventQuery { Account = "bob" }).Count;
    Console.WriteLine($"exchanges with bob: {exchangesWithBob}");
}
