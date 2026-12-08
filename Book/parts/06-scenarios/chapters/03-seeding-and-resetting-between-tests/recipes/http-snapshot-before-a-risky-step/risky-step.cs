// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent snapshots a surl-mcp server before a step that may wreck its files, runs the step
// through curl-mcp, and restores the snapshot when the step fails.
// Run: dotnet run risky-step.cs [-- fails|five-snapshots|other-server|on-disk]
//   fails           snapshot, a step that half-succeeds then fails, restore (the default)
//   five-snapshots  take five snapshots, then restore the first
//   other-server    restore the snapshot into a second server
//   on-disk         snapshot a server whose files are on disk
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fails";
bool isServingFilesOnDisk = scenario == "on-disk";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The test data: two files in memory, served over HTTP and FTP, open to anonymous uploads;
// on-disk serves the folder data/ instead.
string[] serverArguments = isServingFilesOnDisk
    ? ["--directory", "data", "--allow-anonymous", "--allow-uploads"]
    : ["--allow-anonymous", "--allow-uploads"];
var startRequest = new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0", "ftp://127.0.0.1:0" },
    ["arguments"] = serverArguments,
};
if (!isServingFilesOnDisk)
{
    startRequest["files"] = new Dictionary<string, string>
    {
        ["users.json"] = "[{\"name\":\"alice\"}]\n",
        ["orders/1.json"] = "{\"id\":1}\n",
    };
}

CallToolResult started = await surl.CallToolAsync("start_server", startRequest);
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string httpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string ftpUrl = startedServer.GetProperty("bound_urls")[1].GetString()!;

// Before the risky step: a snapshot.
CallToolResult snapshot = await TakeSnapshotAsync();
if (snapshot.IsError == true)
{
    Console.WriteLine($"snapshot_server refused: {Text(snapshot)}");
    return 1;
}

string snapshotId = snapshot.StructuredContent!.Value.GetProperty("snapshot_id").GetString()!;
Console.WriteLine($"snapshot: {snapshotId}");

switch (scenario)
{
    case "five-snapshots":
        return await TakeFourMoreAndRestoreTheFirstAsync();
    case "other-server":
        return await RestoreIntoAnotherServerAsync();
}

// The risky step: overwrite users.json, then archive it into a folder that is not there.
int overwriteExitCode = await CurlAsync("-s", "-T", "broken.json", ftpUrl + "users.json");
int archiveExitCode = await CurlAsync("-s", "-T", "broken.json", ftpUrl + "archive/users.json");
Console.WriteLine($"step: overwrite users.json, curl exit {overwriteExitCode}; archive it, curl exit {archiveExitCode}");
Console.WriteLine($"after the step: users.json is {await GetAsync("users.json")}");

// The step failed, so put the data back as it was before it.
bool didTheStepFail = archiveExitCode != 0;
if (didTheStepFail)
{
    int restoreExitCode = await RestoreAsync(serverId, snapshotId);
    if (restoreExitCode != 0)
    {
        return restoreExitCode;
    }
}

Console.WriteLine($"after the restore: users.json is {await GetAsync("users.json")}");
await ReportRecordedChangesAsync();
return 0;

async Task<CallToolResult> TakeSnapshotAsync()
{
    return await surl.CallToolAsync("snapshot_server", new Dictionary<string, object?> { ["server_id"] = serverId });
}

async Task<int> TakeFourMoreAndRestoreTheFirstAsync()
{
    for (int extraSnapshots = 0; extraSnapshots < 4; extraSnapshots++)
    {
        await TakeSnapshotAsync();
    }

    return await RestoreAsync(serverId, snapshotId);
}

async Task<int> RestoreIntoAnotherServerAsync()
{
    CallToolResult otherStarted = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    });
    string otherServerId = otherStarted.StructuredContent!.Value.GetProperty("server_id").GetString()!;
    return await RestoreAsync(otherServerId, snapshotId);
}

// What the server recorded: each change to the content store, in order.
async Task ReportRecordedChangesAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "content",
    });
    foreach (JsonElement storeEvent in events.StructuredContent!.Value.GetProperty("events").EnumerateArray())
    {
        Console.WriteLine($"recorded: {storeEvent.GetProperty("change")} {storeEvent.GetProperty("name")}");
    }
}

// restore_server: puts the snapshot back, or says why it cannot.
async Task<int> RestoreAsync(string targetServerId, string snapshotToRestore)
{
    CallToolResult result = await surl.CallToolAsync("restore_server", new Dictionary<string, object?>
    {
        ["server_id"] = targetServerId,
        ["snapshot_id"] = snapshotToRestore,
    });
    if (result.IsError == true)
    {
        Console.WriteLine($"restore_server refused: {Text(result)}");
        return 1;
    }

    Console.WriteLine($"restored: {snapshotToRestore}");
    return 0;
}

// curl-mcp's curl tool: curl's exit code.
async Task<int> CurlAsync(params string[] arguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = arguments });
    using JsonDocument answer = JsonDocument.Parse(Text(result));
    return answer.RootElement.GetProperty("exitCode").GetInt32();
}

// curl-mcp's transfer: one GET over HTTP, the body as text.
async Task<string> GetAsync(string path)
{
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = httpUrl + path });
    using JsonDocument answer = JsonDocument.Parse(Text(fetched));
    return answer.RootElement.GetProperty("body").GetProperty("content").GetString()!.TrimEnd();
}

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}

static string Text(CallToolResult result)
{
    return result.Content.OfType<TextContentBlock>().Single().Text;
}
