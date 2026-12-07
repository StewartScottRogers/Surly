// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent shares one folder read-only and one writable through surl-mcp, then tries an upload
// into each with curl-mcp. Run: dotnet run program.cs -- <case>
//   solution       read from the read-only share, upload into it (refused), look at the folder
//   writable       the same upload into the writable share, and the event that records it
//   uploads-off    the server started without --allow-uploads
//   no-login       the server started without --allow-anonymous
//   overwrite      an upload over the read-only share's own file
//   second-server  a second server over the same two folders
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The cases share one folder: clear what an earlier one uploaded.
File.Delete(Path.Combine(workingFolder, "data", "up.txt"));

List<string> surlOptions = ChooseSurlOptions(scenario);
(string serverId, string serverUrl) = await StartSharingServerAsync(surl, surlOptions);

if (scenario == "overwrite")
{
    await TryOverwriteAsync(curl, serverUrl);
    return 0;
}

if (scenario == "second-server")
{
    await StartSecondServersAsync(surl, curl);
    return 0;
}

await ShowRequestAsync(curl, serverUrl, "GET docs/readme.txt", "GET", "docs/readme.txt");
await ShowRequestAsync(curl, serverUrl, "PUT docs/up.txt", "PUT", "docs/up.txt", "from the agent\n");
await ShowRequestAsync(curl, serverUrl, "PUT data/up.txt", "PUT", "data/up.txt", "from the agent\n");
if (scenario == "no-login")
{
    return 0;
}

bool isUploadInDocs = File.Exists(Path.Combine(workingFolder, "docs", "up.txt"));
Console.WriteLine($"docs/up.txt on disk: {isUploadInDocs}");
bool isUploadInData = File.Exists(Path.Combine(workingFolder, "data", "up.txt"));
Console.WriteLine($"data/up.txt on disk: {isUploadInData}");
switch (scenario)
{
    case "solution":
        await ListDocsAsync(surl, serverId);
        break;
    case "writable":
        await WaitForWriteAsync(surl, serverId);
        break;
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

// Two folders of this folder, docs and data, served as shares; docs is read-only.
static List<string> ChooseSurlOptions(string scenario)
{
    var surlOptions = new List<string> { "--share", "docs=docs;readonly", "--share", "data=data" };
    bool shouldAllowAnonymous = scenario != "no-login";
    if (shouldAllowAnonymous)
    {
        surlOptions.Add("--allow-anonymous");
    }

    bool shouldAllowUploads = scenario != "uploads-off";
    if (shouldAllowUploads)
    {
        surlOptions.Add("--allow-uploads");
    }

    return surlOptions;
}

static async Task<(string ServerId, string ServerUrl)> StartSharingServerAsync(McpClient surl, List<string> surlOptions)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = surlOptions.ToArray(),
    });
    JsonElement answer = started.StructuredContent!.Value;
    string serverId = answer.GetProperty("server_id").GetString()!;
    string serverUrl = answer.GetProperty("bound_urls")[0].GetString()!;
    return (serverId, serverUrl);
}

// The share's own file is not writable either: the upload is refused and the file reads as before.
static async Task TryOverwriteAsync(McpClient curl, string serverUrl)
{
    await ShowRequestAsync(curl, serverUrl, "PUT docs/readme.txt", "PUT", "docs/readme.txt", "changed\n");
    await ShowRequestAsync(curl, serverUrl, "GET docs/readme.txt", "GET", "docs/readme.txt");
}

// A second server over the same folders: the read-only share takes no lock, the writable one does.
static async Task StartSecondServersAsync(McpClient surl, McpClient curl)
{
    foreach (string share in new[] { "docs=docs;readonly", "data=data" })
    {
        CallToolResult second = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
        {
            ["listen_urls"] = new[] { "http://127.0.0.1:0" },
            ["arguments"] = new[] { "--share", share },
        });
        string shareName = share.Split('=')[0];
        if (second.IsError == true)
        {
            string surlMessage = second.StructuredContent!.Value.GetProperty("lines")[0].GetString()!;
            Console.WriteLine($"second server, {shareName}: tool error, {surlMessage}");
            continue;
        }

        string secondServerUrl = second.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
        CallToolResult read = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = secondServerUrl + "docs/readme.txt" });
        int statusCode = ReadJsonAnswer(read).GetProperty("statusCode").GetInt32();
        Console.WriteLine($"second server, {shareName}: started, GET docs/readme.txt {statusCode}");
    }
}

static async Task ListDocsAsync(McpClient surl, string serverId)
{
    CallToolResult listed = await surl.CallToolAsync("list_files", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/docs",
    });
    IEnumerable<string?> entryNames = listed.StructuredContent!.Value
        .GetProperty("entries")
        .EnumerateArray()
        .Select(entry => entry.GetProperty("name").GetString());
    Console.WriteLine("list_files /docs: " + string.Join(", ", entryNames));
}

static async Task WaitForWriteAsync(McpClient surl, string serverId)
{
    // wait_for_event answers a change kept before the call, and waits at most 5 s for one that is not.
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["timeout_ms"] = 5000,
    });
    JsonElement storeEvent = waited.StructuredContent!.Value.GetProperty("event");
    string change = storeEvent.GetProperty("change").GetString()!;
    string name = storeEvent.GetProperty("name").GetString()!;
    Console.WriteLine($"wait_for_event: {change} {name}");
}

// One request through transfer; the status is what the agent reads, and a refusal is an answer, not a failure.
static async Task ShowRequestAsync(McpClient curl, string serverUrl, string label, string method, string path, string? body = null)
{
    var request = new Dictionary<string, object?> { ["url"] = serverUrl + path, ["method"] = method };
    if (body is not null)
    {
        request["body"] = new Dictionary<string, object?> { ["content"] = body, ["isBase64"] = false };
    }

    CallToolResult result = await curl.CallToolAsync("transfer", request);
    JsonElement answer = ReadJsonAnswer(result);
    int statusCode = answer.GetProperty("statusCode").GetInt32();
    string bodyText = statusCode == 200 ? ", " + answer.GetProperty("body").GetProperty("content").GetString()!.TrimEnd() : "";
    bool isToolError = result.IsError == true;
    Console.WriteLine($"{label}: {statusCode}{bodyText}, tool error: {YesOrNo(isToolError)}");
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

static string YesOrNo(bool isTrue) => isTrue ? "yes" : "no";
