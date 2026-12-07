// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent stands up a small site with surl-mcp's start_server and checks each file's
// Content-Type with curl-mcp's transfer, over the official MCP SDK.
// Run: dotnet run serve-site.cs [-- path ...]   (default: every file of the site)
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The site: text files in files, the image's bytes in files_base64 (a PNG signature).
var textFiles = new Dictionary<string, string>
{
    ["index.html"] = "<!doctype html><link rel=stylesheet href=css/site.css><img src=img/logo.png>\n",
    ["css/site.css"] = "body { margin: 0; }\n",
    ["js/app.js"] = "console.log('loaded');\n",
    ["img/icon.svg"] = "<svg xmlns='http://www.w3.org/2000/svg'/>\n",
    ["data/menu.json"] = "{\"items\": []}\n",
    ["downloads/notes.xyz"] = "an extension surl does not know\n",
};
byte[] pngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
var binaryFilesAsBase64 = new Dictionary<string, string>
{
    ["img/logo.png"] = Convert.ToBase64String(pngSignature),
};
string serverUrl = await StartSiteAsync(surl, textFiles, binaryFilesAsBase64);

// One transfer per path; curl-mcp answers in text, as JSON, with the headers as name and value pairs.
string[] paths = args.Length > 0
    ? args
    : ["index.html", "css/site.css", "js/app.js", "img/logo.png", "img/icon.svg", "data/menu.json", "downloads/notes.xyz"];
bool wasAnyToolError = false;
foreach (string path in paths)
{
    bool wasToolError = await FetchAndReportAsync(curl, serverUrl, path, binaryFilesAsBase64);
    if (wasToolError)
    {
        wasAnyToolError = true;
    }
}

string toolErrorAnswer = wasAnyToolError ? "yes" : "no";
Console.WriteLine($"tool error: {toolErrorAnswer}");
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

static async Task<string> StartSiteAsync(
    McpClient surl, Dictionary<string, string> textFiles, Dictionary<string, string> binaryFilesAsBase64)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = textFiles,
        ["files_base64"] = binaryFilesAsBase64,
    });
    return started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
}

static async Task<bool> FetchAndReportAsync(
    McpClient curl, string serverUrl, string path, Dictionary<string, string> binaryFilesAsBase64)
{
    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = serverUrl + path });
    JsonElement answer = ReadJsonAnswer(result);
    string contentType = FindContentType(answer);
    JsonElement body = answer.GetProperty("body");
    JsonElement statusCode = answer.GetProperty("statusCode");
    string isBase64 = body.GetProperty("isBase64").GetRawText();
    Console.WriteLine($"/{path} {statusCode} {contentType} isBase64: {isBase64}");

    if (path == "img/logo.png")
    {
        bool hasSameBytes = body.GetProperty("content").GetString() == binaryFilesAsBase64[path];
        Console.WriteLine($"  same bytes: {hasSameBytes}");
    }

    return result.IsError is true;
}

// Header names are case-insensitive, so the program compares them that way.
static string FindContentType(JsonElement answer)
{
    string? contentType = answer.GetProperty("headers")
        .EnumerateArray()
        .Where(header => header.GetProperty("name").GetString()!.Equals("Content-Type", StringComparison.OrdinalIgnoreCase))
        .Select(header => header.GetProperty("value").GetString())
        .FirstOrDefault();
    return contentType ?? "(none)";
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
