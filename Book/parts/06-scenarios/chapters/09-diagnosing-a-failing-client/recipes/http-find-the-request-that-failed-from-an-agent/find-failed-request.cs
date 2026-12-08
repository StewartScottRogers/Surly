// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent's side: a client run of fifty requests against a surl-mcp server, then the recorded
// exchanges narrowed to each answer of 400 or more and the request that caused it.
// Run: dotnet run find-failed-request.cs [-- clean]
//   (no argument)  fetch reports 1 to 50; report 37 is missing
//   clean          fetch reports 1 to 36, which are all there
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

bool isCleanRun = args is ["clean", ..];
int lastReport = isCleanRun ? 36 : 50;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string here = Directory.GetCurrentDirectory();
await using McpClient surl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "surl-mcp", Command = "surl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["SURL_MCP_ROOT"] = here },
}));
await using McpClient curl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "curl-mcp", Command = "curl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["CURL_MCP_ROOT"] = here },
}));

// The server: reports 1 to 50 but 37, in memory, on a free port.
Dictionary<string, string> reportFiles = Enumerable.Range(1, 50)
    .Where(number => number != 37)
    .ToDictionary(number => $"reports/report-{number}.csv", number => $"id,total\n{number},40\n");
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = reportFiles,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string baseUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// The client run: one curl tool call over a URL glob, a status line per request.
CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?>
{
    ["args"] = new[] { "-s", "--create-dirs", "-o", "got/#1.csv", "-w", "%{http_code}\n", $"{baseUrl}reports/report-[1-{lastReport}].csv" },
});
using JsonDocument run = JsonDocument.Parse(ran.Content.OfType<TextContentBlock>().Single().Text);
string[] statusCodes = run.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!
    .Split('\n')
    .Select(line => line.Trim())
    .Where(line => line.Length > 0)
    .ToArray();
int okCount = statusCodes.Count(code => code == "200");
int curlExitCode = run.RootElement.GetProperty("exitCode").GetInt32();
Console.WriteLine($"run: {statusCodes.Length} requests, {okCount} answered 200, exit {curlExitCode}");

bool hasRecordCompleted = await WaitForEveryExchangeToEndAsync(TimeSpan.FromSeconds(10));
if (!hasRecordCompleted)
{
    Console.WriteLine("the exchanges did not end within 10 s");
    return 1;
}

// Walk every exchange's chunks in the order they crossed: a received chunk that starts with a
// request line is a request; a sent chunk that starts with a status of 400 or more is a failing answer.
CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
List<JsonElement> exchanges = recorded.StructuredContent!.Value.GetProperty("exchanges").EnumerateArray().ToList();
Console.WriteLine($"exchanges: {exchanges.Count}");
int requestCount = 0;
int failedCount = 0;
foreach (JsonElement exchange in exchanges)
{
    await WalkExchangeAsync(exchange);
}
Console.WriteLine($"{requestCount} requests, {failedCount} answered 400 or more");
return failedCount > 0 ? 0 : 1;

async Task WalkExchangeAsync(JsonElement exchange)
{
    long exchangeId = exchange.GetProperty("exchange_id").GetInt64();
    // get_exchanges keeps at most 64 KiB of an exchange; past that the record is cut.
    if (exchange.GetProperty("is_cut").GetBoolean())
    {
        Console.WriteLine($"exchange {exchangeId} is cut at 64 KiB");
    }

    string[] requestHead = [];
    foreach (JsonElement chunk in exchange.GetProperty("chunks").EnumerateArray())
    {
        string[] lines = chunk.GetProperty("data").GetString()!.Split("\r\n");
        string direction = chunk.GetProperty("direction").GetString()!;
        if (direction == "received" && IsRequestLine(lines[0]))
        {
            requestCount++;
            requestHead = HeadOf(lines);
            continue;
        }

        if (direction == "sent" && IsFailingStatusLine(lines[0]))
        {
            failedCount++;
            await ReportFailureAsync(exchangeId, requestHead, lines);
        }
    }
}

async Task ReportFailureAsync(long exchangeId, string[] requestHead, string[] answerLines)
{
    Console.WriteLine($"request {requestCount} of the run, exchange {exchangeId}");
    foreach (string line in requestHead)
    {
        Console.WriteLine($"> {line}");
    }
    IEnumerable<string> answerHead = HeadOf(answerLines)
        .Where(line => !line.StartsWith("Date: ", StringComparison.Ordinal));
    foreach (string line in answerHead)
    {
        Console.WriteLine($"< {line}");
    }

    // Why: ask the server's store for the path the request named.
    string requestedPath = requestHead[0].Split(' ')[1];
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?> { ["server_id"] = serverId, ["path"] = requestedPath });
    string readResult = read.IsError == true
        ? read.Content.OfType<TextContentBlock>().Single().Text
        : "the file is there";
    Console.WriteLine($"read_file: {readResult}");
    Console.WriteLine();
}

// The record is whole once every exchange that started has ended.
async Task<bool> WaitForEveryExchangeToEndAsync(TimeSpan limit)
{
    Stopwatch clock = Stopwatch.StartNew();
    while (await CountEventsAsync("exchange_ended") < await CountEventsAsync("exchange_started"))
    {
        if (clock.Elapsed > limit)
        {
            return false;
        }

        await Task.Delay(100);
    }
    return true;
}

async Task<int> CountEventsAsync(string kind)
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?> { ["server_id"] = serverId, ["kinds"] = new[] { kind } });
    return events.StructuredContent!.Value.GetProperty("events").GetArrayLength();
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
