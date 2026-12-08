// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs a sync job: curl-mcp's curl tool fetches each file from a surl-mcp server only when
// the server's entity tag differs from the one saved beside the local copy, and surl-mcp changes the server between runs.
// Run: dotnet run sync.cs -- <case>
//   changed  run, run again, rewrite a.txt with put_file, run again (the default)
//   deleted  run, delete a.txt with delete_file, run again
//   no-fail  the deleted case, the job's curl lines without -f
//   tags     run once, then compare the server's ETag with the saved tag and show the request
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string caseName = args.Length > 0 ? args[0] : "changed";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: a server holding two files in memory.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["a.txt"] = "alpha\n", ["b.txt"] = "beta\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string localFolder = $"local-{caseName}";
bool shouldFailOnHttpErrors = caseName != "no-fail";

await SyncAsync(1);
if (caseName == "tags")
{
    await ShowTheTagsAsync();
    return 0;
}

await SyncAsync(2);
await ChangeTheServerBetweenRunsAsync();
await SyncAsync(3);
string localText = File.ReadAllText(Path.Combine(workingFolder, localFolder, "a.txt"));
Console.WriteLine($"local a.txt: {localText.TrimEnd()}");
return 0;

async Task ChangeTheServerBetweenRunsAsync()
{
    bool shouldDelete = caseName is "deleted" or "no-fail";
    if (shouldDelete)
    {
        await surl.CallToolAsync("delete_file", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["path"] = "/a.txt",
        });
        Console.WriteLine("a.txt deleted");
        return;
    }

    await surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/a.txt",
        ["text"] = "alpha, revised\n",
    });
    Console.WriteLine("a.txt rewritten");
}

// One run of the job: one curl tool call per file, sending the saved tag and saving the new one.
async Task SyncAsync(int run)
{
    var report = new List<string>();
    foreach (string fileName in new[] { "a.txt", "b.txt" })
    {
        string outcome = await FetchIfChangedAsync(fileName);
        report.Add(outcome);
    }

    Console.WriteLine($"run {run}: {string.Join(", ", report)}");
}

async Task<string> FetchIfChangedAsync(string fileName)
{
    string tagFile = $"{localFolder}/{fileName}.etag";
    string[] commandLine =
    [
        shouldFailOnHttpErrors ? "-f" : "-s",
        "-s",
        "--create-dirs",
        "--etag-compare", tagFile,
        "--etag-save", tagFile,
        "-o", $"{localFolder}/{fileName}",
        "-w", "%{http_code}",
        serverUrl + fileName,
    ];
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    using JsonDocument answer = ReadTextAnswer(ran);
    string statusCode = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
    JsonElement exitCode = answer.RootElement.GetProperty("exitCode");
    return $"{fileName} {statusCode} (exit {exitCode})";
}

async Task ShowTheTagsAsync()
{
    string serverETag = await FetchTheServerETagAsync("a.txt");
    string savedTag = File.ReadAllText(Path.Combine(workingFolder, localFolder, "a.txt.etag")).Trim();
    bool isSavedTagCurrent = savedTag == serverETag;
    Console.WriteLine($"saved tag is the server's ETag: {YesOrNo(isSavedTagCurrent)}");

    // The condition curl sends, and the answer: -v writes both heads to standard error.
    CallToolResult verbose = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-v", "--etag-compare", $"{localFolder}/a.txt.etag", "-o", $"{localFolder}/a.txt", serverUrl + "a.txt" },
    });
    using JsonDocument verboseAnswer = ReadTextAnswer(verbose);
    string heads = verboseAnswer.RootElement.GetProperty("standardError").GetProperty("content").GetString()!;
    bool didSendTheTag = heads.Contains($"> If-None-Match: {serverETag}");
    bool didSurlAnswer304 = heads.Contains("< HTTP/1.1 304 Not Modified");
    Console.WriteLine($"curl sent If-None-Match with that tag: {YesOrNo(didSendTheTag)}");
    Console.WriteLine($"surl answered 304 itself: {YesOrNo(didSurlAnswer304)}");
}

// transfer: a HEAD request, answered as JSON text with the headers as name and value pairs.
async Task<string> FetchTheServerETagAsync(string fileName)
{
    CallToolResult head = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = serverUrl + fileName,
        ["method"] = "HEAD",
    });
    using JsonDocument headAnswer = ReadTextAnswer(head);
    Console.WriteLine($"HEAD {fileName}: {headAnswer.RootElement.GetProperty("statusCode")}");
    JsonElement etagHeader = headAnswer.RootElement
        .GetProperty("headers")
        .EnumerateArray()
        .First(header => header.GetProperty("name").GetString() == "ETag");
    return etagHeader.GetProperty("value").GetString()!;
}

static async Task<McpClient> StartHostAsync(string command, string rootVariable, string rootFolder)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    });
    return await McpClient.CreateAsync(transport);
}

static JsonDocument ReadTextAnswer(CallToolResult result)
{
    string text = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(text);
}

static string YesOrNo(bool answer) => answer ? "yes" : "no";
