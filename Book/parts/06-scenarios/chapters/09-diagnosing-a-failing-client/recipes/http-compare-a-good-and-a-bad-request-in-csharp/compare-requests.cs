// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Two clients fetch one report from an in-process server; one is answered 200 and one 400. The test
// puts their two requests side by side, as the server recorded them, and prints the lines that differ.
// Run: dotnet run compare-requests.cs [-- no-host]
//   (no argument)  the bad client writes its header with a space before the colon
//   no-host        the bad client sends no Host header
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Surl.Api;
using Surl.Output;

bool shouldOmitHost = args is ["no-host", ..];

// The server records every exchange and keeps its verbose log in memory.
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    RecordExchanges = true,
    Log = TextWriter.Synchronized(serverLog),
    LogLevel = LogLevel.Verbose,
};
options.Files["report.csv"] = "id,total\n1,40\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
string reportUrl = $"{server.BoundUrl}report.csv";

// Each client on a CurlClient of its own, so on a connection, and an exchange, of its own.
var goodRequest = new CurlRequest(HttpMethod.Get, reportUrl) { Headers = [new("X-Api-Key", "k123")] };
CurlRequest badRequest = BuildBadRequest(reportUrl, shouldOmitHost);
await FetchAndReportAsync("good", goodRequest);
await FetchAndReportAsync("bad", badRequest);

bool hasRecordCompleted = await WaitForEveryExchangeToEndAsync(server, TimeSpan.FromSeconds(10));
if (!hasRecordCompleted)
{
    Console.WriteLine("the exchanges did not end within 10 s");
    return 1;
}

// The exchange answered 200 and the one answered 400, by the status line the server sent.
SurlExchangeRecord acceptedExchange = FindExchangeAnswered(server, "200");
SurlExchangeRecord refusedExchange = FindExchangeAnswered(server, "400");
string[] acceptedRequestLines = RequestLines(acceptedExchange);
string[] refusedRequestLines = RequestLines(refusedExchange);
Console.WriteLine($"good: exchange {acceptedExchange.ExchangeId}, answered 200");
Console.WriteLine($"bad:  exchange {refusedExchange.ExchangeId}, answered 400");

// The lines only one of the two requests holds, then how many they share.
foreach (string line in acceptedRequestLines.Except(refusedRequestLines))
{
    Console.WriteLine($"- {line}");
}
foreach (string line in refusedRequestLines.Except(acceptedRequestLines))
{
    Console.WriteLine($"+ {line}");
}
int sharedLineCount = acceptedRequestLines.Intersect(refusedRequestLines).Count();
Console.WriteLine($"same: {sharedLineCount} lines");

// Why the server refused it, in its own words: its log lines for that exchange.
string exchangePrefix = $"#{refusedExchange.ExchangeId} * ";
IEnumerable<string> refusalLogLines = serverLog.ToString()
    .Split('\n')
    .Where(line => line.StartsWith(exchangePrefix, StringComparison.Ordinal))
    .Where(line => line.Contains("answered 400"));
foreach (string line in refusalLogLines)
{
    string reason = line.TrimEnd('\r')[exchangePrefix.Length..];
    Console.WriteLine($"why:  {reason}");
}
return 0;

static CurlRequest BuildBadRequest(string url, bool shouldOmitHost)
{
    if (shouldOmitHost)
    {
        return new CurlRequest(HttpMethod.Get, url) { Headers = [new("X-Api-Key", "k123")], RemovedHeaders = ["Host"] };
    }

    return new CurlRequest(HttpMethod.Get, url) { Headers = [new("X-Api-Key ", "k123")] };
}

static async Task FetchAndReportAsync(string clientName, CurlRequest request)
{
    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string bodyText = await new StreamReader(body).ReadToEndAsync();
    if (response.StatusCode == 200)
    {
        Console.WriteLine($"{clientName} client: 200");
        return;
    }

    string connection = response.Headers
        .FirstOrDefault(header => header.Key.Equals("Connection", StringComparison.OrdinalIgnoreCase))
        .Value ?? "(none)";
    Console.WriteLine($"{clientName} client: {response.StatusCode}, body {bodyText.TrimEnd('\n')}, Connection {connection}");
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

static SurlExchangeRecord FindExchangeAnswered(SurlServer server, string status) =>
    server.Exchanges.First(exchange => Encoding.ASCII.GetString(exchange.Sent).StartsWith($"HTTP/1.1 {status} ", StringComparison.Ordinal));

static string[] RequestLines(SurlExchangeRecord exchange) =>
    Encoding.ASCII.GetString(exchange.Received)
        .Split("\r\n")
        .Where(line => line.Length > 0)
        .ToArray();
