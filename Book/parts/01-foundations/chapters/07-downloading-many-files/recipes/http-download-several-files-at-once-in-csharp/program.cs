// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run program.cs -- SCENARIO`. Package versions are the book's pins in
// Book/build/packages.yml; build/pin.py rewrites these lines, and lint checks they match.
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

// The scenario picks the client's cap on connections to one host (0 is no cap), how many files to
// fetch, and whether to start the requests together or one after another.
(int connectionCap, int fileCount, bool shouldStartTogether) = args[0] switch
{
    "capped" => (4, 12, true),
    "uncapped" => (0, 12, true),
    "serial" => (0, 3, false),
    "cap-of-one" => (1, 3, true),
    _ => throw new ArgumentException(args[0]),
};

// The server, in-process, recording its events: twelve small files, every answer held 1 s so requests
// that run together overlap.
var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
for (int number = 1; number <= 12; number++)
{
    options.Files[$"f{number}.txt"] = Encoding.UTF8.GetBytes($"file {number}\n");
}

options.Faults.Add(SurlFault.Delay(TimeSpan.FromSeconds(1)) with { Stage = FaultStage.Command });
await using SurlServer server = await SurlServer.StartAsync(options);

await WarmUpCurlApiAsync();

// MaxConnectionsPerHost is --parallel-max's spelling: with 4, a fifth request waits for a free connection.
var clock = Stopwatch.StartNew();
bool[] wasFetched;
await using (CurlClient client = CurlClient.Create(new CurlClientOptions { MaxConnectionsPerHost = connectionCap }))
{
    wasFetched = shouldStartTogether
        ? await FetchTogetherAsync(client)
        : await FetchOneAfterAnotherAsync(client);
}

clock.Stop();

List<(long Sequence, int Step)> connectionSteps = await ReadConnectionStepsAsync();
int peakConnections = PeakOf(connectionSteps);

Console.WriteLine($"{wasFetched.Count(fetched => fetched)} of {fileCount} fetched");
Console.WriteLine($"connections {peakConnections}");
Console.WriteLine($"took {(int)clock.Elapsed.TotalSeconds} s");
return 0;

// The first Curl.Api request in a process pays a one-time set-up; pay it against a server of its own,
// so the measured server sees only the fetches.
static async Task WarmUpCurlApiAsync()
{
    await using SurlServer warmUpServer = await SurlServer.StartAsync(new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } });
    await using CurlClient warmUpClient = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, $"{warmUpServer.BoundUrl}x");
    CurlResponse first = await warmUpClient.SendAsync(request, CancellationToken.None);
    await first.Body.DisposeAsync();
}

async Task<bool[]> FetchTogetherAsync(CurlClient client)
{
    IEnumerable<Task<bool>> fetches = Enumerable.Range(1, fileCount)
        .Select(number => FetchAsync(client, number));
    return await Task.WhenAll(fetches);
}

async Task<bool[]> FetchOneAfterAnotherAsync(CurlClient client)
{
    var results = new bool[fileCount];
    for (int index = 0; index < fileCount; index++)
    {
        results[index] = await FetchAsync(client, index + 1);
    }

    return results;
}

async Task<bool> FetchAsync(CurlClient client, int number)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}f{number}.txt");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    if (response.StatusCode != 200)
    {
        return false;
    }

    string text = await new StreamReader(body).ReadToEndAsync();
    return text == $"file {number}\n";
}

// The server's record: an exchange is one connection. Wait (at most 10 s) until every one has ended,
// then list the events in order, a step up at a start and a step down at an end.
async Task<List<(long Sequence, int Step)>> ReadConnectionStepsAsync()
{
    var startedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeStarted };
    var endedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded };
    List<(long Sequence, int Step)> steps = [];
    for (int attempt = 0; attempt < 100; attempt++)
    {
        IReadOnlyList<SurlEvent> started = server.FindEvents(startedQuery);
        IReadOnlyList<SurlEvent> ended = server.FindEvents(endedQuery);
        steps = started
            .Select(startEvent => (startEvent.Sequence, Step: 1))
            .Concat(ended.Select(endEvent => (endEvent.Sequence, Step: -1)))
            .OrderBy(step => step.Sequence)
            .ToList();

        if (started.Count == ended.Count)
        {
            break;
        }

        await Task.Delay(100);
    }

    return steps;
}

static int PeakOf(List<(long Sequence, int Step)> connectionSteps)
{
    int openConnections = 0;
    int peakConnections = 0;
    foreach ((_, int step) in connectionSteps)
    {
        openConnections += step;
        peakConnections = Math.Max(peakConnections, openConnections);
    }

    return peakConnections;
}
