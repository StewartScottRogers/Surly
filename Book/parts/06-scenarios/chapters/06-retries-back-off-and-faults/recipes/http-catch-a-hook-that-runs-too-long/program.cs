// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A response override that runs too long: the server stops waiting for it, serves the request as
// normal and publishes a failure event the test asserts on. Server and client are in this process.
// Run: dotnet run program.cs [-- <case>]
//   (none)    a decision that waits 30 seconds, under a 300 ms limit
//   token     whether the decision's token is cancelled at the limit
//   twice     the same slow override on two requests
//   in-time   a decision slower than nothing but inside its limit
//   range     the limit's own bounds
#:package Surly.Surl.Api@0.1.18
#:package Surly.Curl.Api@0.4.0-preview.15

using System.Diagnostics;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "slow";
bool isInTime = scenario == "in-time";
TimeSpan hookTimeLimit = isInTime ? TimeSpan.FromSeconds(5) : TimeSpan.FromMilliseconds(300);

if (scenario == "range")
{
    await TryLimitsOutsideTheRange();
    await using SurlServer longest = await SurlServer.StartAsync(new SurlServerOptions
    {
        ListenUrls = { "http://127.0.0.1:0" },
        HookTimeLimit = TimeSpan.FromSeconds(30),
    });
    Console.WriteLine("00:00:30: started");
    return 0;
}

var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    RecordExchanges = true,
    HookTimeLimit = hookTimeLimit,
};
options.Files["report.txt"] = "totals\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();
var hookFailed = new SurlEventQuery { Kind = SurlEventKind.HookFailed };
long lastReadFailureSequence = 0;

// One untimed request first: the first one in a process takes seconds to set up, and no timed case may include it.
await GetReport();

// The decision: it waits as long as asked, unless the server cancels its token at the limit.
var decisionTokenCancelled = new TaskCompletionSource();
TimeSpan decisionWait = isInTime ? TimeSpan.FromMilliseconds(300) : TimeSpan.FromSeconds(30);
var overrideScope = new SurlFaultScope { Scheme = "http", Stage = FaultStage.Command };
server.Faults.AddOverride(overrideScope, async (faultPoint, cancellationToken) =>
{
    try
    {
        await Task.Delay(decisionWait, cancellationToken);
    }
    catch (OperationCanceledException)
    {
        decisionTokenCancelled.TrySetResult();
        throw;
    }

    return SurlFault.ProtocolError("503");
});

switch (scenario)
{
    case "slow":
        await RunSlowDecision();
        break;

    case "token":
        await ShowTokenCancelled();
        break;

    case "twice":
        await RunSlowDecisionTwice();
        break;

    case "in-time":
        await RunDecisionInsideItsLimit();
        break;
}

return 0;

async Task TryLimitsOutsideTheRange()
{
    TimeSpan[] outOfRangeLimits = [TimeSpan.FromSeconds(31), TimeSpan.Zero];
    foreach (TimeSpan outOfRangeLimit in outOfRangeLimits)
    {
        try
        {
            await using SurlServer refused = await SurlServer.StartAsync(new SurlServerOptions
            {
                ListenUrls = { "http://127.0.0.1:0" },
                HookTimeLimit = outOfRangeLimit,
            });
            Console.WriteLine($"{outOfRangeLimit}: started");
        }
        catch (ArgumentException failure)
        {
            Console.WriteLine($"{outOfRangeLimit}: {failure.Message}");
        }
    }
}

async Task RunSlowDecision()
{
    (string servedLine, TimeSpan elapsed) = await GetReportTimed();
    Console.WriteLine(servedLine);

    // Ranges, not exact times: at least the limit, and far less than the decision's 30 seconds.
    bool tookAtLeastTheLimit = elapsed >= hookTimeLimit - TimeSpan.FromMilliseconds(50);
    bool tookLessThanTwentySeconds = elapsed < TimeSpan.FromSeconds(20);
    Console.WriteLine($"took at least the limit: {tookAtLeastTheLimit}; took less than 20 s: {tookLessThanTwentySeconds}");
    Console.WriteLine(await WaitForNextHookFailure());
}

async Task ShowTokenCancelled()
{
    await GetReport();
    await decisionTokenCancelled.Task.WaitAsync(TimeSpan.FromSeconds(30));
    Console.WriteLine("the decision's token was cancelled");
}

async Task RunSlowDecisionTwice()
{
    Console.WriteLine(await GetReport());
    await WaitForNextHookFailure();
    Console.WriteLine(await GetReport());
    await WaitForNextHookFailure();
    Console.WriteLine($"failure events: {server.FindEvents(hookFailed).Count}");
}

async Task RunDecisionInsideItsLimit()
{
    (string answeredLine, TimeSpan elapsed) = await GetReportTimed();
    Console.WriteLine(answeredLine);
    bool tookAtLeastTheDecisionsWait = elapsed >= decisionWait - TimeSpan.FromMilliseconds(50);
    Console.WriteLine($"took at least the decision's wait: {tookAtLeastTheDecisionsWait}");
    Console.WriteLine($"failure events: {server.FindEvents(hookFailed).Count}");
}

async Task<string> GetReport()
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}report.txt");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string content = await new StreamReader(body).ReadToEndAsync();
    return $"GET /report.txt: {response.StatusCode} {content.Trim()}";
}

async Task<(string Line, TimeSpan Elapsed)> GetReportTimed()
{
    var clock = Stopwatch.StartNew();
    string line = await GetReport();
    return (line, clock.Elapsed);
}

// Wait, bounded, for the next failure event after the last one read.
async Task<string> WaitForNextHookFailure()
{
    SurlEventQuery nextFailure = hookFailed with { AfterSequence = lastReadFailureSequence };
    var failure = (HookFailedEvent)await server.WaitForEventAsync(nextFailure, TimeSpan.FromSeconds(30));
    lastReadFailureSequence = failure.Sequence;
    return $"{failure.Failure}: {failure.Message}";
}
