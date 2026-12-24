// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of a client's back-off: the server answers 503 three times, the client waits longer each
// time, and the test reads when each attempt reached the server from the server's own record.
// Run: dotnet run program.cs [-- <case>]
//   (none)    a client that doubles its wait: 250, 500 and 1000 ms
//   flat      a client that waits 250 ms every time, checked against the doubling design
//   record    what the record holds for each attempt
//   gaps      each gap against its range
//   summary   the retry count and the final status
//   faults    what the server recorded about the failures
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "doubling";

// The server: /hello.txt answers 503 for its first three requests, then serves the file.
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    RecordExchanges = true,
};
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
options.Files["warmup.txt"] = "warm\n"u8.ToArray();
options.Faults.Add(SurlFault.ProtocolError("503") with { Scheme = "http", Path = "/hello.txt", Times = 3 });
await using SurlServer server = await SurlServer.StartAsync(options);

// One untimed request first: the first one in a process takes seconds to set up, and would show as a long gap.
await FetchStatusAsync("warmup.txt");
var exchangeEnded = new SurlEventQuery { Scheme = "http", Kind = SurlEventKind.ExchangeEnded };
SurlEvent warmUpEnded = await server.WaitForEventAsync(exchangeEnded, TimeSpan.FromSeconds(30));
long lastSeenSequence = warmUpEnded.Sequence;

// The client under test: up to four attempts, waiting between them as designed.
TimeSpan[] designedWaits = [TimeSpan.FromMilliseconds(250), TimeSpan.FromMilliseconds(500), TimeSpan.FromMilliseconds(1000)];
TimeSpan[] clientWaits = scenario == "flat"
    ? [designedWaits[0], designedWaits[0], designedWaits[0]]
    : designedWaits;
List<int> statuses = await RunClientUnderTestAsync(clientWaits);
Console.WriteLine($"attempts: {string.Join(" ", statuses)}");

// The record: one exchange for each attempt. Wait, bounded, for each to be recorded as ended, then read the start times.
for (int i = 0; i < statuses.Count; i++)
{
    SurlEvent attemptEnded = await server.WaitForEventAsync(exchangeEnded with { AfterSequence = lastSeenSequence }, TimeSpan.FromSeconds(30));
    lastSeenSequence = attemptEnded.Sequence;
}

List<DateTimeOffset> attemptStarts = server.Exchanges
    .OrderBy(exchange => exchange.ExchangeId)
    .Skip(1)
    .Select(exchange => exchange.StartedAt)
    .ToList();

if (scenario == "summary")
{
    Console.WriteLine($"retries: {statuses.Count - 1}, final status: {statuses[^1]}");
    return 0;
}

if (scenario == "faults")
{
    PrintFaultRecord();
    return 0;
}

if (scenario == "record")
{
    bool doStartTimesIncrease = attemptStarts
        .Zip(attemptStarts.Skip(1), (earlier, later) => later > earlier)
        .All(isLater => isLater);
    Console.WriteLine($"exchanges after the warm-up: {attemptStarts.Count}");
    Console.WriteLine($"start times increase: {doStartTimesIncrease}");
    return 0;
}

// The gaps between the starts of the attempts. A timer may fire a little early, so a gap is allowed 50 ms under its design.
TimeSpan[] gaps = attemptStarts
    .Zip(attemptStarts.Skip(1), (earlier, later) => later - earlier)
    .ToArray();
TimeSpan earlyTimerAllowance = TimeSpan.FromMilliseconds(50);
TimeSpan hungClientMargin = TimeSpan.FromSeconds(5);
List<int> gapsBelowDesign = Enumerable.Range(0, gaps.Length)
    .Where(i => gaps[i] < designedWaits[i] - earlyTimerAllowance)
    .Select(i => i + 1)
    .ToList();
string gapsBelowDesignShown = gapsBelowDesign.Count == 0 ? "none" : string.Join(" ", gapsBelowDesign);
Console.WriteLine($"gaps below their design: {gapsBelowDesignShown}");

if (scenario == "gaps")
{
    PrintGapRanges();
}

if (scenario == "doubling")
{
    bool isLastGapLongerThanFirst = gaps[^1] > gaps[0];
    bool isEveryGapUnderDesignPlusMargin = Enumerable.Range(0, gaps.Length)
        .All(i => gaps[i] < designedWaits[i] + hungClientMargin);
    Console.WriteLine($"last gap longer than the first: {isLastGapLongerThanFirst}");
    Console.WriteLine($"every gap under its design plus 5 s: {isEveryGapUnderDesignPlusMargin}");
}

return 0;

async Task<List<int>> RunClientUnderTestAsync(TimeSpan[] waits)
{
    var attemptStatuses = new List<int>();
    for (int attempt = 0; attempt < 4; attempt++)
    {
        // A new client for each attempt, so each attempt is a connection of its own and has its own start in the record.
        int status = await FetchStatusAsync("hello.txt");
        attemptStatuses.Add(status);
        if (status == 200)
        {
            break;
        }

        await Task.Delay(waits[attempt]);
    }

    return attemptStatuses;
}

void PrintFaultRecord()
{
    List<FaultAppliedEvent> faultEvents = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.FaultApplied })
        .Cast<FaultAppliedEvent>()
        .ToList();
    bool areAllOnHello = faultEvents.All(faultEvent => faultEvent.Target == "/hello.txt");
    Console.WriteLine($"fault events: {faultEvents.Count}, all on /hello.txt: {areAllOnHello}");
    SurlFaultRule rule = server.Faults.List().Single();
    Console.WriteLine($"rule remaining: {rule.Remaining}");
}

void PrintGapRanges()
{
    for (int i = 0; i < gaps.Length; i++)
    {
        TimeSpan lowest = designedWaits[i] - earlyTimerAllowance;
        TimeSpan highest = designedWaits[i] + hungClientMargin + earlyTimerAllowance;
        bool isInRange = gaps[i] >= lowest && gaps[i] < highest;
        Console.WriteLine($"gap {i + 1} in range: {isInRange}");
    }
}

async Task<int> FetchStatusAsync(string path)
{
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
    return response.StatusCode;
}
