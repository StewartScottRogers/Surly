// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent ends a download early both ways: through surl-mcp it runs an HTTP server with two listeners
// and adds a fault rule to each that cuts a connection after 1,000,000 bytes, one closing cleanly and
// one resetting; it downloads the same file from each with curl-mcp's curl tool, then reads the
// server's events and fault rules to see which rule ended which download.
// Run: dotnet run program.cs -- <case>
//   graceful  download from the listener whose rule closes cleanly (the default)
//   reset     download from the listener whose rule resets
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "graceful";

// site/big.bin: 2,000,000 random bytes, in the folder both hosts are confined to.
string workingFolder = Directory.GetCurrentDirectory();
Directory.CreateDirectory("site");
Directory.CreateDirectory("dl");
byte[] bigFile = RandomNumberGenerator.GetBytes(2_000_000);
File.WriteAllBytes(Path.Combine("site", "big.bin"), bigFile);

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One server serving site on two HTTP listen URLs, ports chosen by the host.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0", "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--directory", "site" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string[] listenerUrls = startedServer.GetProperty("bound_urls")
    .EnumerateArray()
    .Select(boundUrl => boundUrl.GetString()!)
    .ToArray();
string gracefulListenerUrl = listenerUrls[0];
string resetListenerUrl = listenerUrls[1];

// One rule per listener: both cut a connection once 1,000,000 bytes, the head included, have gone out
// on it; close says how, graceful on the first, reset (the default, close left out) on the second.
await surl.CallToolAsync("add_fault", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["fault"] = $"drop;listener={gracefulListenerUrl};after-bytes=1000000",
    ["close"] = "graceful",
});
await surl.CallToolAsync("add_fault", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["fault"] = $"drop;listener={resetListenerUrl};after-bytes=1000000",
});

string listenerUrl = scenario == "reset" ? resetListenerUrl : gracefulListenerUrl;
await DownloadAsync(listenerUrl);
ReportWhatWasKept();
string ruleId = await ReportTheServersAccountAsync();
await ReportHowTheRuleClosesAsync(ruleId);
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

// The download, from the listener the case names. -w prints the status, the head's size and the body
// bytes received; --max-time bounds a transfer that would otherwise wait.
async Task DownloadAsync(string fromListenerUrl)
{
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[]
        {
            "-sS", "--max-time", "30", "-o", $"dl/{scenario}.bin",
            "-w", "%{http_code} %{size_header} %{size_download}", fromListenerUrl + "big.bin",
        },
    });
    JsonElement curlRun = JsonDocument.Parse(ran.Content.OfType<TextContentBlock>().Single().Text).RootElement;
    int exitCode = curlRun.GetProperty("exitCode").GetInt32();
    string writeOut = curlRun.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string standardError = curlRun.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
    Console.WriteLine($"{scenario}: exitCode {exitCode}, -w {writeOut}");
    Console.WriteLine($"failure: {DescribeFailure(curlRun)}");
    Console.WriteLine($"stderr: {standardError}");
}

// What the curl tool left on disk: how many bytes, and whether they are the start of the file.
void ReportWhatWasKept()
{
    byte[] keptBytes = File.ReadAllBytes(Path.Combine("dl", $"{scenario}.bin"));
    bool isStartOfFile = keptBytes.AsSpan().SequenceEqual(bigFile.AsSpan(0, keptBytes.Length));
    Console.WriteLine($"kept: {keptBytes.Length} bytes, the start of the file: {isStartOfFile}");
}

// The server's account: the exchange's end with the bytes it sent, and the fault rule that cut it.
// The server records the end a moment after the client sees it, so wait for it first.
async Task<string> ReportTheServersAccountAsync()
{
    await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 10000,
    });
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied", "exchange_ended" },
    });
    string appliedRuleId = "";
    foreach (JsonElement serverEvent in events.StructuredContent!.Value.GetProperty("events").EnumerateArray())
    {
        bool isFaultApplied = serverEvent.GetProperty("kind").GetString() == "fault_applied";
        if (!isFaultApplied)
        {
            Console.WriteLine($"exchange_ended: sent {serverEvent.GetProperty("sent_byte_count").GetInt64()} bytes");
            continue;
        }

        appliedRuleId = serverEvent.GetProperty("rule_id").GetString()!;
        Console.WriteLine($"fault_applied: rule {appliedRuleId}, {serverEvent.GetProperty("fault_kind").GetString()}");
    }

    return appliedRuleId;
}

// list_faults: the rule's own item says how it closes; no close key means reset, the default.
async Task ReportHowTheRuleClosesAsync(string appliedRuleId)
{
    CallToolResult faults = await surl.CallToolAsync("list_faults", new Dictionary<string, object?> { ["server_id"] = serverId });
    string item = faults.StructuredContent!.Value
        .GetProperty("faults")
        .EnumerateArray()
        .Single(rule => rule.GetProperty("fault_id").GetString() == appliedRuleId)
        .GetProperty("item")
        .GetString()!;
    bool isGraceful = item.Contains("close=graceful");
    string closing = isGraceful ? "graceful" : "reset";
    Console.WriteLine($"rule {appliedRuleId} closes: {closing}");
}

// The failure text's last line names the exit code; a run without a failure object has none.
static string DescribeFailure(JsonElement curlRun)
{
    bool hasFailure = curlRun.TryGetProperty("failure", out JsonElement failure)
        && failure.ValueKind == JsonValueKind.Object;
    if (!hasFailure)
    {
        return "none";
    }

    return failure.GetProperty("text").GetString()!.Split('\n').Last();
}
