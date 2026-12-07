// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent's side: two clients fetch one report from a surl-mcp server, one is answered 200 and one
// 400, and the agent puts their two requests side by side, as the server recorded them.
// Run: dotnet run compare-requests.cs [-- no-host | transfer]
//   (no argument)  the bad client writes its header with a space before the colon
//   no-host        the bad client sends no Host header
//   transfer       try the bad header through the transfer tool instead
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args.Length > 0 ? args[0] : "space";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The server: one report in memory on a free port.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["report.csv"] = "id,total\n1,40\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string reportUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "report.csv";

if (mode == "transfer")
{
    return await TryBadHeaderThroughTransferAsync();
}

// The two clients, through the curl tool, which sends -H headers as typed. Each call is a
// connection, and an exchange, of its own; -o keeps each body in a file under the root.
string[] goodHeaders = ["-H", "X-Api-Key: k123"];
string[] badHeaders = mode == "no-host"
    ? ["-H", "X-Api-Key: k123", "-H", "Host:"]
    : ["-H", "X-Api-Key : k123"];
await FetchReportAsync("good", goodHeaders);
await FetchReportAsync("bad", badHeaders);

bool hasRecordSettled = await WaitForEveryExchangeToEndAsync();
if (!hasRecordSettled)
{
    Console.WriteLine("the exchanges did not end within 10 s");
    return 1;
}

// Every exchange the server kept, each with its chunks in the order they crossed.
CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
List<JsonElement> exchanges = recorded.StructuredContent!.Value
    .GetProperty("exchanges")
    .EnumerateArray()
    .ToList();
JsonElement acceptedExchange = FindExchangeAnswered(exchanges, "200");
JsonElement refusedExchange = FindExchangeAnswered(exchanges, "400");
bool wasEitherExchangeCut = IsCut(acceptedExchange) || IsCut(refusedExchange);
if (wasEitherExchangeCut)
{
    Console.WriteLine("an exchange was cut at 64 KiB");
    return 1;
}

string[] acceptedRequestLines = ReadRequestLines(acceptedExchange);
string[] refusedRequestLines = ReadRequestLines(refusedExchange);
Console.WriteLine($"good: exchange {acceptedExchange.GetProperty("exchange_id").GetInt64()}, answered 200");
Console.WriteLine($"bad:  exchange {refusedExchange.GetProperty("exchange_id").GetInt64()}, answered 400");
PrintRequestDifference(acceptedRequestLines, refusedRequestLines);
PrintRefusalHead(refusedExchange);
return 0;

// transfer checks a header name before it sends anything, so it will not make the bad request.
async Task<int> TryBadHeaderThroughTransferAsync()
{
    var headers = new JsonArray { (JsonNode)new JsonObject { ["name"] = "X-Api-Key ", ["value"] = "k123" } };
    CallToolResult refusedCall = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = reportUrl,
        ["headers"] = headers,
    });
    using JsonDocument refusal = JsonDocument.Parse(refusedCall.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement failure = refusal.RootElement.GetProperty("failure");
    Console.WriteLine($"failure: {failure.GetProperty("kind").GetString()}");
    Console.WriteLine(failure.GetProperty("text").GetString());

    bool isToolError = refusedCall.IsError == true;
    Console.WriteLine($"tool error: {(isToolError ? "yes" : "no")}");
    return isToolError ? 1 : 0;
}

async Task FetchReportAsync(string clientName, string[] headers)
{
    string[] curlArguments = ["-s", "-o", $"{clientName}.out", "-w", "%{http_code}", .. headers, reportUrl];
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(ran.Content.OfType<TextContentBlock>().Single().Text);
    string status = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
    string body = File.ReadAllText(Path.Combine(workingFolder, $"{clientName}.out")).TrimEnd('\n');
    if (status == "200")
    {
        Console.WriteLine($"{clientName} client: 200");
        return;
    }

    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    Console.WriteLine($"{clientName} client: {status}, body {body}, exit {exitCode}");
}

// The record is whole once every exchange that started has ended: wait for that, at most 10 s.
async Task<bool> WaitForEveryExchangeToEndAsync()
{
    Stopwatch clock = Stopwatch.StartNew();
    while (await CountEventsAsync("exchange_ended") < await CountEventsAsync("exchange_started"))
    {
        if (clock.Elapsed > TimeSpan.FromSeconds(10))
        {
            return false;
        }

        await Task.Delay(100);
    }

    return true;
}

async Task<int> CountEventsAsync(string kind)
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { kind },
    });
    return events.StructuredContent!.Value.GetProperty("events").GetArrayLength();
}

static JsonElement FindExchangeAnswered(List<JsonElement> exchanges, string status) => exchanges
    .First(exchange => ReadFirstResponseChunk(exchange).StartsWith($"HTTP/1.1 {status} ", StringComparison.Ordinal));

static string ReadFirstResponseChunk(JsonElement exchange) => exchange
    .GetProperty("chunks")
    .EnumerateArray()
    .First(chunk => chunk.GetProperty("direction").GetString() == "sent")
    .GetProperty("data")
    .GetString()!;

static bool IsCut(JsonElement exchange) => exchange.GetProperty("is_cut").GetBoolean();

static string[] ReadRequestLines(JsonElement exchange) => exchange
    .GetProperty("chunks")
    .EnumerateArray()
    .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
    .SelectMany(chunk => chunk.GetProperty("data").GetString()!.Split("\r\n"))
    .Where(line => line.Length > 0)
    .ToArray();

// The lines only one of the two requests holds, then how many they share.
static void PrintRequestDifference(string[] acceptedRequestLines, string[] refusedRequestLines)
{
    foreach (string line in acceptedRequestLines.Except(refusedRequestLines))
    {
        Console.WriteLine($"- {line}");
    }

    foreach (string line in refusedRequestLines.Except(acceptedRequestLines))
    {
        Console.WriteLine($"+ {line}");
    }

    Console.WriteLine($"same: {acceptedRequestLines.Intersect(refusedRequestLines).Count()} lines");
}

// The answer the bad request got, head only: the server's word for it.
static void PrintRefusalHead(JsonElement refusedExchange)
{
    IEnumerable<string> headLines = ReadFirstResponseChunk(refusedExchange)
        .Split("\r\n")
        .TakeWhile(line => line.Length > 0)
        .Where(line => !line.StartsWith("Date:", StringComparison.Ordinal));
    foreach (string line in headLines)
    {
        Console.WriteLine($"< {line}");
    }
}

static async Task<McpClient> StartHostAsync(string hostName, string rootVariable, string rootFolder)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = hostName,
        Command = hostName,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    });
    return await McpClient.CreateAsync(transport);
}
