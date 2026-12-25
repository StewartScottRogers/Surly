// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A long test asks the server's record whether the app opened its session, after 1,202 requests.
// The record keeps at most MaxRecordedExchanges; the test reads DroppedExchangeCount so that a
// request the record no longer holds is not reported as a request never made.
// Run: dotnet run dropped.cs [-- <case>]
//   (no argument)  room for 100 exchanges; the app opens its session first
//   oldest         the same, then the oldest and newest requests the record still holds
//   roomy          room for 2,000 exchanges
//   no-session     room for 2,000; the app never opens its session
//   kept-open      room for 2,000; the app keeps its connections open
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Collections.Concurrent;
using System.Text;
using Curl.Api;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "small";
bool hasRoomForEveryExchange = scenario is "roomy" or "no-session" or "kept-open";
bool shouldOpenSession = scenario != "no-session";
bool shouldKeepConnectionsOpen = scenario == "kept-open";
const int ItemCount = 1200;
const int WorkerCount = 8;

var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    RecordExchanges = true,
    MaxRecordedExchanges = hasRoomForEveryExchange ? 2000 : 100,
};
options.Files["session/start"] = "ok\n"u8.ToArray();
options.Files["session/end"] = "ok\n"u8.ToArray();
for (int itemNumber = 1; itemNumber <= ItemCount; itemNumber++)
{
    options.Files[$"items/{itemNumber}"] = Encoding.ASCII.GetBytes($"item {itemNumber}\n");
}

await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient sessionClient = CurlClient.Create();

// The app: open the session, read 1,200 items with eight workers side by side, close the session.
// Each request closes its connection (Connection: close), so each is an exchange of its own,
// except in kept-open, which leaves the header out.
int requestCount = 0;
if (shouldOpenSession)
{
    await GetAsync(sessionClient, "session/start");
}

var itemsToRead = new ConcurrentQueue<int>(Enumerable.Range(1, ItemCount));
IEnumerable<Task> workers = Enumerable.Range(0, WorkerCount).Select(_ => ReadItemsAsync(itemsToRead));
await Task.WhenAll(workers);
await GetAsync(sessionClient, "session/end");

if (!shouldKeepConnectionsOpen)
{
    await WaitForTheRecordToCatchUpAsync();
}

int keptCount = server.Exchanges.Count;
long droppedCount = server.DroppedExchangeCount;
long recordedCount = keptCount + droppedCount;
Console.WriteLine($"requests made: {requestCount}; exchanges kept: {keptCount}; dropped: {droppedCount}; kept + dropped: {recordedCount}");

if (shouldKeepConnectionsOpen)
{
    string fewerExchangesAnswer = recordedCount < requestCount ? "yes" : "no";
    Console.WriteLine($"fewer exchanges than requests: {fewerExchangesAnswer}");
    return 0;
}

if (scenario == "oldest")
{
    Console.WriteLine($"oldest kept: {RequestLine(server.Exchanges[0])}");
    Console.WriteLine($"newest kept: {RequestLine(server.Exchanges[^1])}");
    return 0;
}

// The test's question: did the app open its session?
bool didAppOpenSession = server.Exchanges.Any(exchange => RequestLine(exchange) == "GET /session/start");
string sessionAnswer = didAppOpenSession ? "yes" : "no";
Console.WriteLine($"GET /session/start in the record: {sessionAnswer}");
if (didAppOpenSession)
{
    Console.WriteLine("PASS: the app opened its session");
    return 0;
}

if (droppedCount > 0)
{
    Console.WriteLine($"INCONCLUSIVE: {droppedCount} exchanges were dropped, oldest first; the request may be among them");
    return 2;
}

if (keptCount < requestCount)
{
    Console.WriteLine("INCONCLUSIVE: the record holds fewer exchanges than the app made requests");
    return 2;
}

Console.WriteLine("FAIL: nothing was dropped, so the app never opened its session");
return 1;

async Task ReadItemsAsync(ConcurrentQueue<int> itemsToRead)
{
    await using CurlClient worker = CurlClient.Create();
    while (itemsToRead.TryDequeue(out int itemNumber))
    {
        await GetAsync(worker, $"items/{itemNumber}");
    }
}

// The record is written off the serving path; give it at most 10 seconds to catch up.
async Task WaitForTheRecordToCatchUpAsync()
{
    for (int attempt = 0; attempt < 100; attempt++)
    {
        bool hasRecordCaughtUp = server.Exchanges.Count + server.DroppedExchangeCount >= requestCount;
        if (hasRecordCaughtUp)
        {
            return;
        }

        await Task.Delay(100);
    }
}

// One GET that closes its connection (kept-open: leaves it open).
async Task GetAsync(CurlClient client, string path)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}")
    {
        Headers = shouldKeepConnectionsOpen ? [] : [new("Connection", "close")],
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await response.Body.DisposeAsync();
    Interlocked.Increment(ref requestCount);
}

// The request line of an exchange: the received bytes up to the first line end, without " HTTP/1.1".
static string RequestLine(SurlExchangeRecord exchange)
{
    string head = Encoding.ASCII.GetString(exchange.Received);
    int lineEnd = head.IndexOf("\r\n", StringComparison.Ordinal);
    string line = lineEnd < 0 ? head : head[..lineEnd];
    if (line.EndsWith(" HTTP/1.1"))
    {
        return line[..^" HTTP/1.1".Length];
    }

    return line;
}
