// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tunes a client's retry policy by experiment: for a server that fails its first N
// requests with 503, N growing from 1 to 3, it tries retry counts and delays with the curl tool,
// cheapest first, and recommends the smallest policy that still succeeds.
// Run: dotnet run tune.cs [-- <case>]
//   (no argument)  the sweep over N = 1, 2, 3 and the recommendation
//   events         one trial, then the fault events the server recorded for it
//   no-fail        a trial without -f: the last 503 exits 0
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "sweep";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The service under test: one file on a free port.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["status.json"] = """{"ok":true}""" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string statusUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "status.json";

if (scenario == "no-fail")
{
    await StartFreshOutageAsync(2);
    string trialResult = await RunTrialAsync(1, 1, shouldFailOnErrorStatus: false);
    Console.WriteLine($"2 failures, --retry 1 without -f: {trialResult}");
    return 0;
}

if (scenario == "events")
{
    long sequenceBeforeTrial = await ReadLastEventSequenceAsync();
    await StartFreshOutageAsync(2);
    string trialResult = await RunTrialAsync(2, 1);
    Console.WriteLine($"2 failures, --retry 2 --retry-delay 1: {trialResult}");
    await PrintFaultsAppliedSinceAsync(sequenceBeforeTrial);
    return 0;
}

// The policies to try, cheapest first: by the seconds spent waiting between tries, then by tries.
(int Retries, int Delay)[] policies = [(0, 1), (1, 1), (1, 2), (2, 1), (3, 1), (2, 2), (3, 2)];
(int Retries, int Delay) recommended = (0, 0);
for (int failures = 1; failures <= 3; failures++)
{
    (int Retries, int Delay)? cheapestPolicy = await FindCheapestPolicyThatSucceedsAsync(failures);
    if (cheapestPolicy is not { } winner)
    {
        continue;
    }

    recommended = (Math.Max(recommended.Retries, winner.Retries), Math.Max(recommended.Delay, winner.Delay));
}

int mostSecondsOfWaiting = recommended.Retries * recommended.Delay;
Console.WriteLine($"recommended: --retry {recommended.Retries} --retry-delay {recommended.Delay}, at most {mostSecondsOfWaiting} s of waiting");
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

// Tries each policy in order against a fresh outage of this size, printing each trial, until one succeeds.
async Task<(int Retries, int Delay)?> FindCheapestPolicyThatSucceedsAsync(int failures)
{
    foreach ((int retries, int delay) in policies)
    {
        await StartFreshOutageAsync(failures);
        string trialResult = await RunTrialAsync(retries, delay);
        Console.WriteLine($"{failures} failures, --retry {retries} --retry-delay {delay}: {trialResult}");
        bool hasSucceeded = trialResult.StartsWith("exit 0");
        if (hasSucceeded)
        {
            return (retries, delay);
        }
    }

    return null;
}

// A fresh outage: remove the last trial's rule, then fail the next N requests with 503.
async Task StartFreshOutageAsync(int failures)
{
    CallToolResult listed = await surl.CallToolAsync("list_faults", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
    });
    foreach (JsonElement rule in listed.StructuredContent!.Value.GetProperty("faults").EnumerateArray())
    {
        await surl.CallToolAsync("remove_fault", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["fault_id"] = rule.GetProperty("fault_id").GetString(),
        });
    }

    await surl.CallToolAsync("add_fault", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["fault"] = $"error;scheme=http;reply=503;times={failures}",
    });
}

// One trial of a policy with the curl tool: its exit code, the last status and the retries made.
async Task<string> RunTrialAsync(int retries, int delay, bool shouldFailOnErrorStatus = true)
{
    string[] policyArguments = ["-s", "-S", "--max-time", "30", "--retry", $"{retries}", "--retry-delay", $"{delay}", "-o", "status.out", "-w", "%{http_code} %{num_retries}", statusUrl];
    string[] curlArguments = shouldFailOnErrorStatus ? ["-f", .. policyArguments] : policyArguments;
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(ran.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement curlRun = answer.RootElement;
    string written = curlRun.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string[] statusAndRetries = written.Trim().Split(' ');
    string lastStatus = statusAndRetries[0];
    string retriesMade = statusAndRetries[1];
    return $"exit {curlRun.GetProperty("exitCode").GetInt32()}, status {lastStatus} after {retriesMade} retries";
}

// The sequence number of the server's last event, so a later get_events reads only what follows.
async Task<long> ReadLastEventSequenceAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
    });
    return events.StructuredContent!.Value.GetProperty("events").EnumerateArray()
        .Select(serverEvent => serverEvent.GetProperty("sequence").GetInt64())
        .DefaultIfEmpty(0)
        .Max();
}

async Task PrintFaultsAppliedSinceAsync(long sequence)
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
        ["after_sequence"] = sequence,
    });
    foreach (JsonElement faultEvent in events.StructuredContent!.Value.GetProperty("events").EnumerateArray())
    {
        string faultKind = faultEvent.GetProperty("fault_kind").GetString()!;
        string target = faultEvent.GetProperty("target").GetString()!;
        Console.WriteLine($"fault_applied: {faultKind} on {target}");
    }
}
