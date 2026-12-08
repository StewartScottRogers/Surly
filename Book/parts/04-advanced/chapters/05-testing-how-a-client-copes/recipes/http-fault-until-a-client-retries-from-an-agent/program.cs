// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent makes a surl-mcp server answer 503 until it has seen a client meet the fault, then takes
// the fault away and checks the client's retry got the file. Run: dotnet run program.cs -- <case>
//   solution  add the fault, start the client, wait for the event, remove the fault
//   kept      the fault is never removed
//   not-met   the client asks for a file the rule is not for, and the agent waits
//   removed   transfer before and after remove_fault
//   unknown-id  remove_fault of an ID the server has not given
//   scoped    the fault is for /report.txt and the client asks for /health.txt
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";
bool isFaultKept = scenario == "kept";
bool doesClientAvoidTheFault = scenario is "scoped" or "not-met";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["report.txt"] = "report ready\n", ["health.txt"] = "up\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string baseUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

string downloadPath = Path.Combine(workingFolder, "got.txt");
File.Delete(downloadPath);

// The first request curl-mcp makes has one-time set-up costs: make one before the test starts.
await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = baseUrl + "health.txt" });

// The rule has no times, so it acts on every request for /report.txt until it is removed.
CallToolResult added = await surl.CallToolAsync("add_fault", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["fault"] = "error;scheme=http;reply=503;path=/report.txt",
});
string faultId = added.StructuredContent!.Value.GetProperty("fault_id").GetString()!;
Console.WriteLine($"add_fault: {faultId}");

if (scenario == "removed")
{
    await TransferBeforeAndAfterRemovalAsync();
    return 0;
}

if (scenario == "unknown-id")
{
    await RemoveAFaultNeverGivenAsync();
    return 0;
}

// The client: curl with up to five retries, a second apart, started and not awaited. -f makes a 503 a failure.
string requestedFile = doesClientAvoidTheFault ? "health.txt" : "report.txt";
string retryCount = isFaultKept ? "2" : "5";
string[] clientArguments =
[
    "-s", "-f", "--retry", retryCount, "--retry-delay", "1", "-o", "got.txt",
    "-w", "%{http_code} %{num_retries}", baseUrl + requestedFile,
];
Task<CallToolResult> runningClient = curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = clientArguments }).AsTask();

if (scenario == "not-met")
{
    await WaitInVainForTheClientToMeetTheFaultAsync();
}

if (scenario == "solution")
{
    await WaitForTheClientToMeetTheFaultThenRemoveItAsync();
}

CallToolResult clientResult = await runningClient;
PrintWhatTheClientGot(clientResult);
await PrintWhatTheServerRecordedAsync();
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

// One attempt at a time: the rule answers 503, and once it is removed the same request is served.
async Task TransferBeforeAndAfterRemovalAsync()
{
    Console.WriteLine($"transfer before remove_fault: {await StatusOfOneRequestAsync()}");
    await RemoveTheFaultAsync();
    Console.WriteLine($"transfer after remove_fault: {await StatusOfOneRequestAsync()}");
}

async Task RemoveAFaultNeverGivenAsync()
{
    CallToolResult refused = await surl.CallToolAsync("remove_fault", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["fault_id"] = "f9",
    });
    string toolErrorWord = refused.IsError == true ? "yes" : "no";
    string refusalText = refused.Content.OfType<TextContentBlock>().Single().Text;
    Console.WriteLine($"remove_fault f9: tool error {toolErrorWord}, {refusalText}");
}

// The client asks for a file the rule is not for: the agent waits, and nothing is there to see.
async Task WaitInVainForTheClientToMeetTheFaultAsync()
{
    JsonElement waited = await WaitForFaultAppliedAsync(timeoutMilliseconds: 1500);
    Console.WriteLine($"wait_for_event: timed_out {waited.GetProperty("timed_out").GetRawText()}");
}

// Wait, with a bound, for the event that says the client met the fault, then take the rule away.
async Task WaitForTheClientToMeetTheFaultThenRemoveItAsync()
{
    JsonElement waited = await WaitForFaultAppliedAsync(timeoutMilliseconds: 10000);
    JsonElement metFault = waited.GetProperty("event");
    string kind = metFault.GetProperty("kind").GetString()!;
    string ruleId = metFault.GetProperty("rule_id").GetString()!;
    string target = metFault.GetProperty("target").GetString()!;
    Console.WriteLine($"wait_for_event: {kind} {ruleId} {target}");

    await RemoveTheFaultAsync();
    Console.WriteLine($"remove_fault: {faultId}");
}

async Task<JsonElement> WaitForFaultAppliedAsync(int timeoutMilliseconds)
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
        ["timeout_ms"] = timeoutMilliseconds,
    });
    return waited.StructuredContent!.Value;
}

async Task RemoveTheFaultAsync()
{
    await surl.CallToolAsync("remove_fault", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["fault_id"] = faultId,
    });
}

void PrintWhatTheClientGot(CallToolResult clientResult)
{
    string answerText = clientResult.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    string writtenOut = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string[] statusAndRetries = writtenOut.Split(' ');
    string statusCode = statusAndRetries[0];
    bool hasRetriedAtLeastOnce = int.Parse(statusAndRetries[1]) >= 1;
    Console.WriteLine($"curl: exit {answer.GetProperty("exitCode")}, status {statusCode}, retried at least once: {hasRetriedAtLeastOnce}");

    bool shouldShowDownload = File.Exists(downloadPath) && !isFaultKept;
    if (shouldShowDownload)
    {
        Console.Write($"got.txt: {File.ReadAllText(downloadPath)}");
    }
}

// The server's record: how many times the rule acted, and which rules are left.
async Task PrintWhatTheServerRecordedAsync()
{
    CallToolResult appliedResult = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
    });
    int timesActed = appliedResult.StructuredContent!.Value.GetProperty("events").GetArrayLength();
    if (scenario == "solution")
    {
        bool isWithinFiveRetries = timesActed is >= 1 and <= 5;
        Console.WriteLine($"fault_applied: at least once, at most five: {isWithinFiveRetries}");
    }
    else
    {
        Console.WriteLine($"fault_applied: {timesActed}");
    }

    CallToolResult listed = await surl.CallToolAsync("list_faults", new Dictionary<string, object?> { ["server_id"] = serverId });
    int ruleCount = listed.StructuredContent!.Value.GetProperty("faults").GetArrayLength();
    Console.WriteLine($"list_faults: {ruleCount} rules");
}

// The status of one request for the faulted file, through transfer: one attempt, no retry.
async Task<int> StatusOfOneRequestAsync()
{
    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = baseUrl + "report.txt" });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.GetProperty("statusCode").GetInt32();
}
