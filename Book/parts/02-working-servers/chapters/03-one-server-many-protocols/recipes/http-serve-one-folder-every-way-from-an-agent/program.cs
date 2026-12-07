// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts one surl-mcp server on six schemes over one store, fetches the same file over each
// with curl-mcp's transfer, and compares the bytes with what read_file says the store holds.
// Run: dotnet run program.cs -- <case>
//   six           start with --allow-anonymous and fetch hello.txt six ways (the default)
//   warning       the same start, printing the log lines it answered
//   no-anonymous  start without --allow-anonymous and fetch over FTP
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "six";
bool shouldOnlyPrintTheLog = scenario == "warning";
bool shouldAllowAnonymous = scenario != "no-anonymous";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

string[] schemes = ["http", "ftp", "tftp", "gopher", "dict", "ws"];
JsonElement server = await StartSixWayServerAsync(surl, schemes, shouldAllowAnonymous);

if (shouldOnlyPrintTheLog)
{
    PrintLogLines(server);
    return 0;
}

string storedText = await ReadStoredFileAsync(surl, server);

// Gopher puts item type 0 before the path; DICT looks up the headword.
string[] pathsInListenOrder = ["hello.txt", "hello.txt", "hello.txt", "0/hello.txt", "d:hello.txt", "hello.txt"];
string[] boundUrls = server.GetProperty("bound_urls")
    .EnumerateArray()
    .Select(url => url.GetString()!)
    .ToArray();

bool wasAnyToolError = false;
for (int listener = 0; listener < schemes.Length; listener++)
{
    string scheme = schemes[listener];
    bool isSkippedWithoutAnonymous = !shouldAllowAnonymous && scheme != "ftp";
    if (isSkippedWithoutAnonymous)
    {
        continue;
    }

    string fileUrl = boundUrls[listener] + pathsInListenOrder[listener];
    bool wasToolError = await FetchAndReportAsync(curl, scheme, fileUrl, storedText);
    wasAnyToolError |= wasToolError;
}

return wasAnyToolError ? 1 : 0;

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

// surl-mcp: one server, six listen URLs on free ports, one file in memory.
static async Task<JsonElement> StartSixWayServerAsync(McpClient surl, string[] schemes, bool shouldAllowAnonymous)
{
    string[] listenUrls = schemes
        .Select(scheme => $"{scheme}://127.0.0.1:0")
        .ToArray();
    string[] serverArguments = shouldAllowAnonymous ? ["--allow-anonymous"] : [];
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = listenUrls,
        ["arguments"] = serverArguments,
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    return started.StructuredContent!.Value;
}

static void PrintLogLines(JsonElement server)
{
    foreach (JsonElement line in server.GetProperty("log_lines").EnumerateArray())
    {
        Console.WriteLine(line.GetString());
    }
}

// What the store holds, read directly rather than over a protocol.
static async Task<string> ReadStoredFileAsync(McpClient surl, JsonElement server)
{
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = server.GetProperty("server_id").GetString(),
        ["path"] = "/hello.txt",
    });
    JsonElement storedFile = read.StructuredContent!.Value;
    Console.WriteLine($"read_file: {storedFile.GetProperty("byte_count")} bytes");
    return storedFile.GetProperty("text").GetString()!;
}

// Prints one line for the fetch and answers whether the call was a tool error.
static async Task<bool> FetchAndReportAsync(McpClient curl, string scheme, string fileUrl, string storedText)
{
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = fileUrl });
    JsonElement answer = ReadJsonAnswer(fetched);
    bool isToolError = fetched.IsError == true;

    JsonElement failure = answer.GetProperty("failure");
    bool hasFailed = failure.ValueKind is not JsonValueKind.Null;
    if (hasFailed)
    {
        string toolErrorWord = isToolError ? "yes" : "no";
        Console.WriteLine($"{scheme}: failure {failure.GetProperty("text")}, tool error {toolErrorWord}");
        return isToolError;
    }

    JsonElement body = answer.GetProperty("body");
    string receivedText = body.GetProperty("content").GetString()!;
    string verdict = CompareWithStore(receivedText, storedText);
    Console.WriteLine($"{scheme}: statusCode {answer.GetProperty("statusCode")}, {body.GetProperty("totalBytes")} bytes, {verdict}");
    return isToolError;
}

static string CompareWithStore(string receivedText, string storedText)
{
    if (receivedText == storedText)
    {
        return "same as read_file";
    }

    // DICT sends the definition with its lines ended in CR LF, then a line holding a dot.
    string dictDefinition = "\r\n" + storedText.Replace("\n", "\r\n") + ".\r\n";
    bool isADictReplyHoldingIt = receivedText.Contains(dictDefinition);
    if (isADictReplyHoldingIt)
    {
        return "a DICT reply holding it";
    }

    return "different";
}

// curl-mcp answers in text, as JSON.
static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
