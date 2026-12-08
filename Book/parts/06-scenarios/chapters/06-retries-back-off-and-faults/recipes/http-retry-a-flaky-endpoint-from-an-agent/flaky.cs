// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent makes a surl-mcp server answer the first two requests for a file 503, fetches it
// through curl-mcp with retries, and counts what the server did. Run: dotnet run flaky.cs -- <case>
//   curl       the curl tool with --retry 3 (the default)
//   curl-few   the curl tool with -f --retry 1
//   transfer   transfer in a loop, with the agent's own doubling wait
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "curl";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// A server on a free port with one file in memory, then a rule that answers the first two requests for it 503.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string helloUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "hello.txt";
CallToolResult added = await surl.CallToolAsync("add_fault", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["fault"] = "error;scheme=http;reply=503;path=/hello.txt;times=2",
});
Console.WriteLine($"add_fault: {added.StructuredContent!.Value.GetProperty("fault_id")}");

bool isCurlTool = scenario is "curl" or "curl-few";
if (isCurlTool)
{
    await RunCurlWithRetriesAsync();
}
else
{
    await TransferWithTheAgentsOwnWaitAsync();
}

await ReportWhatTheServerCountedAsync();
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

// The curl tool runs a curl command line in-process and answers its exit code and output as JSON text.
async Task RunCurlWithRetriesAsync()
{
    string[] retryOptions = scenario == "curl" ? ["--retry", "3"] : ["-f", "--retry", "1"];
    string[] curlArguments = new[] { "--no-progress-meter", "-w", "%{http_code} %{num_retries}\n" }
        .Concat(retryOptions)
        .Append(helloUrl)
        .ToArray();
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments,
    });
    JsonElement answer = Answer(ran);
    string toolError = ran.IsError == true ? "yes" : "no";
    Console.WriteLine($"curl: exit {answer.GetProperty("exitCode")}, tool error: {toolError}");
    IEnumerable<string> outputLines = Lines(answer, "standardOutput").Concat(Lines(answer, "standardError"));
    foreach (string line in outputLines)
    {
        Console.WriteLine($"  {line}");
    }
}

// transfer makes one attempt each call; a 503 is an answer, so the agent decides to wait and ask again.
async Task TransferWithTheAgentsOwnWaitAsync()
{
    TimeSpan wait = TimeSpan.FromSeconds(1);
    for (int attempt = 1; attempt <= 4; attempt++)
    {
        JsonElement answer = await TransferOnceAsync(attempt);
        bool isServiceUnavailable = answer.GetProperty("statusCode").GetInt32() == 503;
        if (!isServiceUnavailable)
        {
            Console.Write($", {answer.GetProperty("body").GetProperty("content").GetString()}");
            return;
        }

        Console.WriteLine($", waiting {wait.TotalSeconds} s");
        await Task.Delay(wait);
        wait *= 2;
    }
}

// One transfer call; the line it starts is ended by the caller.
async Task<JsonElement> TransferOnceAsync(int attempt)
{
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = helloUrl });
    JsonElement answer = Answer(fetched);
    int status = answer.GetProperty("statusCode").GetInt32();
    string failureKind = answer.GetProperty("failure").ValueKind.ToString().ToLowerInvariant();
    string toolError = fetched.IsError == true ? "yes" : "no";
    Console.Write($"transfer {attempt}: {status}, failure {failureKind}, tool error: {toolError}");
    return answer;
}

// What the server counted: the times the rule acted, and what is left of it.
async Task ReportWhatTheServerCountedAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
    });
    int timesApplied = events.StructuredContent!.Value.GetProperty("events").GetArrayLength();
    Console.WriteLine($"get_events: {timesApplied} fault_applied");
    CallToolResult faults = await surl.CallToolAsync("list_faults", new Dictionary<string, object?> { ["server_id"] = serverId });
    JsonElement rule = faults.StructuredContent!.Value.GetProperty("faults")[0];
    Console.WriteLine($"list_faults: {rule.GetProperty("fault_id")} remaining {rule.GetProperty("remaining")}");
}

// curl-mcp answers in text, as JSON.
static JsonElement Answer(CallToolResult result) =>
    JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;

// One stream of the curl tool's answer, line by line, without line ends.
static IEnumerable<string> Lines(JsonElement answer, string stream)
{
    string content = answer.GetProperty(stream).GetProperty("content").GetString() ?? "";
    return content
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.TrimEnd('\r'));
}
