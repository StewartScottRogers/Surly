// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Sets four fault rules on one in-process server, HTTP and FTP, runs a client against it, then
// counts from the server's events which rules fired and how often, and fails if one never did.
// Run: dotnet run count-faults.cs -- [run]
//   all      the client reaches every rule (the default)
//   partial  the client never asks for /export.csv, so the drop rule never fires
//   events   every FaultApplied event, one line each, in order
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "all";

// One server on two listeners sharing one account and one set of files, and four rules.
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0", "ftp://127.0.0.1:0" },
    Accounts = { new SurlAccount("app", "s3cret") },
    AllowPlaintextAuthentication = true,
    RecordExchanges = true,
};
options.Files["report.txt"] = "report ready\n"u8.ToArray();
options.Files["slow/status.txt"] = "fine\n"u8.ToArray();
options.Files["export.csv"] = "id,total\n"u8.ToArray();
options.Faults.Add(SurlFault.ProtocolError("503") with { Scheme = "http", Path = "/report.txt", Times = 2 });
options.Faults.Add(SurlFault.Delay(TimeSpan.FromMilliseconds(300)) with { Stage = FaultStage.Command, Path = "/slow" });
options.Faults.Add(SurlFault.RefuseLogin() with { Scheme = "ftp", Times = 1 });
options.Faults.Add(SurlFault.DropConnection() with { Stage = FaultStage.Command, Path = "/export.csv" });
await using SurlServer server = await SurlServer.StartAsync(options);
string httpUrl = server.BoundUrls[0].ToString();
string ftpUrl = server.BoundUrls[1].ToString();

// The client under test, as a test would run it: each request answered, refused or dropped.
await RunTheClientAsync();

// The server's side: one FaultApplied event each time a rule acted.
await server.StopAsync();
List<FaultAppliedEvent> appliedFaults = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.FaultApplied })
    .Cast<FaultAppliedEvent>()
    .ToList();
if (scenario == "events")
{
    foreach (FaultAppliedEvent applied in appliedFaults)
    {
        Console.WriteLine($"{applied.RuleId} {applied.Kind} at {applied.Stage} on {applied.Target}");
    }

    return 0;
}

// Every rule, with how often it fired and the uses it has left; a rule that never fired fails the test.
var neverFired = new List<string>();
foreach (SurlFaultRule rule in server.Faults.List())
{
    int firedCount = appliedFaults.Count(applied => applied.RuleId == rule.Id);
    string usesRemaining = rule.Remaining?.ToString() ?? "no limit";
    Console.WriteLine($"{rule.Id} {rule.Item}: fired {firedCount}, remaining {usesRemaining}");
    if (firedCount == 0)
    {
        neverFired.Add(rule.Id);
    }
}

bool hasEveryRuleFired = neverFired.Count == 0;
Console.WriteLine(hasEveryRuleFired ? "every rule fired" : $"never fired: {string.Join(", ", neverFired)}");
return hasEveryRuleFired ? 0 : 1;

async Task RunTheClientAsync()
{
    string firstReport = await FetchAsync(httpUrl + "report.txt");
    string secondReport = await FetchAsync(httpUrl + "report.txt");
    string thirdReport = await FetchAsync(httpUrl + "report.txt");
    Console.WriteLine($"GET /report.txt: {firstReport}, {secondReport}, {thirdReport}");

    Console.WriteLine($"GET /slow/status.txt: {await FetchAsync(httpUrl + "slow/status.txt")}");

    string firstFtpLogin = await FetchAsync(ftpUrl + "report.txt");
    string secondFtpLogin = await FetchAsync(ftpUrl + "report.txt");
    Console.WriteLine($"FTP report.txt: {firstFtpLogin}, {secondFtpLogin}");

    if (scenario == "partial")
    {
        return;
    }

    Console.WriteLine($"GET /export.csv: {await FetchAsync(httpUrl + "export.csv")}");
}

// One request from a fresh client: the status, or the CurlException's code.
static async Task<string> FetchAsync(string url)
{
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, url)
    {
        Authentication = new CurlAuthenticationOptions { UserName = "app", Password = "s3cret" },
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        await body.CopyToAsync(Stream.Null);
        bool isFtp = url.StartsWith("ftp");
        return isFtp ? "ok" : $"{response.StatusCode}";
    }
    catch (CurlException failure)
    {
        return $"{failure.Code}";
    }
}
