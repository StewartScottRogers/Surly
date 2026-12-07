// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent reads one slice of a file with curl-mcp, from a server surl-mcp started.
// Run: dotnet run read-slice.cs -- <tool> <first-last>
//   tool    transfer (the default), with a Range header; or curl, with -f -r
//   range   the bytes asked for, first and last counted from zero (100-199 by default)
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string toolName = args.Length > 0 ? args[0] : "transfer";
string requestedRange = args.Length > 1 ? args[1] : "100-199";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

string serverUrl = await StartRecordsServerAsync(surl);
string fileUrl = serverUrl + "records.txt";

bool usesCurlTool = toolName == "curl";
CallToolResult result = usesCurlTool
    ? await AskCurlToolAsync(curl, fileUrl, requestedRange)
    : await AskTransferAsync(curl, fileUrl, requestedRange);
JsonElement answer = ReadJsonAnswer(result);
if (usesCurlTool)
{
    PrintCurlToolAnswer(answer);
}
else
{
    PrintTransferAnswer(answer);
}

JsonElement failure = answer.GetProperty("failure");
string failureKind = failure.ValueKind == JsonValueKind.Null ? "null" : failure.GetProperty("kind").GetString()!;
bool isToolError = result.IsError == true;
Console.WriteLine($"failure: {failureKind}");
Console.WriteLine($"tool error: {(isToolError ? "yes" : "no")}");
return isToolError ? 1 : 0;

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

// records.txt is 300 bytes, thirty lines of ten, so byte 100 starts "record 10".
static async Task<string> StartRecordsServerAsync(McpClient surl)
{
    IEnumerable<string> records = Enumerable
        .Range(0, 30)
        .Select(i => $"record {i:00}\n");
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["records.txt"] = string.Concat(records) },
    });
    return started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
}

// curl -f -s -r RANGE -w "%{http_code}": a status of 400 or more makes curl exit 22.
static async Task<CallToolResult> AskCurlToolAsync(McpClient curl, string fileUrl, string requestedRange)
{
    string[] curlArguments = ["-f", "-s", "-r", requestedRange, "-w", "%{http_code}", fileUrl];
    return await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
}

// transfer: the range goes in a Range header; the answer is text, as JSON.
static async Task<CallToolResult> AskTransferAsync(McpClient curl, string fileUrl, string requestedRange)
{
    var headers = new JsonArray(new JsonObject { ["name"] = "Range", ["value"] = $"bytes={requestedRange}" });
    return await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = fileUrl,
        ["headers"] = headers,
    });
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

static void PrintCurlToolAnswer(JsonElement answer)
{
    string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"exitCode: {answer.GetProperty("exitCode").GetRawText()}");
    Console.WriteLine($"standardOutput: {standardOutput}");
}

static void PrintTransferAnswer(JsonElement answer)
{
    JsonElement contentRange = answer
        .GetProperty("headers")
        .EnumerateArray()
        .FirstOrDefault(header => header.GetProperty("name").GetString()!.Equals("Content-Range", StringComparison.OrdinalIgnoreCase));
    bool hasContentRange = contentRange.ValueKind != JsonValueKind.Undefined;
    string contentRangeText = hasContentRange ? contentRange.GetProperty("value").GetString()! : "(none)";
    JsonElement body = answer.GetProperty("body");

    Console.WriteLine($"statusCode: {answer.GetProperty("statusCode").GetRawText()}");
    Console.WriteLine($"Content-Range: {contentRangeText}");
    Console.WriteLine($"totalBytes: {body.GetProperty("totalBytes").GetRawText()}");
    Console.Write(body.GetProperty("content").GetString());
}
