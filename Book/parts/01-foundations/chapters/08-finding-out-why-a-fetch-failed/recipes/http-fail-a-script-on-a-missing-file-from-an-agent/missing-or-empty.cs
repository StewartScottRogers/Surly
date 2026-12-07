// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tells a missing file from an empty one: the status from curl-mcp's transfer tool,
// and the exit code from its curl tool with --fail, against a server surl-mcp started.
// Run: dotnet run missing-or-empty.cs -- <tool> <path>
//   tool   transfer (the default) or curl
//   path   empty.txt (the default), which the server has with no bytes in it, or missing.txt
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string toolName = args.Length > 0 ? args[0] : "transfer";
string requestedPath = args.Length > 1 ? args[1] : "empty.txt";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

string serverUrl = await StartServerWithEmptyFileAsync(surl);
string fileUrl = serverUrl + requestedPath;

CallToolResult result;
if (toolName == "curl")
{
    result = await FetchWithCurlToolAsync(curl, fileUrl);
}
else
{
    result = await FetchWithTransferToolAsync(curl, fileUrl);
}

bool isToolError = result.IsError == true;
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

// A server on a free port holding one file with nothing in it.
static async Task<string> StartServerWithEmptyFileAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["empty.txt"] = "" },
    });
    return started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
}

// curl -f -s -w "%{http_code}" URL: the exit code says it, as in a script.
static async Task<CallToolResult> FetchWithCurlToolAsync(McpClient curl, string fileUrl)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-f", "-s", "-w", "%{http_code}", fileUrl },
    });
    JsonElement answer = ReadJsonAnswer(result);

    string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"exitCode: {answer.GetProperty("exitCode").GetRawText()}");
    Console.WriteLine($"standardOutput: {standardOutput}");
    PrintFailureKind(answer);
    return result;
}

// transfer: the status says it; an empty body looks the same either way.
static async Task<CallToolResult> FetchWithTransferToolAsync(McpClient curl, string fileUrl)
{
    var transferArguments = new Dictionary<string, object?> { ["url"] = fileUrl };
    CallToolResult result = await curl.CallToolAsync("transfer", transferArguments);
    JsonElement answer = ReadJsonAnswer(result);

    string bodyAsJson = answer.GetProperty("body").GetProperty("content").GetRawText();
    Console.WriteLine($"statusCode: {answer.GetProperty("statusCode").GetRawText()}");
    Console.WriteLine($"body: {bodyAsJson}");
    PrintFailureKind(answer);
    return result;
}

static void PrintFailureKind(JsonElement answer)
{
    JsonElement failure = answer.GetProperty("failure");
    bool hasFailed = failure.ValueKind is not JsonValueKind.Null;
    string failureKind = hasFailed ? failure.GetProperty("kind").GetString()! : "null";
    Console.WriteLine($"failure: {failureKind}");
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
