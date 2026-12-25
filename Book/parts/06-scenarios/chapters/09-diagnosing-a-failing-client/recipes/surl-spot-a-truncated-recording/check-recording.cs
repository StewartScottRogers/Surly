// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that judges a client by the exchanges the server recorded checks first that the record is
// whole: no exchange dropped for room, none cut short. A run of nine fetches, one of them a large file,
// fills a small recording; the check names what is missing and the test refuses to pass on it.
// Run: dotnet run check-recording.cs [-- case]
//   (no argument)  room for 5 exchanges of at most 4 KiB each: the check fails
//   roomy          surl's default room: the check passes
//   events         room for every exchange, but for only 10 events
//   not-recording  RecordExchanges off: there is no record to check
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Surl.Api;

string recordingCase = args.Length > 0 ? args[0] : "small";

SurlServerOptions options = CreateServerOptions(recordingCase);
options.Files["status.txt"] = "orders api: up\n"u8.ToArray();
options.Files["export.csv"] = Encoding.ASCII.GetBytes(BuildOrderExport());
await using SurlServer server = await SurlServer.StartAsync(options);

// The run: eight status checks and one export, each on its own connection, so each is one exchange.
string[] paths = [.. Enumerable.Repeat("status.txt", 8), "export.csv"];
foreach (string path in paths)
{
    await FetchOnItsOwnConnectionAsync($"{server.BoundUrl}{path}");
}

// Before judging the client, the test checks that the record is whole.
long droppedExchangeCount;
try
{
    droppedExchangeCount = server.DroppedExchangeCount;
}
catch (InvalidOperationException notRecording)
{
    Console.WriteLine($"no record: {notRecording.GetType().Name}");
    return 1;
}

IReadOnlyList<SurlExchangeRecord> keptExchanges = server.Exchanges;
List<SurlExchangeRecord> truncatedExchanges = keptExchanges
    .Where(exchange => exchange.IsTruncated)
    .ToList();
Console.WriteLine($"{paths.Length} fetches, {keptExchanges.Count} exchanges kept, {droppedExchangeCount} dropped, {truncatedExchanges.Count} truncated, {server.DroppedEventCount} events dropped");
foreach (SurlExchangeRecord exchange in truncatedExchanges)
{
    ReportTruncatedExchange(exchange);
}

bool isRecordingPartial = droppedExchangeCount > 0 || truncatedExchanges.Count > 0 || server.DroppedEventCount > 0;
if (isRecordingPartial)
{
    Console.WriteLine("FAIL: the recording is partial; raise the limits or record a shorter run");
    return 1;
}

Console.WriteLine("the recording is whole");
return 0;

// The server records every exchange; how much it keeps is the case's choice.
static SurlServerOptions CreateServerOptions(string recordingCase)
{
    var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = recordingCase != "not-recording" };
    if (recordingCase == "small")
    {
        options.MaxRecordedExchanges = 5;
        options.MaxRecordedBytesPerExchange = 4096;
    }

    if (recordingCase == "events")
    {
        options.MaxRecordedEvents = 10;
    }

    return options;
}

static string BuildOrderExport()
{
    IEnumerable<string> orderLines = Enumerable
        .Range(1, 1000)
        .Select(orderNumber => $"{orderNumber:D6},order\n");
    return string.Concat(orderLines);
}

static async Task FetchOnItsOwnConnectionAsync(string url)
{
    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, url), CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
}

static void ReportTruncatedExchange(SurlExchangeRecord exchange)
{
    string requestLine = Encoding.ASCII.GetString(exchange.Received).Split("\r\n")[0];
    int keptByteCount = exchange.Received.Length + exchange.Sent.Length;
    string keptBytesText = keptByteCount <= 4096 ? "at most 4096" : $"{keptByteCount}";
    Console.WriteLine($"truncated: exchange {exchange.ExchangeId}, {requestLine}, {keptBytesText} bytes kept");
}
