// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent puts the message bus back between tests: surl-mcp runs an MQTT broker and an AMQP server on
// one bus, seeds a retained message and two queued jobs, snapshots that once, lets a test change it
// with curl-mcp's curl tool, and restores the snapshot before the next test.
// Run: dotnet run restore-bus.cs -- <case>
//   restore   a test, then restore_server (the default)
//   dirty     a test and no restore: what the next test would find
//   twice     a test, a restore, a second test, the same restore again
//   reset     a test, then reset_server in place of the restore
//   unknown   restore_server with a snapshot never taken
//   dropped   four more snapshots, then restore_server with the first
//   locked    the same server without --allow-anonymous: the test's first publish
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "restore";
bool shouldAllowAnonymous = scenario != "locked";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// MQTT and AMQP on one bus: the queue jobs, and every message under devices/ kept.
var serverArguments = new List<string> { "--queue", "jobs", "--topic", "devices/#;retain" };
if (shouldAllowAnonymous)
{
    serverArguments.Add("--allow-anonymous");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "mqtt://127.0.0.1:0", "amqp://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string mqttBaseUrl = boundUrls[0].GetString()!;
string amqpBaseUrl = boundUrls[1].GetString()!;
long lastEventSequence = 0;

string snapshotId = await SeedAndSnapshotTheStartingStateAsync();

if (scenario == "locked")
{
    await PrintTheRefusedPublishAsync();
    return 1;
}

await RunTestAsync();
switch (scenario)
{
    case "restore":
        await RestoreSnapshotAsync();
        await PrintWhatTheNextTestFindsAsync($"after restore_server {snapshotId}");
        break;
    case "dirty":
        await PrintWhatTheNextTestFindsAsync("after the test");
        break;
    case "twice":
        await RestoreSnapshotAsync();
        await RunTestAsync();
        await RestoreSnapshotAsync();
        await PrintWhatTheNextTestFindsAsync($"after a second test and restore_server {snapshotId} again");
        break;
    case "reset":
        await CallServerToolAsync("reset_server", new());
        await PrintWhatTheNextTestFindsAsync("after reset_server");
        break;
    case "unknown":
        await PrintTheFailedRestoreAsync("p9");
        return 1;
    case "dropped":
        await TakeFourMoreSnapshotsAsync();
        await PrintTheFailedRestoreAsync(snapshotId);
        return 1;
}

return 0;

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

// The state every test starts from, seeded once and snapshotted once.
async Task<string> SeedAndSnapshotTheStartingStateAsync()
{
    await CallServerToolAsync("publish_message", new() { ["topic"] = "devices/lamp/state", ["payload"] = "off", ["retain"] = true });
    await CallServerToolAsync("publish_message", new() { ["queue"] = "jobs", ["payload"] = "job-1" });
    await CallServerToolAsync("publish_message", new() { ["queue"] = "jobs", ["payload"] = "job-2" });
    JsonElement snapshot = await CallServerToolAsync("snapshot_server", new());
    return snapshot.GetProperty("snapshot_id").GetString()!;
}

async Task PrintTheRefusedPublishAsync()
{
    JsonElement refused = await RunCurlAsync("-s", "-S", "-d", "on", mqttBaseUrl + "devices/lamp/state");
    int exitCode = refused.GetProperty("exitCode").GetInt32();
    string errorText = refused.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
    Console.WriteLine($"publish refused: exit {exitCode}, {errorText}");
}

async Task RestoreSnapshotAsync()
{
    await CallServerToolAsync("restore_server", new() { ["snapshot_id"] = snapshotId });
}

async Task TakeFourMoreSnapshotsAsync()
{
    for (int snapshotNumber = 0; snapshotNumber < 4; snapshotNumber++)
    {
        await CallServerToolAsync("snapshot_server", new());
    }
}

// A restore that fails is a tool error, so it is called directly to read the error text.
async Task PrintTheFailedRestoreAsync(string missingSnapshotId)
{
    CallToolResult failed = await surl.CallToolAsync("restore_server", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["snapshot_id"] = missingSnapshotId,
    });
    string errorText = failed.Content.OfType<TextContentBlock>().Single().Text;
    Console.WriteLine($"tool error {failed.IsError}: {errorText}");
}

// A test that changes the bus: it turns the lamp on, takes a job over AMQP and adds a device.
async Task RunTestAsync()
{
    await RunCurlAsync("-s", "-S", "-d", "on", mqttBaseUrl + "devices/lamp/state");
    await RunCurlAsync("-s", "-S", amqpBaseUrl + "%2F/jobs");
    await RunCurlAsync("-s", "-S", "-d", "on", mqttBaseUrl + "devices/hall/state");
}

// What the next test would find: two retained topics and the queue.
async Task PrintWhatTheNextTestFindsAsync(string when)
{
    Console.WriteLine(when + ":");
    foreach (string topic in new[] { "devices/lamp/state", "devices/hall/state" })
    {
        Console.WriteLine($"  {topic}: {await ReadRetainedTextAsync(topic)}");
    }

    JsonElement queued = await CallServerToolAsync("browse_queue", new() { ["queue"] = "jobs" });
    IEnumerable<string?> jobs = queued.GetProperty("messages")
        .EnumerateArray()
        .Select(message => message.GetProperty("text").GetString());
    Console.WriteLine($"  jobs: [{string.Join(", ", jobs)}]");
}

async Task<string?> ReadRetainedTextAsync(string topic)
{
    JsonElement kept = await CallServerToolAsync("read_retained_message", new() { ["topic"] = topic });
    bool hasRetainedMessage = kept.TryGetProperty("text", out JsonElement text);
    if (!hasRetainedMessage)
    {
        return "(nothing)";
    }

    return text.GetString();
}

// A surl-mcp tool on this server: its structured answer.
async Task<JsonElement> CallServerToolAsync(string tool, Dictionary<string, object?> toolArguments)
{
    toolArguments["server_id"] = serverId;
    CallToolResult result = await surl.CallToolAsync(tool, toolArguments);
    return result.StructuredContent!.Value;
}

// The curl tool runs curl's own arguments; a publish is not acknowledged, so the agent then waits,
// at most ten seconds, for the server to end the exchange.
async Task<JsonElement> RunCurlAsync(params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    await WaitForTheExchangeToEndAsync();
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

async Task WaitForTheExchangeToEndAsync()
{
    JsonElement ended = await CallServerToolAsync("wait_for_event", new()
    {
        ["kinds"] = new[] { "exchange_ended" },
        ["after_sequence"] = lastEventSequence,
        ["timeout_ms"] = 10_000,
    });
    lastEventSequence = ended.GetProperty("event").GetProperty("sequence").GetInt64();
}
