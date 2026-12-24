// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A client run of fifty requests against an in-process server; afterwards the test narrows the
// recorded exchanges to each answer of 400 or more and the request that caused it.
// Run: dotnet run find-failed-request.cs [-- clean]
//   (no argument)  fetch reports 1 to 50; report 37 is missing
//   clean          fetch reports 1 to 36, which are all there
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Surl.Api;
using Surl.Output;

bool isCleanRun = args is ["clean", ..];
int lastReport = isCleanRun ? 36 : 50;

// The server records every exchange and keeps its verbose log in memory: reports 1 to 50 but 37.
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    RecordExchanges = true,
    Log = TextWriter.Synchronized(serverLog),
    LogLevel = LogLevel.Verbose,
};
foreach (int reportNumber in Enumerable.Range(1, 50).Where(number => number != 37))
{
    options.Files[$"reports/report-{reportNumber}.csv"] = Encoding.ASCII.GetBytes($"id,total\n{reportNumber},40\n");
}
await using SurlServer server = await SurlServer.StartAsync(options);

int okCount = await FetchReportsAsync(server.BoundUrl, lastReport);
Console.WriteLine($"run: {lastReport} requests, {okCount} answered 200");

bool hasRecordCompleted = await WaitForEveryExchangeToEndAsync(server, TimeSpan.FromSeconds(10));
if (!hasRecordCompleted)
{
    Console.WriteLine("the exchanges did not end within 10 s");
    return 1;
}
Console.WriteLine($"exchanges: {server.Exchanges.Count}");

// Walk every exchange's chunks in the order they crossed: a received chunk that starts with a
// request line is a request; a sent chunk that starts with a status of 400 or more is a failing answer.
int requestCount = 0;
int failedCount = 0;
string[] serverLogLines = serverLog.ToString().Split('\n');
foreach (SurlExchangeRecord exchange in server.Exchanges)
{
    WalkExchange(exchange);
}
Console.WriteLine($"{requestCount} requests, {failedCount} answered 400 or more");
return failedCount > 0 ? 0 : 1;

void WalkExchange(SurlExchangeRecord exchange)
{
    string[] requestHead = [];
    foreach (SurlExchangeChunk chunk in exchange.Chunks)
    {
        string[] lines = Encoding.ASCII.GetString(chunk.Bytes.Span).Split("\r\n");
        if (chunk.Direction == SurlExchangeDirection.Received && IsRequestLine(lines[0]))
        {
            requestCount++;
            requestHead = HeadOf(lines);
            continue;
        }

        if (chunk.Direction == SurlExchangeDirection.Sent && IsFailingStatusLine(lines[0]))
        {
            failedCount++;
            ReportFailure(exchange.ExchangeId, requestHead, lines);
        }
    }
}

void ReportFailure(long exchangeId, string[] requestHead, string[] answerLines)
{
    Console.WriteLine($"request {requestCount} of the run, exchange {exchangeId}");
    foreach (string line in requestHead)
    {
        Console.WriteLine($"> {line}");
    }

    // The server's reason: its event line for this request, by method and path.
    string exchangePrefix = $"#{exchangeId} * ";
    string methodAndPath = string.Join(' ', requestHead[0].Split(' ')[..2]);
    IEnumerable<string> reasonLines = serverLogLines
        .Where(line => line.StartsWith($"{exchangePrefix}{methodAndPath}: ", StringComparison.Ordinal));
    foreach (string line in reasonLines)
    {
        Console.WriteLine($"* {line.TrimEnd('\r')[exchangePrefix.Length..]}");
    }

    IEnumerable<string> answerHead = HeadOf(answerLines)
        .Where(line => !line.StartsWith("Date: ", StringComparison.Ordinal));
    foreach (string line in answerHead)
    {
        Console.WriteLine($"< {line}");
    }
    Console.WriteLine();
}

// The client run: one client, one request after another.
static async Task<int> FetchReportsAsync(Uri baseUrl, int lastReport)
{
    int answeredOkCount = 0;
    await using CurlClient client = CurlClient.Create();
    for (int reportNumber = 1; reportNumber <= lastReport; reportNumber++)
    {
        var request = new CurlRequest(HttpMethod.Get, $"{baseUrl}reports/report-{reportNumber}.csv");
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        await body.CopyToAsync(Stream.Null);
        if (response.StatusCode == 200)
        {
            answeredOkCount++;
        }
    }
    return answeredOkCount;
}

// The record is whole once every exchange that started has ended.
static async Task<bool> WaitForEveryExchangeToEndAsync(SurlServer server, TimeSpan limit)
{
    var startedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeStarted };
    var endedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded };
    Stopwatch clock = Stopwatch.StartNew();
    while (server.FindEvents(endedQuery).Count() < server.FindEvents(startedQuery).Count())
    {
        if (clock.Elapsed > limit)
        {
            return false;
        }

        await Task.Delay(100);
    }
    return true;
}

static bool IsRequestLine(string line) => line.EndsWith(" HTTP/1.1", StringComparison.Ordinal);

static bool IsFailingStatusLine(string line)
{
    if (!line.StartsWith("HTTP/1.1 ", StringComparison.Ordinal))
    {
        return false;
    }

    int statusCode = int.Parse(line.Split(' ')[1]);
    return statusCode >= 400;
}

static string[] HeadOf(string[] lines) => lines.TakeWhile(line => line.Length > 0).ToArray();
