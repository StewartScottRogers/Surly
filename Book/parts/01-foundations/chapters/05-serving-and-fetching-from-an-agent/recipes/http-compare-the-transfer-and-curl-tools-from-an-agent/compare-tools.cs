// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches the same path from a surl-mcp server with curl-mcp's transfer tool and with its
// curl tool, and prints what each answer holds.
// Run: dotnet run compare-tools.cs -- <case>
//   hello    fetch hello.txt both ways (the default)
//   missing  fetch a path that is not there both ways, and with curl -f
//   save     save hello.txt to a file with the curl tool
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "hello";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

string serverUrl = await StartServerAsync(surl);
string fileName = scenario == "missing" ? "missing.txt" : "hello.txt";
string fileUrl = serverUrl + fileName;

if (scenario == "save")
{
    await SaveWithCurlAsync(curl, fileUrl);
    return 0;
}

await FetchWithTransferAsync(curl, fileUrl);

// curl: a command line; the answer is what the command printed and its exit code.
JsonElement printed = await RunCurlAsync(curl, "-s", fileUrl);
Console.WriteLine($"curl: exitCode {printed.GetProperty("exitCode")}, standardOutput {QuoteContent(printed.GetProperty("standardOutput"))}");
if (scenario == "missing")
{
    JsonElement failed = await RunCurlAsync(curl, "-s", "-f", "-w", "%{http_code}", fileUrl);
    Console.WriteLine($"curl -f: exitCode {failed.GetProperty("exitCode")}, standardOutput {QuoteContent(failed.GetProperty("standardOutput"))}, failure {failed.GetProperty("failure").GetProperty("text")}");
}

return 0;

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

static async Task<string> StartServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    return started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
}

// Only the curl tool writes to disk, and only inside CURL_MCP_ROOT.
static async Task SaveWithCurlAsync(McpClient curl, string fileUrl)
{
    string savedPath = Path.Combine("downloads", "hello.txt");
    if (File.Exists(savedPath))
    {
        File.Delete(savedPath);
    }

    JsonElement saved = await RunCurlAsync(curl, "-s", "--create-dirs", "-o", "downloads/hello.txt", "-w", "%{http_code}", fileUrl);
    Console.WriteLine($"curl: exitCode {saved.GetProperty("exitCode")}, standardOutput {QuoteContent(saved.GetProperty("standardOutput"))}");
    Console.WriteLine($"downloads/hello.txt: {QuoteOnOneLine(File.ReadAllText(savedPath))}");
}

// transfer: one request as fields; the answer is the response, taken apart.
static async Task FetchWithTransferAsync(McpClient curl, string fileUrl)
{
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = fileUrl });
    JsonElement response = ReadJsonAnswer(fetched);
    string? contentType = FindHeaderValue(response, "Content-Type");
    string toolError = fetched.IsError == true ? "yes" : "no";
    Console.WriteLine($"transfer: statusCode {response.GetProperty("statusCode")}, Content-Type {contentType ?? "none"}, body {QuoteContent(response.GetProperty("body"))}, tool error {toolError}");
}

static string? FindHeaderValue(JsonElement response, string headerName) =>
    response
        .GetProperty("headers")
        .EnumerateArray()
        .Where(header => header.GetProperty("name").GetString() == headerName)
        .Select(header => header.GetProperty("value").GetString())
        .FirstOrDefault();

static async Task<JsonElement> RunCurlAsync(McpClient curl, params string[] curlArguments)
{
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    return ReadJsonAnswer(ran);
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

static string QuoteContent(JsonElement output) => QuoteOnOneLine(output.GetProperty("content").GetString()!);

// Text in quotes, a line end written as \n, so each answer stays on one line.
static string QuoteOnOneLine(string text) => $"\"{text.Replace("\n", "\\n")}\"";
