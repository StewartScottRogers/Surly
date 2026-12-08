// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent makes a surl-mcp server hold the first request for a file five seconds, fetches it
// through curl-mcp under a time limit, and asks the server what it held.
// Run: dotnet run hang.cs -- <case>
//   timeout    transfer with timeoutSeconds 2 (the default)
//   none       transfer with no limit
//   retry      the curl tool with -m 2 --retry 1
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "timeout";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The rule is surl's own --fault option, passed in arguments: hold the first request for /hello.txt 5 s.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    ["arguments"] = new[] { "--fault", "delay;ms=5000;stage=command;path=/hello.txt;times=1" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string helloUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

var clock = Stopwatch.StartNew();
CallToolResult result = scenario == "retry"
    ? await FetchWithCurlToolAsync()
    : await FetchWithTransferAsync(hasTimeLimit: scenario == "timeout");

bool isToolError = result.IsError == true;
string toolErrorShown = isToolError ? "yes" : "no";
string timing = clock.Elapsed.TotalSeconds < 5 ? "within" : "after";
Console.WriteLine($"tool error: {toolErrorShown}, {timing} 5 s");

// What the server kept: an event each time the rule held a request, and what is left of the rule.
await PrintFaultsAppliedAsync();
await PrintRemainingRuleAsync();
return isToolError ? 1 : 0;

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

// The curl tool runs a curl command line in-process; -m limits each try and --retry retries a timeout.
async Task<CallToolResult> FetchWithCurlToolAsync()
{
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "--no-progress-meter", "-m", "2", "--retry", "1", "-w", "%{http_code} %{num_retries}\n", helloUrl },
    });
    JsonElement curlRun = ParseTextAnswer(ran);
    Console.WriteLine($"curl: exit {curlRun.GetProperty("exitCode")}");
    PrintIndented(curlRun, "standardOutput");
    PrintIndented(curlRun, "standardError");
    return ran;
}

// transfer: one attempt, with timeoutSeconds as the limit on the whole transfer, or none.
async Task<CallToolResult> FetchWithTransferAsync(bool hasTimeLimit)
{
    var request = new Dictionary<string, object?> { ["url"] = helloUrl };
    if (hasTimeLimit)
    {
        request["timeoutSeconds"] = 2;
    }

    CallToolResult fetched = await curl.CallToolAsync("transfer", request);
    JsonElement transferred = ParseTextAnswer(fetched);
    Console.WriteLine(DescribeTransfer(transferred));
    return fetched;
}

async Task PrintFaultsAppliedAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
    });
    foreach (JsonElement faultEvent in events.StructuredContent!.Value.GetProperty("events").EnumerateArray())
    {
        Console.WriteLine($"get_events: {faultEvent.GetProperty("fault_kind")} on {faultEvent.GetProperty("target")}");
    }
}

async Task PrintRemainingRuleAsync()
{
    CallToolResult faults = await surl.CallToolAsync("list_faults", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
    });
    JsonElement rule = faults.StructuredContent!.Value.GetProperty("faults")[0];
    Console.WriteLine($"list_faults: {rule.GetProperty("fault_id")} remaining {rule.GetProperty("remaining")}");
}

// A failed transfer is a tool error whose failure carries curl's exit code; otherwise the status and body.
static string DescribeTransfer(JsonElement transferred)
{
    JsonElement failure = transferred.GetProperty("failure");
    if (failure.ValueKind is JsonValueKind.Object)
    {
        return $"transfer: curl exit {failure.GetProperty("exitCode")}, {failure.GetProperty("kind")}";
    }

    string body = transferred.GetProperty("body").GetProperty("content").GetString()!.TrimEnd();
    return $"transfer: {transferred.GetProperty("statusCode")}, {body}";
}

static void PrintIndented(JsonElement curlRun, string streamName)
{
    string content = curlRun.GetProperty(streamName).GetProperty("content").GetString() ?? "";
    foreach (string line in content.Split('\n', StringSplitOptions.RemoveEmptyEntries))
    {
        Console.WriteLine($"  {line.TrimEnd('\r')}");
    }
}

// curl-mcp answers in text, as JSON.
static JsonElement ParseTextAnswer(CallToolResult result) =>
    JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;
