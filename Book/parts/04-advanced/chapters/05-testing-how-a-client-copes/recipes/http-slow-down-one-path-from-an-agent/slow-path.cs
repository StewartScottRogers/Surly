// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a surl-mcp server that holds every request under /slow five seconds, then
// fetches a slow path and a fast one at once through curl-mcp.
// Run: dotnet run slow-path.cs -- [seconds] [path]
//   seconds   transfer's timeoutSeconds for each fetch (2 if not given; 0 for none)
//   path      the second path, fetched beside /slow/report.txt (/hello.txt if not given)
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

double limitInSeconds = args.Length > 0 ? double.Parse(args[0]) : 2;
string otherPath = args.Length > 1 ? args[1] : "/hello.txt";
bool hasLimit = limitInSeconds > 0;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The rule is surl's own --fault option, passed in arguments.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string>
    {
        ["hello.txt"] = "hello from surl\n",
        ["slow/report.txt"] = "the slow report\n",
        ["slowness.txt"] = "not slow at all\n",
    },
    ["arguments"] = new[] { "--fault", "delay;stage=command;path=/slow;ms=5000" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// Two transfers at once; each prints a line as it ends.
await Task.WhenAll(FetchAsync("/slow/report.txt"), FetchAsync(otherPath));
await PrintAppliedFaultsAsync();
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

// The server kept an event each time the rule held a request.
async Task PrintAppliedFaultsAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
    });
    foreach (JsonElement appliedFault in events.StructuredContent!.Value.GetProperty("events").EnumerateArray())
    {
        Console.WriteLine($"get_events: {appliedFault.GetProperty("fault_kind")} on {appliedFault.GetProperty("target")}");
    }
}

// transfer answers in text, as JSON: a status, or a failure with curl's exit code.
async Task FetchAsync(string path)
{
    var transferArguments = new Dictionary<string, object?> { ["url"] = serverUrl + path.TrimStart('/') };
    if (hasLimit)
    {
        transferArguments["timeoutSeconds"] = limitInSeconds;
    }

    var clock = Stopwatch.StartNew();
    CallToolResult result = await curl.CallToolAsync("transfer", transferArguments);
    string outcome = DescribeOutcome(result);
    bool isWithinTheHold = clock.Elapsed.TotalSeconds < 5;
    string timing = isWithinTheHold ? "within" : "after";
    Console.WriteLine($"{path}: {outcome}, {timing} 5 s");
}

static string DescribeOutcome(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    JsonElement failure = answer.GetProperty("failure");
    bool hasFailed = failure.ValueKind == JsonValueKind.Object;
    if (!hasFailed)
    {
        return $"{answer.GetProperty("statusCode")}";
    }

    string toolErrorWord = result.IsError == true ? "yes" : "no";
    return $"curl exit {failure.GetProperty("exitCode")}, tool error: {toolErrorWord}";
}
