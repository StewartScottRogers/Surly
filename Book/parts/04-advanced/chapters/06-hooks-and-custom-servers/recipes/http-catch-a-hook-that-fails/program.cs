// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A response override that fails: the request is still served, and the test reads the failure
// as an event from the server. The server and the client are both in this process.
// Run: dotnet run program.cs [-- <case>]
//   (none)    a decision that throws
//   twice     the same override on two requests
//   refused   decisions that answer with a fault the server cannot apply
//   next      a failing override followed by one that answers 503
//   quiet     a decision that answers null
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "throws";

var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
options.Files["report.txt"] = "totals\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();
var everyHttpCommand = new SurlFaultScope { Scheme = "http", Stage = FaultStage.Command };
var hookFailures = new SurlEventQuery { Kind = SurlEventKind.HookFailed };
long lastFailureSequence = 0;   // the sequence number of the last failure event the test has read

// One untimed request first: the first one in a process takes seconds to set up.
await FetchReportAsync();

switch (scenario)
{
    case "throws":
        await ShowADecisionThatThrowsAsync();
        break;
    case "twice":
        await ShowOneOverrideFailingOnTwoRequestsAsync();
        break;
    case "refused":
        await ShowFaultsTheServerCannotApplyAsync();
        break;
    case "next":
        await ShowAFailingOverrideBeforeOneThatAnswersAsync();
        break;
    case "quiet":
        await ShowADecisionThatAnswersNullAsync();
        break;
}

return 0;

async Task ShowADecisionThatThrowsAsync()
{
    string overrideId = server.Faults.AddOverride(
        everyHttpCommand,
        (point, cancel) => throw new InvalidOperationException("the price list is not loaded"));
    Console.WriteLine(await FetchReportAsync());

    HookFailedEvent failure = await WaitForNextFailureAsync();
    bool isThisOverride = failure.HookId == overrideId;
    Console.WriteLine($"hook {failure.HookId} is override {overrideId}: {isThisOverride}; {failure.Failure}, {failure.Message}");
}

async Task ShowOneOverrideFailingOnTwoRequestsAsync()
{
    server.Faults.AddOverride(everyHttpCommand, (point, cancel) => throw new InvalidOperationException("boom"));
    Console.WriteLine(await FetchReportAsync());
    await DescribeNextFailureAsync();
    Console.WriteLine(await FetchReportAsync());
    await DescribeNextFailureAsync();

    int failureEventCount = server.FindEvents(hookFailures).Count;
    Console.WriteLine($"failure events: {failureEventCount}");
}

async Task ShowFaultsTheServerCannotApplyAsync()
{
    SurlFault[] faultsTheCommandStageCannotApply = [SurlFault.RefuseLogin(), SurlFault.ProtocolError("abc")];
    foreach (SurlFault answer in faultsTheCommandStageCannotApply)
    {
        string overrideId = server.Faults.AddOverride(everyHttpCommand, (point, cancel) => ValueTask.FromResult(answer));
        Console.WriteLine(await FetchReportAsync());
        Console.WriteLine($"{answer.Kind}: {await DescribeNextFailureAsync()}");
        server.Faults.Remove(overrideId);
    }
}

async Task ShowAFailingOverrideBeforeOneThatAnswersAsync()
{
    server.Faults.AddOverride(everyHttpCommand, (point, cancel) => throw new InvalidOperationException("boom"));
    server.Faults.AddOverride(everyHttpCommand, (point, cancel) => ValueTask.FromResult(SurlFault.ProtocolError("503")));
    Console.WriteLine(await FetchReportAsync());
    Console.WriteLine(await DescribeNextFailureAsync());
}

async Task ShowADecisionThatAnswersNullAsync()
{
    server.Faults.AddOverride(everyHttpCommand, (point, cancel) => ValueTask.FromResult<SurlFault>(null!));
    Console.WriteLine(await FetchReportAsync());

    int failureEventCount = server.FindEvents(hookFailures).Count;
    Console.WriteLine($"failure events: {failureEventCount}");
}

async Task<string> FetchReportAsync()
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}report.txt");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();
    return $"GET /report.txt: {response.StatusCode} {text.Trim()}";
}

// Wait, bounded, for the next failure event after the last one seen.
async Task<HookFailedEvent> WaitForNextFailureAsync()
{
    SurlEventQuery nextFailure = hookFailures with { AfterSequence = lastFailureSequence };
    HookFailedEvent failure = (HookFailedEvent)await server.WaitForEventAsync(nextFailure, TimeSpan.FromSeconds(30));
    lastFailureSequence = failure.Sequence;
    return failure;
}

async Task<string> DescribeNextFailureAsync()
{
    HookFailedEvent failure = await WaitForNextFailureAsync();
    return $"{failure.Failure}, {failure.Message}";
}
