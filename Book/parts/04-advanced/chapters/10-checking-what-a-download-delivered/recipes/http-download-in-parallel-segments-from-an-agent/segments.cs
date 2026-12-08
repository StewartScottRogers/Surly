// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches a file from surl-mcp as four byte ranges at once with curl-mcp, joins them in
// order, compares the result with the original, and reads back the ranges the server received.
// Run: dotnet run segments.cs -- <case>
//   transfer       four transfer calls at once, one Range header each (the default)
//   curl           one curl tool call, four transfers with --parallel, each saved to a file
//   slow           as transfer, against a server that holds every request 1 s
//   past-the-end   one transfer for a range that starts after the last byte
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "transfer";
bool isServerSlow = scenario == "slow";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: 400,000 bytes that are the same on every run, seeded as base64.
byte[] original = new byte[400_000];
new Random(2026).NextBytes(original);
string[] serverArguments = isServerSlow ? ["--fault", "delay;stage=command;ms=1000"] : [];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files_base64"] = new Dictionary<string, string> { ["big.bin"] = Convert.ToBase64String(original) },
    ["arguments"] = serverArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string fileUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "big.bin";
string[] ranges = ["0-99999", "100000-199999", "200000-299999", "300000-399999"];

if (scenario == "past-the-end")
{
    await ShowTheRefusalOfARangePastTheEndAsync();
    return 0;
}

byte[][] segments = scenario == "curl"
    ? await FetchSegmentsWithOneCurlCallAsync()
    : await FetchSegmentsWithATransferEachAsync();

// Join in range order and compare digests.
byte[] joined = segments
    .SelectMany(segment => segment)
    .ToArray();
bool isIdentical = SHA256.HashData(joined).SequenceEqual(SHA256.HashData(original));
string verdict = isIdentical ? "identical" : "differs";
Console.WriteLine($"joined: {joined.Length} bytes, {verdict}");

List<string> receivedRangeLines = await WaitForTheRangesTheServerReceivedAsync();
foreach (string rangeLine in receivedRangeLines)
{
    Console.WriteLine($"server received {rangeLine}");
}

if (isServerSlow)
{
    int mostOpenAtOnce = await MostConnectionsOpenAtOnceAsync();
    Console.WriteLine($"connections open at once: {mostOpenAtOnce}");
}

return isIdentical ? 0 : 1;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}

async Task ShowTheRefusalOfARangePastTheEndAsync()
{
    JsonElement refused = await TransferAsync("800000-899999");
    string contentRange = Header(refused, "Content-Range");
    string failure = refused.GetProperty("failure").GetRawText();
    Console.WriteLine($"statusCode: {refused.GetProperty("statusCode")}, Content-Range {contentRange}, failure: {failure}");
}

// curl: one command line, a transfer per range separated by --next, run side by side. curl may
// reuse a finished connection for a later range; Connection: close gives each range its own, so
// each request head is the first thing in its own exchange of the server's record.
async Task<byte[][]> FetchSegmentsWithOneCurlCallAsync()
{
    var curlArguments = new List<string> { "--parallel", "--parallel-immediate" };
    for (int index = 0; index < ranges.Length; index++)
    {
        if (index > 0)
        {
            curlArguments.Add("--next");
        }

        curlArguments.AddRange(["-s", "-f", "-H", "Connection: close", "-r", ranges[index], "-o", $"segment{index}", fileUrl]);
    }

    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments.ToArray() });
    JsonElement answer = ParseToolAnswer(result);
    Console.WriteLine($"exitCode: {answer.GetProperty("exitCode")}");

    return Enumerable.Range(0, ranges.Length)
        .Select(index => File.ReadAllBytes($"segment{index}"))
        .ToArray();
}

// transfer: one call per range, all four sent before any answer is awaited.
async Task<byte[][]> FetchSegmentsWithATransferEachAsync()
{
    JsonElement[] answers = await Task.WhenAll(ranges.Select(TransferAsync));
    foreach (JsonElement answer in answers)
    {
        JsonElement body = answer.GetProperty("body");
        string contentRange = Header(answer, "Content-Range");
        Console.WriteLine($"{answer.GetProperty("statusCode")} {contentRange}, isBase64 {body.GetProperty("isBase64")}, isTruncated {body.GetProperty("isTruncated")}");
    }

    return answers
        .Select(answer => answer.GetProperty("body").GetProperty("content").GetString()!)
        .Select(Convert.FromBase64String)
        .ToArray();
}

// The server's side: get_exchanges holds each request head it received, up to 64 KiB per exchange
// (so one request per connection). The record can trail the client by a moment, so ask again until
// all four ranges are there, for up to 10 s.
async Task<List<string>> WaitForTheRangesTheServerReceivedAsync()
{
    List<string> rangeLines = [];
    Stopwatch waited = Stopwatch.StartNew();
    while (rangeLines.Count < 4 && waited.Elapsed.TotalSeconds < 10)
    {
        rangeLines = await RangeLinesInTheServerRecordAsync();
        await Task.Delay(100);
    }

    return rangeLines;
}

async Task<List<string>> RangeLinesInTheServerRecordAsync()
{
    CallToolResult seen = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    return seen.StructuredContent!.Value.GetProperty("exchanges").EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .SelectMany(chunk => chunk.GetProperty("data").GetString()!.Split("\r\n"))
        .Where(line => line.StartsWith("Range: "))
        .OrderBy(FirstByteOf)
        .ToList();
}

// get_events: connections opened and closed, in order. The most open at once were in flight together.
async Task<int> MostConnectionsOpenAtOnceAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_started", "exchange_ended" },
    });
    IEnumerable<JsonElement> eventsInOrder = result.StructuredContent!.Value.GetProperty("events").EnumerateArray()
        .OrderBy(serverEvent => serverEvent.GetProperty("sequence").GetInt64());

    int openNow = 0;
    int mostOpen = 0;
    foreach (JsonElement serverEvent in eventsInOrder)
    {
        bool isOpening = serverEvent.GetProperty("kind").GetString() == "exchange_started";
        openNow += isOpening ? 1 : -1;
        mostOpen = Math.Max(mostOpen, openNow);
    }

    return mostOpen;
}

async Task<JsonElement> TransferAsync(string range)
{
    var headers = new JsonArray { (JsonNode)new JsonObject { ["name"] = "Range", ["value"] = $"bytes={range}" } };
    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = fileUrl, ["headers"] = headers });
    return ParseToolAnswer(result);
}

static JsonElement ParseToolAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

// "Range: bytes=" is 13 characters; the first byte runs from there to the hyphen.
static long FirstByteOf(string rangeLine) => long.Parse(rangeLine[13..rangeLine.IndexOf('-')]);

static string Header(JsonElement answer, string name) => answer.GetProperty("headers").EnumerateArray()
    .First(header => header.GetProperty("name").GetString()!.Equals(name, StringComparison.OrdinalIgnoreCase))
    .GetProperty("value")
    .GetString()!;
