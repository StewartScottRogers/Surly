// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches files with awkward names: surl-mcp serves them, curl-mcp builds each URL and fetches it.
// Run: dotnet run fetch-named.cs -- <how> [name]
//   how    build (the default): build_url with the UrlEncode flag; plain: build_url without it;
//          raw: the name appended to the server's URL as given
//   name   one file name to ask for; with none, all three awkward names
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string howToBuildUrl = args.Length > 0 ? args[0] : "build";
string[] fileNames = args.Length > 1 ? [args[1]] : ["my file.txt", "café.txt", "a#b.txt"];

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

string serverUrl = await StartServerWithAwkwardNamesAsync(surl);

int unservedFileCount = 0;
foreach (string fileName in fileNames)
{
    bool shouldAppendRawName = howToBuildUrl == "raw";
    string url = shouldAppendRawName
        ? serverUrl + fileName
        : await BuildUrlAsync(curl, serverUrl, fileName, shouldEncodePath: howToBuildUrl == "build");

    bool wasServed = await FetchAndReportAsync(curl, url, serverUrl);
    if (!wasServed)
    {
        unservedFileCount++;
    }
}

return unservedFileCount == 0 ? 0 : 1;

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

// surl-mcp: the real names, and a file called a, to see where a raw # leads.
static async Task<string> StartServerWithAwkwardNamesAsync(McpClient surl)
{
    var filesByName = new Dictionary<string, string>
    {
        ["my file.txt"] = "spaced\n",
        ["café.txt"] = "accented\n",
        ["a#b.txt"] = "hashed\n",
        ["a"] = "just a\n",
    };
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = filesByName,
    });
    return started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
}

// curl-mcp's build_url sets URL parts; UrlEncode (libcurl's CURLU_URLENCODE) encodes the path.
static async Task<string> BuildUrlAsync(McpClient curl, string serverUrl, string fileName, bool shouldEncodePath)
{
    var urlParts = new Dictionary<string, object?>
    {
        ["scheme"] = "http",
        ["host"] = "127.0.0.1",
        ["port"] = new Uri(serverUrl).Port.ToString(),
        ["path"] = "/" + fileName,
    };
    if (shouldEncodePath)
    {
        urlParts["flags"] = new[] { "UrlEncode" };
    }

    CallToolResult built = await curl.CallToolAsync("build_url", urlParts);
    JsonElement builtUrl = ReadJsonAnswer(built);
    return builtUrl.GetProperty("url").GetString()!;
}

// curl-mcp's transfer: one request, answered in text, as JSON.
static async Task<bool> FetchAndReportAsync(McpClient curl, string url, string serverUrl)
{
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = url });
    JsonElement answer = ReadJsonAnswer(fetched);
    string requestedPath = url[serverUrl.Length..];
    bool wasServed = ReportAnswer(requestedPath, answer);

    if (fetched.IsError is true)
    {
        Console.WriteLine("tool error: yes");
    }

    return wasServed;
}

static bool ReportAnswer(string requestedPath, JsonElement answer)
{
    JsonElement failure = answer.GetProperty("failure");
    bool didTransferFail = failure.ValueKind is not JsonValueKind.Null;
    if (didTransferFail)
    {
        string? failureKind = failure.GetProperty("kind").GetString();
        string exitCode = failure.GetProperty("exitCode").GetRawText();
        Console.WriteLine($"{requestedPath} -> failure {failureKind} {exitCode}");
        return false;
    }

    int statusCode = answer.GetProperty("statusCode").GetInt32();
    string? bodyText = answer.GetProperty("body").GetProperty("content").GetString();
    Console.WriteLine($"{requestedPath} -> {statusCode} {bodyText}".TrimEnd());
    return statusCode == 200;
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
