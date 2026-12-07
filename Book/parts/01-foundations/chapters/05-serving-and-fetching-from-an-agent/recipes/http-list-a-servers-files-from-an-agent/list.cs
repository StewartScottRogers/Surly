// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent lists what a running surl-mcp server holds with list_files, then fetches the files it found.
// Run: dotnet run list.cs -- <case>
//   list         list / and fetch each file in it (the default)
//   folder       list /docs
//   page         list / two entries at a time
//   missing      list a folder that is not there
//   not-rooted   list a path without its leading /
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "list";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement server = await StartFileServerAsync(surl);
string serverId = server.GetProperty("server_id").GetString()!;
string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;

CallToolResult lastResult = scenario switch
{
    "page" => await ListPageByPageAsync(surl, serverId),
    "missing" => await ListExpectingRefusalAsync(surl, serverId, "/nope"),
    "not-rooted" => await ListExpectingRefusalAsync(surl, serverId, "docs"),
    "folder" => await ListFolderAsync(surl, serverId, "/docs"),
    _ => await ListRootAndFetchTextFilesAsync(surl, curl, serverId, serverUrl),
};

bool wasToolError = lastResult.IsError == true;
Console.WriteLine($"tool error: {(wasToolError ? "yes" : "no")}");
return wasToolError ? 1 : 0;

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

// surl-mcp: a server holding a few files, one of them binary, one a dot file, two in folders.
static async Task<JsonElement> StartFileServerAsync(McpClient surl)
{
    var textFilesByPath = new Dictionary<string, string>
    {
        ["hello.txt"] = "hello from surl\n",
        ["notes.txt"] = "two\nlines\n",
        [".env"] = "SECRET=1\n",
        ["docs/guide.md"] = "# Guide\n",
        ["docs/archive/old.md"] = "# Old\n",
    };
    var binaryFilesByPath = new Dictionary<string, string> { ["logo.png"] = "iVBORw0KGgo=" };
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = textFilesByPath,
        ["files_base64"] = binaryFilesByPath,
    });
    return started.StructuredContent!.Value;
}

static async Task<CallToolResult> ListFilesAsync(McpClient surl, string serverId, string folderPath)
{
    var listRequest = new Dictionary<string, object?> { ["server_id"] = serverId, ["path"] = folderPath };
    return await surl.CallToolAsync("list_files", listRequest);
}

// Two at a time: after_name is the last name seen, has_more says whether to ask again.
static async Task<CallToolResult> ListPageByPageAsync(McpClient surl, string serverId)
{
    string? afterName = null;
    while (true)
    {
        var pageRequest = new Dictionary<string, object?> { ["server_id"] = serverId, ["path"] = "/", ["limit"] = 2 };
        if (afterName is not null)
        {
            pageRequest["after_name"] = afterName;
        }

        CallToolResult result = await surl.CallToolAsync("list_files", pageRequest);
        JsonElement listing = result.StructuredContent!.Value;
        afterName = PrintEntries(listing).LastOrDefault();

        JsonElement hasMore = listing.GetProperty("has_more");
        Console.WriteLine($"has_more: {hasMore.GetRawText()}");
        bool isLastPage = !hasMore.GetBoolean() || afterName is null;
        if (isLastPage)
        {
            return result;
        }
    }
}

static async Task<CallToolResult> ListExpectingRefusalAsync(McpClient surl, string serverId, string folderPath)
{
    CallToolResult result = await ListFilesAsync(surl, serverId, folderPath);
    Console.WriteLine(result.Content.OfType<TextContentBlock>().Single().Text);
    return result;
}

static async Task<CallToolResult> ListFolderAsync(McpClient surl, string serverId, string folderPath)
{
    CallToolResult result = await ListFilesAsync(surl, serverId, folderPath);
    PrintEntries(result.StructuredContent!.Value);
    return result;
}

static async Task<CallToolResult> ListRootAndFetchTextFilesAsync(McpClient surl, McpClient curl, string serverId, string serverUrl)
{
    CallToolResult result = await ListFilesAsync(surl, serverId, "/");
    JsonElement listing = result.StructuredContent!.Value;
    PrintEntries(listing);

    // Decide from the listing: fetch each text file, skip folders and anything else.
    foreach (JsonElement entry in listing.GetProperty("entries").EnumerateArray())
    {
        string name = entry.GetProperty("name").GetString()!;
        bool isTextFile = entry.GetProperty("kind").GetString() == "file" && name.EndsWith(".txt");
        if (!isTextFile)
        {
            continue;
        }

        await FetchAndReportAsync(curl, serverUrl, name);
    }

    return result;
}

// curl-mcp: transfer answers in text, as JSON.
static async Task FetchAndReportAsync(McpClient curl, string serverUrl, string fileName)
{
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = serverUrl + fileName });
    JsonElement answer = ReadJsonAnswer(fetched);
    JsonElement statusCode = answer.GetProperty("statusCode");
    JsonElement totalBytes = answer.GetProperty("body").GetProperty("totalBytes");
    Console.WriteLine($"fetched {fileName}: {statusCode}, {totalBytes} bytes");
}

// One line per entry: its name, its kind, and a file's size. Returns the names.
static List<string> PrintEntries(JsonElement listing)
{
    var names = new List<string>();
    foreach (JsonElement entry in listing.GetProperty("entries").EnumerateArray())
    {
        string name = entry.GetProperty("name").GetString()!;
        bool hasByteCount = entry.TryGetProperty("byte_count", out JsonElement byteCount);
        string sizeText = hasByteCount ? $" {byteCount} bytes" : "";
        Console.WriteLine($"{name} {entry.GetProperty("kind")}{sizeText}");
        names.Add(name);
    }

    return names;
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
