// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent downloads one large file from surl-mcp with curl-mcp's curl tool and --segments, then
// checks the copy's size and SHA-256 digest against the original and reads back the ranges the
// server received.
// Run: dotnet run segments.cs -- <scenario>
//   four       --segments 4 (the default)
//   one        --segments 1, an ordinary download
//   too-many   --segments 65, which curl refuses
//   missing    --segments 4 -f for a file the server does not have
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "four";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: 40,000 bytes that are the same on every run, seeded as base64. curl may send two
// segments over one connection, and get_exchanges shows the first 64 KiB of each connection, so a
// file this size keeps every request head in the server's record.
byte[] original = new byte[40_000];
new Random(2026).NextBytes(original);
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files_base64"] = new Dictionary<string, string> { ["big.bin"] = Convert.ToBase64String(original) },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

string segmentCount = scenario switch
{
    "one" => "1",
    "too-many" => "65",
    _ => "4",
};
string fileName = scenario == "missing" ? "missing.bin" : "big.bin";
const string CopyName = "copy.bin";
File.Delete(CopyName);

// The curl tool runs curl with these arguments. -s keeps the progress meter out and -S lets an error
// message through; -w prints the status, the Content-Range and the bytes downloaded at the end.
List<string> curlArguments = ["--segments", segmentCount, "-s", "-S", "-o", CopyName, "-w", "%{http_code} %header{content-range} %{size_download}\n"];
if (scenario == "missing")
{
    curlArguments.Add("-f");
}

curlArguments.Add(serverUrl + fileName);
CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments.ToArray() });
JsonElement answer = ParseToolAnswer(result);
bool isToolError = result.IsError == true;
JsonElement failure = answer.GetProperty("failure");
string failureKind = failure.ValueKind == JsonValueKind.Null ? "null" : failure.GetProperty("kind").GetString()!;
Console.WriteLine($"exitCode: {answer.GetProperty("exitCode")}");
Console.Write($"standardOutput: {answer.GetProperty("standardOutput").GetProperty("content").GetString()}");
Console.WriteLine($"failure: {failureKind}, tool error: {(isToolError ? "yes" : "no")}");
if (isToolError)
{
    string standardError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
    string firstErrorLine = standardError.Split('\n')[0].TrimEnd('\r');
    Console.WriteLine($"standardError: {firstErrorLine}");
    return 1;
}

// The agent's check: the copy has the original's length and the same SHA-256 digest.
byte[] copy = File.ReadAllBytes(CopyName);
bool isIdentical = SHA256.HashData(copy).SequenceEqual(SHA256.HashData(original));
Console.WriteLine($"{CopyName}: {copy.Length} bytes, SHA-256 {(isIdentical ? "identical" : "differs")}");

List<string> receivedRangeLines = await WaitForTheRangesTheServerReceivedAsync(int.Parse(segmentCount));
Console.WriteLine($"server received {receivedRangeLines.Count} Range headers");
foreach (string rangeLine in receivedRangeLines)
{
    Console.WriteLine($"  {rangeLine}");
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

// The server's side: get_exchanges holds each request head it received. Before it splits the file,
// curl asks for bytes 0-0 to learn the length, so N segments are N + 1 Range headers. The record can
// trail the client by a moment, so ask again until every range is there, for up to 10 s. One segment
// sends no Range header at all, so there is nothing to wait for.
async Task<List<string>> WaitForTheRangesTheServerReceivedAsync(int segments)
{
    int rangesToWaitFor = segments == 1 ? 0 : segments + 1;
    List<string> rangeLines = await RangeLinesInTheServerRecordAsync();
    Stopwatch waited = Stopwatch.StartNew();
    while (rangeLines.Count < rangesToWaitFor && waited.Elapsed.TotalSeconds < 10)
    {
        await Task.Delay(100);
        rangeLines = await RangeLinesInTheServerRecordAsync();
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
        .ThenBy(LastByteOf)
        .ToList();
}

static JsonElement ParseToolAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

// "Range: bytes=" is 13 characters; the first byte runs from there to the hyphen, the last after it.
static long FirstByteOf(string rangeLine) => long.Parse(rangeLine[13..rangeLine.IndexOf('-')]);

static long LastByteOf(string rangeLine) => long.Parse(rangeLine[(rangeLine.IndexOf('-') + 1)..]);
