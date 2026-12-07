// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches a file with curl-mcp's transfer, reads the same file from surl-mcp's store with
// read_file, and compares the bytes and the content type.
// Run: dotnet run read-back.cs [-- path]   (default /hello.txt; try /logo.png, /docs, /.env or /nope.txt)
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string requestPath = args.Length > 0 ? args[0] : "/hello.txt";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement server = await StartFileServerAsync(surl);
string serverId = server.GetProperty("server_id").GetString()!;
string serverUrl = server.GetProperty("bound_urls")[0].GetString()!.TrimEnd('/');

// What a client gets: curl-mcp's transfer, answered in text, as JSON.
CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = serverUrl + requestPath });
JsonElement transferAnswer = ReadJsonAnswer(fetched);
Console.WriteLine($"transfer: {transferAnswer.GetProperty("statusCode")}");

// What the server holds: surl-mcp's read_file, answered in structured content.
var readRequest = new Dictionary<string, object?> { ["server_id"] = serverId, ["path"] = requestPath };
CallToolResult readResult = await surl.CallToolAsync("read_file", readRequest);
if (readResult.IsError == true)
{
    Console.WriteLine($"read_file: {ReadText(readResult)}");
    Console.WriteLine("tool error: yes");
    return 1;
}

JsonElement heldFile = readResult.StructuredContent!.Value;
bool isHeldAsText = heldFile.TryGetProperty("text", out _);
byte[] heldBytes = DecodeHeldFile(heldFile);
string heldEncoding = isHeldAsText ? "text" : "base64";
Console.WriteLine($"read_file: {heldFile.GetProperty("byte_count")} bytes as {heldEncoding}, content_type {heldFile.GetProperty("content_type")}");

// Compare: the body's bytes, and the Content-Type header, with what read_file answered.
byte[] fetchedBytes = DecodeBody(transferAnswer.GetProperty("body"));
string fetchedContentType = FindHeaderValue(transferAnswer, "Content-Type");
bool isSameBytes = fetchedBytes.AsSpan().SequenceEqual(heldBytes);
Console.WriteLine($"same bytes: {YesOrNo(isSameBytes)}");
bool isSameType = fetchedContentType == heldFile.GetProperty("content_type").GetString();
Console.WriteLine($"same type: {YesOrNo(isSameType)} ({fetchedContentType})");
Console.WriteLine("tool error: no");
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

// surl-mcp: a text file, a binary file given as base64, a dot file and a file in a folder.
static async Task<JsonElement> StartFileServerAsync(McpClient surl)
{
    var textFilesByPath = new Dictionary<string, string>
    {
        ["hello.txt"] = "hello from surl\n",
        [".env"] = "SECRET=1\n",
        ["docs/guide.md"] = "# Guide\n",
    };
    var binaryFilesByPath = new Dictionary<string, string> { ["logo.png"] = "iVBORw0KGgoAAP8A/w==" };
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = textFilesByPath,
        ["files_base64"] = binaryFilesByPath,
    });
    return started.StructuredContent!.Value;
}

// read_file answers text when the bytes are valid UTF-8 and base64 when they are not.
static byte[] DecodeHeldFile(JsonElement heldFile)
{
    if (heldFile.TryGetProperty("text", out JsonElement text))
    {
        return Encoding.UTF8.GetBytes(text.GetString()!);
    }

    return Convert.FromBase64String(heldFile.GetProperty("base64").GetString()!);
}

static byte[] DecodeBody(JsonElement body)
{
    bool isBase64 = body.GetProperty("isBase64").GetBoolean();
    string content = body.GetProperty("content").GetString()!;
    return isBase64 ? Convert.FromBase64String(content) : Encoding.UTF8.GetBytes(content);
}

static string FindHeaderValue(JsonElement transferAnswer, string headerName)
{
    JsonElement header = transferAnswer.GetProperty("headers")
        .EnumerateArray()
        .First(candidate => candidate.GetProperty("name").GetString()!.Equals(headerName, StringComparison.OrdinalIgnoreCase));
    return header.GetProperty("value").GetString()!;
}

static string YesOrNo(bool answer) => answer ? "yes" : "no";

static string ReadText(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = ReadText(result);
    return JsonDocument.Parse(answerText).RootElement;
}
