// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent waits on a running surl server's events through surl-mcp while curl, through
// curl-mcp, uploads a report to it. Run: dotnet run wait.cs -- <case>
//   solution              upload, then wait for the change under /uploads
//   wait-first            wait for the change under /uploads, and upload while it waits
//   nothing-yet           wait for a change under /reports, which nothing makes
//   whole-segments        upload, then wait for a change under /upload
//   by-kind               upload, then wait for the login_judged event
//   the-whole-story       upload, then get_events
//   a-page-at-a-time      upload, then get_events with max_events 1
//   timeout-bounds        wait_for_event with timeout_ms 70000
//   no-password-in-clear  the upload with Basic authentication instead of Digest
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

(string serverId, string serverUrl) = await StartUploadServerAsync(surl);

switch (scenario)
{
    case "solution":
        await UploadThenWaitForChangeAsync(surl, curl, serverId, serverUrl, "/uploads", 5000);
        break;
    case "wait-first":
        await WaitWhileUploadingAsync(surl, curl, serverId, serverUrl);
        break;
    case "nothing-yet":
        await WaitForChangeAsync(surl, serverId, serverUrl, "/reports", 200);
        break;
    case "whole-segments":
        await UploadThenWaitForChangeAsync(surl, curl, serverId, serverUrl, "/upload", 200);
        break;
    case "by-kind":
        await UploadThenWaitForLoginAsync(surl, curl, serverId, serverUrl);
        break;
    case "the-whole-story":
        await UploadThenGetAllEventsAsync(surl, curl, serverId, serverUrl);
        break;
    case "a-page-at-a-time":
        await UploadThenGetOneEventAsync(surl, curl, serverId, serverUrl);
        break;
    case "timeout-bounds":
        await WaitBeyondTheBoundAsync(surl, serverId, serverUrl);
        break;
    case "no-password-in-clear":
        await UploadAsync(curl, serverUrl);
        break;
    default:
        Console.Error.WriteLine($"unknown case {scenario}");
        return 2;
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

// An HTTP server that takes uploads from alice, with an uploads folder to write into.
static async Task<(string ServerId, string ServerUrl)> StartUploadServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = new[] { "--allow-uploads", "--user", "alice:secret" },
        ["files"] = new Dictionary<string, string> { ["uploads/README.txt"] = "Reports go here.\n" },
    });
    JsonElement answer = started.StructuredContent!.Value;
    string serverId = answer.GetProperty("server_id").GetString()!;
    string serverUrl = answer.GetProperty("bound_urls")[0].GetString()!;
    return (serverId, serverUrl);
}

static async Task UploadThenWaitForChangeAsync(McpClient surl, McpClient curl, string serverId, string serverUrl, string path, int timeoutMs)
{
    await UploadAsync(curl, serverUrl, "--digest");
    await WaitForChangeAsync(surl, serverId, serverUrl, path, timeoutMs);
}

static async Task WaitForChangeAsync(McpClient surl, string serverId, string serverUrl, string path, int timeoutMs)
{
    var filters = new Dictionary<string, object?> { ["store"] = "content", ["name"] = path, ["timeout_ms"] = timeoutMs };
    Console.WriteLine(await WaitForEventAsync(surl, serverId, serverUrl, filters));
}

// The wait is sent first and answers when the upload's write happens.
static async Task WaitWhileUploadingAsync(McpClient surl, McpClient curl, string serverId, string serverUrl)
{
    var filters = new Dictionary<string, object?> { ["store"] = "content", ["name"] = "/uploads", ["timeout_ms"] = 5000 };
    Task<string> waiting = WaitForEventAsync(surl, serverId, serverUrl, filters);
    await UploadAsync(curl, serverUrl, "--digest");
    Console.WriteLine(await waiting);
}

static async Task UploadThenWaitForLoginAsync(McpClient surl, McpClient curl, string serverId, string serverUrl)
{
    await UploadAsync(curl, serverUrl, "--digest");
    var filters = new Dictionary<string, object?> { ["kinds"] = new[] { "login_judged" }, ["timeout_ms"] = 5000 };
    Console.WriteLine(await WaitForEventAsync(surl, serverId, serverUrl, filters));
}

static async Task UploadThenGetAllEventsAsync(McpClient surl, McpClient curl, string serverId, string serverUrl)
{
    await UploadAsync(curl, serverUrl, "--digest");
    // The server records the exchange's end a moment after curl has its answer: wait for it, with a bound.
    var endFilters = new Dictionary<string, object?> { ["kinds"] = new[] { "exchange_ended" }, ["timeout_ms"] = 10000 };
    await WaitForEventAsync(surl, serverId, serverUrl, endFilters);
    await GetEventsAsync(surl, serverId, serverUrl, new Dictionary<string, object?>());
}

static async Task UploadThenGetOneEventAsync(McpClient surl, McpClient curl, string serverId, string serverUrl)
{
    await UploadAsync(curl, serverUrl, "--digest");
    await GetEventsAsync(surl, serverId, serverUrl, new Dictionary<string, object?> { ["max_events"] = 1 });
}

static async Task WaitBeyondTheBoundAsync(McpClient surl, string serverId, string serverUrl)
{
    var filters = new Dictionary<string, object?> { ["timeout_ms"] = 70000 };
    Console.WriteLine(await WaitForEventAsync(surl, serverId, serverUrl, filters));
}

// The curl tool runs curl's own arguments: -T uploads report.txt, a file in this folder, with a PUT.
// -o writes the reply's body to reply.txt, so standard output holds only the -w status.
static async Task UploadAsync(McpClient curl, string serverUrl, params string[] authenticationOptions)
{
    string[] curlArguments =
    [
        "-s",
        .. authenticationOptions,
        "-u", "alice:secret",
        "-T", "report.txt",
        "-o", "reply.txt",
        "-w", "%{http_code}",
        serverUrl + "uploads/report.txt",
    ];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement exitCode = answer.RootElement.GetProperty("exitCode");
    string? status = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString();
    Console.WriteLine($"curl exit {exitCode}, status {status}");
}

// wait_for_event answers the first event that matches, or timed_out true when none comes in time.
static async Task<string> WaitForEventAsync(McpClient surl, string serverId, string serverUrl, Dictionary<string, object?> filters)
{
    filters["server_id"] = serverId;
    CallToolResult result = await surl.CallToolAsync("wait_for_event", filters);
    if (result.IsError == true)
    {
        return $"wait_for_event: error: {result.Content.OfType<TextContentBlock>().Single().Text}";
    }

    JsonElement answer = result.StructuredContent!.Value;
    if (answer.TryGetProperty("event", out JsonElement serverEvent))
    {
        return "wait_for_event: " + DescribeEvent(serverEvent, serverUrl);
    }

    return $"wait_for_event: {answer.GetRawText()}";
}

// get_events answers the events kept, oldest first, a page at a time.
static async Task GetEventsAsync(McpClient surl, string serverId, string serverUrl, Dictionary<string, object?> filters)
{
    filters["server_id"] = serverId;
    CallToolResult result = await surl.CallToolAsync("get_events", filters);
    JsonElement answer = result.StructuredContent!.Value;
    foreach (JsonElement serverEvent in answer.GetProperty("events").EnumerateArray())
    {
        Console.WriteLine("get_events: " + DescribeEvent(serverEvent, serverUrl));
    }

    Console.WriteLine($"get_events: has_more {answer.GetProperty("has_more").GetRawText()}");
}

// An event's fields, leaving out those that differ from run to run: its sequence number, its time,
// the client's port and the byte counts. listen_url is shown as "url" when it is the server's own.
static string DescribeEvent(JsonElement serverEvent, string serverUrl)
{
    IEnumerable<string> fields = serverEvent.EnumerateObject()
        .Where(field => !DiffersFromRunToRun(field.Name))
        .Select(field => DescribeField(field, serverUrl));
    return string.Join(" ", fields);
}

static bool DiffersFromRunToRun(string fieldName)
{
    return fieldName is "sequence" or "at" or "client" or "received_byte_count" or "sent_byte_count";
}

static string DescribeField(JsonProperty field, string serverUrl)
{
    bool isServersOwnUrl = field.Name == "listen_url" && field.Value.GetString() == serverUrl;
    if (isServersOwnUrl)
    {
        return "listen_url=url";
    }

    return $"{field.Name}={FormatValue(field.Value)}";
}

static string FormatValue(JsonElement value)
{
    return value.ValueKind == JsonValueKind.String ? value.GetString()! : value.GetRawText();
}
