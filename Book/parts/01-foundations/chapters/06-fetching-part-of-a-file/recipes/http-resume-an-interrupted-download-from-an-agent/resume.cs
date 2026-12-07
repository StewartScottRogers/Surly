// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent finds a partial download and resumes it with curl -C - through curl-mcp, then checks
// the file against what surl-mcp holds.
// Run: dotnet run resume.cs -- [mode [file]]
//   mode   resume (the default): curl -C -
//          if-range-old: the same, with an If-Range header holding an old date
//   file   the partial file, inside the folder both hosts are confined to (dl/records.txt by default)
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args.Length > 0 ? args[0] : "resume";
string partialFilePath = args.Length > 1 ? args[1] : "dl/records.txt";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

(string serverId, string serverUrl) = await StartRecordsServerAsync(surl);
string fileUrl = serverUrl + "records.txt";

long lengthOnDisk = File.Exists(partialFilePath) ? new FileInfo(partialFilePath).Length : 0;
Console.WriteLine($"partial: {lengthOnDisk} bytes");

// curl-mcp: curl -C - works out the offset from the file, as on the console.
var curlArguments = new List<string> { "-s", "-C", "-" };
if (mode == "if-range-old")
{
    curlArguments.AddRange(["-H", "If-Range: Wed, 01 Jan 2020 00:00:00 GMT"]);
}

curlArguments.AddRange(["-o", partialFilePath, "-w", "%{http_code} %{size_download}", fileUrl]);
CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments.ToArray() });
JsonElement answer = ReadJsonAnswer(result);
string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
Console.WriteLine($"exitCode: {answer.GetProperty("exitCode").GetRawText()}");
Console.WriteLine($"standardOutput: {standardOutput.Trim()}");

// surl-mcp's get_exchanges: the request as the server received it.
JsonElement record = await WaitForRecordAsync(surl, serverId, EndsWithReply);
string requestHead = FindRequestHead(record);
string rangeLine = requestHead
    .Split("\r\n")
    .FirstOrDefault(line => line.StartsWith("Range:", StringComparison.Ordinal))
    ?? "Range: (none)";
Console.WriteLine($"request: {rangeLine}");

// surl-mcp's read_file: what the server holds, against the file on disk.
string heldByServer = await ReadServerFileAsync(surl, serverId, "/records.txt");
string joined = Encoding.UTF8.GetString(await File.ReadAllBytesAsync(partialFilePath));
bool isIdentical = joined == heldByServer;
bool isToolError = result.IsError == true;
Console.WriteLine($"file: {joined.Length} bytes, identical to read_file: {(isIdentical ? "yes" : "no")}");
Console.WriteLine($"tool error: {(isToolError ? "yes" : "no")}");

bool hasSucceeded = isIdentical && !isToolError;
return hasSucceeded ? 0 : 1;

static async Task<McpClient> StartHostAsync(string command, string rootVariable, string rootFolder)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

// surl-mcp: records.txt is 300 bytes, thirty lines of ten, held in memory.
static async Task<(string ServerId, string ServerUrl)> StartRecordsServerAsync(McpClient surl)
{
    IEnumerable<string> records = Enumerable
        .Range(0, 30)
        .Select(i => $"record {i:00}\n");
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["records.txt"] = string.Concat(records) },
    });
    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;
    return (serverId, serverUrl);
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

// The first chunk the server received in the newest exchange holds the whole request head.
static string FindRequestHead(JsonElement record)
{
    JsonElement newestExchange = record.GetProperty("exchanges").EnumerateArray().Last();
    return newestExchange
        .GetProperty("chunks")
        .EnumerateArray()
        .First(chunk => DirectionOf(chunk) == "received")
        .GetProperty("data")
        .GetString()!;
}

static async Task<string> ReadServerFileAsync(McpClient surl, string serverId, string path)
{
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = path,
    });
    return read.StructuredContent!.Value.GetProperty("text").GetString()!;
}

// get_exchanges, asked again until the record holds what isReady looks for and two answers 100 ms apart
// agree: the server's record can trail curl by a moment. At most 10 s, then the last answer.
static async Task<JsonElement> WaitForRecordAsync(McpClient surl, string serverId, Func<JsonElement, bool> isReady)
{
    JsonElement previousAnswer = default;
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["after_exchange_id"] = 0,
        });
        JsonElement answer = result.StructuredContent!.Value.Clone();
        bool hasPreviousAnswer = previousAnswer.ValueKind != JsonValueKind.Undefined;
        bool isUnchangedSincePrevious = hasPreviousAnswer && answer.GetRawText() == previousAnswer.GetRawText();
        if (isReady(answer) && isUnchangedSincePrevious)
        {
            return answer;
        }

        previousAnswer = answer;
        await Task.Delay(100);
    }

    return previousAnswer;
}

// True once the newest exchange ends with something the server sent, as every finished exchange here does.
static bool EndsWithReply(JsonElement answer)
{
    JsonElement newestExchange = answer.GetProperty("exchanges").EnumerateArray().LastOrDefault();
    if (newestExchange.ValueKind is not JsonValueKind.Object)
    {
        return false;
    }

    JsonElement finalChunk = newestExchange.GetProperty("chunks").EnumerateArray().LastOrDefault();
    if (finalChunk.ValueKind is not JsonValueKind.Object)
    {
        return false;
    }

    return DirectionOf(finalChunk) == "sent";
}

static string? DirectionOf(JsonElement chunk) => chunk.GetProperty("direction").GetString();
