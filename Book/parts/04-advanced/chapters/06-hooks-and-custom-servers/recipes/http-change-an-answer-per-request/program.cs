// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A response override that decides each request: /report.txt fails with 503 only while the test
// says it is broken. The server and the client are both in this process.
// Run: dotnet run program.cs [-- <case>]
//   (none)    break /report.txt and mend it again between requests (the default)
//   event     the fault event the server records for the one failed request
//   point     what the decision is told about each request
//   remove    take the override away while the test still says broken
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Collections.Concurrent;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "flag";

var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
options.Files["report.txt"] = "totals\n"u8.ToArray();
options.Files["other.txt"] = "other\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();

// The test's condition: the paths it currently wants to fail. The decision reads it for each request,
// on the server's own thread, so the dictionary is a concurrent one.
var brokenPaths = new ConcurrentDictionary<string, bool>();
var requestsAskedAbout = new ConcurrentQueue<string>();

// The override: asked at every http request, at the command stage.
string overrideId = server.Faults.AddOverride(
    new SurlFaultScope { Scheme = "http", Stage = FaultStage.Command },
    (point, cancel) => DecideTheAnswerAsync(point));

// One untimed request first: the first one in a process takes seconds to set up.
await FetchAsync("other.txt");
requestsAskedAbout.Clear();

switch (scenario)
{
    case "flag":
        await BreakTheReportAndMendItAgainAsync();
        break;
    case "event":
        await ShowTheFaultEventForTheFailedRequestAsync();
        break;
    case "point":
        await ShowWhatTheDecisionIsAskedAboutAsync();
        break;
    case "remove":
        await RemoveTheOverrideWhileTheReportIsBrokenAsync();
        break;
}

return 0;

// A fault answers the request; null leaves it alone.
ValueTask<SurlFault> DecideTheAnswerAsync(FaultPoint point)
{
    requestsAskedAbout.Enqueue($"{point.Command} {point.Path}");
    bool isPathBroken = brokenPaths.ContainsKey(point.Path ?? "");
    if (!isPathBroken)
    {
        return ValueTask.FromResult<SurlFault>(null!);
    }

    return ValueTask.FromResult(SurlFault.ProtocolError("503"));
}

async Task BreakTheReportAndMendItAgainAsync()
{
    Console.WriteLine(await FetchAsync("report.txt"));
    brokenPaths["/report.txt"] = true;
    Console.WriteLine(await FetchAsync("report.txt"));
    Console.WriteLine(await FetchAsync("other.txt"));
    brokenPaths.TryRemove("/report.txt", out _);
    Console.WriteLine(await FetchAsync("report.txt"));

    int planEntryCount = server.Faults.List().Count;
    Console.WriteLine($"overrides in the fault plan's list: {planEntryCount}");
}

async Task ShowTheFaultEventForTheFailedRequestAsync()
{
    brokenPaths["/report.txt"] = true;
    Console.WriteLine(await FetchAsync("report.txt"));
    Console.WriteLine(await FetchAsync("other.txt"));

    var faultsApplied = new SurlEventQuery { Kind = SurlEventKind.FaultApplied };
    FaultAppliedEvent applied = (FaultAppliedEvent)await server.WaitForEventAsync(faultsApplied, TimeSpan.FromSeconds(30));
    int faultEventCount = server.FindEvents(faultsApplied).Count;
    bool isThisOverride = applied.RuleId == overrideId;
    Console.WriteLine($"fault events: {faultEventCount}; {applied.Kind} at {applied.Stage} on {applied.Target}, rule {applied.RuleId} is override {overrideId}: {isThisOverride}");
}

async Task ShowWhatTheDecisionIsAskedAboutAsync()
{
    await FetchAsync("report.txt");
    await FetchAsync("other.txt");
    Console.WriteLine($"the decision was asked about: {string.Join(", ", requestsAskedAbout)}");
}

async Task RemoveTheOverrideWhileTheReportIsBrokenAsync()
{
    brokenPaths["/report.txt"] = true;
    Console.WriteLine(await FetchAsync("report.txt"));

    bool wasRemoved = server.Faults.Remove(overrideId);
    bool wasRemovedAgain = server.Faults.Remove(overrideId);
    Console.WriteLine($"removed: {wasRemoved}; again: {wasRemovedAgain}");
    Console.WriteLine(await FetchAsync("report.txt"));
}

// One request; the status line the test asserts on.
async Task<string> FetchAsync(string path)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();
    return $"GET /{path}: {response.StatusCode} {text.Trim()}";
}
