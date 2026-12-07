// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent snapshots, restores and resets a running surl server's files through surl-mcp, and
// fetches with curl through curl-mcp to see what is served. Run: dotnet run reset.cs -- <case>
//   solution                 snapshot after set-up, change things, restore the snapshot
//   reset-to-start           reset_server after set-up
//   snapshot-outlives-reset  restore the snapshot after a reset
//   exchanges-stay           list_servers after restores, a reset and four requests
//   newest-four              four more snapshots, then restore the first
//   not-on-disk              reset and snapshot a second server, whose files are a folder on disk
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// A plain HTTP server on a free port, holding one file in memory, and a test's set-up: fixture.txt.
StandIn server = await StartStandInAsync(surl, curl);
await surl.CallToolAsync("put_file", new Dictionary<string, object?>
{
    ["server_id"] = server.ServerId,
    ["path"] = "/fixture.txt",
    ["text"] = "set up once\n",
});

string snapshotId = await SnapshotAsync(server);

switch (scenario)
{
    case "solution":
        await RestoreAfterATestAsync(server, snapshotId);
        break;
    case "reset-to-start":
        await ResetToStartAsync(server, snapshotId);
        break;
    case "snapshot-outlives-reset":
        await RestoreAfterAResetAsync(server, snapshotId);
        break;
    case "exchanges-stay":
        await ShowExchangesStayAsync(server, snapshotId);
        break;
    case "newest-four":
        await RestoreAfterFourMoreSnapshotsAsync(server, snapshotId);
        break;
    case "not-on-disk":
        await ResetAndSnapshotADiskServerAsync(server, snapshotId);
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

static async Task<StandIn> StartStandInAsync(McpClient surl, McpClient curl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    JsonElement answer = started.StructuredContent!.Value;
    string serverId = answer.GetProperty("server_id").GetString()!;
    string serverUrl = answer.GetProperty("bound_urls")[0].GetString()!;
    return new StandIn(surl, curl, serverId, serverUrl);
}

// snapshot_server copies the server's stores and answers the snapshot's ID.
static async Task<string> SnapshotAsync(StandIn server)
{
    CallToolResult snapshotted = await server.Surl.CallToolAsync("snapshot_server", new Dictionary<string, object?>
    {
        ["server_id"] = server.ServerId,
    });
    return snapshotted.StructuredContent!.Value.GetProperty("snapshot_id").GetString()!;
}

static async Task RestoreAfterATestAsync(StandIn server, string snapshotId)
{
    await LeaveSomethingBehindAsync(server);
    await RestoreAsync(server, snapshotId);
    await FetchAsync(server, "scratch.txt");
    await FetchAsync(server, "hello.txt");
}

static async Task ResetToStartAsync(StandIn server, string snapshotId)
{
    await ResetAsync(server, snapshotId);
    await FetchAsync(server, "fixture.txt");
    await FetchAsync(server, "hello.txt");
}

static async Task RestoreAfterAResetAsync(StandIn server, string snapshotId)
{
    await ResetAsync(server, snapshotId);
    await RestoreAsync(server, snapshotId);
    CallToolResult read = await server.Surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = server.ServerId,
        ["path"] = "/fixture.txt",
    });
    string fixtureText = read.StructuredContent!.Value.GetProperty("text").GetRawText();
    Console.WriteLine($"read_file /fixture.txt: {fixtureText}");
}

static async Task ShowExchangesStayAsync(StandIn server, string snapshotId)
{
    await RestoreAfterATestAsync(server, snapshotId);
    await ResetToStartAsync(server, snapshotId);
    await RestoreAsync(server, snapshotId);
    JsonElement listed = await WaitForExchangeCountAsync(server, 4);
    Console.WriteLine($"list_servers: exchange_count {listed.GetProperty("exchange_count")}");
}

// The server's count can trail the last transfer by a moment: ask again until it holds all four, for up to 10 s.
static async Task<JsonElement> WaitForExchangeCountAsync(StandIn server, int expectedCount)
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    JsonElement listed = await ListedAsync(server);
    while (listed.GetProperty("exchange_count").GetInt32() < expectedCount && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        listed = await ListedAsync(server);
    }

    return listed;
}

static async Task RestoreAfterFourMoreSnapshotsAsync(StandIn server, string snapshotId)
{
    for (int snapshotNumber = 0; snapshotNumber < 4; snapshotNumber++)
    {
        await server.Surl.CallToolAsync("snapshot_server", new Dictionary<string, object?> { ["server_id"] = server.ServerId });
    }

    await RestoreAsync(server, snapshotId);
}

// A second server: --directory serves the folder site, on disk, instead of files in memory.
static async Task ResetAndSnapshotADiskServerAsync(StandIn server, string snapshotId)
{
    CallToolResult onDisk = await server.Surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = new[] { "--directory", "site" },
    });
    string diskServerId = onDisk.StructuredContent!.Value.GetProperty("server_id").GetString()!;
    var diskServerArguments = new Dictionary<string, object?> { ["server_id"] = diskServerId };
    CallToolResult reset = await server.Surl.CallToolAsync("reset_server", diskServerArguments);
    Report("reset_server", reset, server.ServerId, snapshotId);
    CallToolResult snapshotted = await server.Surl.CallToolAsync("snapshot_server", diskServerArguments);
    Report("snapshot_server", snapshotted, server.ServerId, snapshotId);
}

// list_servers: this server's entry.
static async Task<JsonElement> ListedAsync(StandIn server)
{
    CallToolResult servers = await server.Surl.CallToolAsync("list_servers", new Dictionary<string, object?>());
    return servers.StructuredContent!.Value
        .GetProperty("servers")
        .EnumerateArray()
        .Single(listed => listed.GetProperty("server_id").GetString() == server.ServerId)
        .Clone();
}

// What a test might leave behind: a file added and a file deleted.
static async Task LeaveSomethingBehindAsync(StandIn server)
{
    await server.Surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = server.ServerId,
        ["path"] = "/scratch.txt",
        ["text"] = "left by a test\n",
    });
    await server.Surl.CallToolAsync("delete_file", new Dictionary<string, object?>
    {
        ["server_id"] = server.ServerId,
        ["path"] = "/hello.txt",
    });
}

// restore_server and reset_server answer the IDs they were given, or are a tool error that says why not.
static async Task RestoreAsync(StandIn server, string snapshotId)
{
    CallToolResult restored = await server.Surl.CallToolAsync("restore_server", new Dictionary<string, object?>
    {
        ["server_id"] = server.ServerId,
        ["snapshot_id"] = snapshotId,
    });
    Report("restore_server", restored, server.ServerId, snapshotId);
}

static async Task ResetAsync(StandIn server, string snapshotId)
{
    CallToolResult reset = await server.Surl.CallToolAsync("reset_server", new Dictionary<string, object?> { ["server_id"] = server.ServerId });
    Report("reset_server", reset, server.ServerId, snapshotId);
}

static void Report(string call, CallToolResult result, string serverId, string snapshotId)
{
    if (result.IsError == true)
    {
        string reason = result.Content.OfType<TextContentBlock>().Single().Text;
        Console.WriteLine($"{call}: error: {reason}");
        return;
    }

    JsonElement answer = result.StructuredContent!.Value;
    bool isSameServer = answer.GetProperty("server_id").GetString() == serverId;
    bool hasSnapshotId = answer.TryGetProperty("snapshot_id", out JsonElement answeredSnapshotId);
    bool isSameSnapshot = !hasSnapshotId || answeredSnapshotId.GetString() == snapshotId;
    if (isSameServer && isSameSnapshot)
    {
        Console.WriteLine($"{call}: answered the IDs it was given");
        return;
    }

    Console.WriteLine($"{call}: {answer.GetRawText()}");
}

// transfer is curl-mcp's plain fetch; it answers the status and the body, in text, as JSON.
static async Task FetchAsync(StandIn server, string path)
{
    CallToolResult result = await server.Curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = server.Url + path });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    int status = answer.RootElement.GetProperty("statusCode").GetInt32();
    string body = status == 200 ? " " + BodyText(answer.RootElement) : "";
    Console.WriteLine($"transfer {path}: {status}{body}");
}

static string BodyText(JsonElement answer) => answer.GetProperty("body").GetProperty("content").GetString()!.TrimEnd('\n');

record StandIn(McpClient Surl, McpClient Curl, string ServerId, string Url);
