// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent makes a surl-mcp server drop the first request for a file, fetches it through curl-mcp,
// and counts what each side saw. Run: dotnet run recover.cs -- <case>
//   retry      the curl tool with --retry 1 --retry-all-errors (the default)
//   retry-alone  the curl tool with --retry 1 only
//   transfer   transfer twice: it makes no retry of its own
//   other-path two requests for another path on one connection: the rule does not act
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "retry";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// A server on a free port with one file in memory, then a rule that drops the first request for it.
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
    ["fault"] = "drop;stage=command;path=/hello.txt;times=1",
});
Console.WriteLine($"add_fault: {added.StructuredContent!.Value.GetProperty("fault_id")}");

switch (scenario)
{
    case "retry":
        await RunCurlAsync(["-s", "--retry", "1", "--retry-all-errors", "-w", "%{num_retries}\n", helloUrl]);
        break;
    case "retry-alone":
        await RunCurlAsync(["-s", "--retry", "1", "-w", "%{num_retries}\n", helloUrl]);
        break;
    case "other-path":
        // Two requests for a path the rule does not name, on one connection.
        string otherUrl = helloUrl.Replace("hello.txt", "other.txt");
        await RunCurlAsync(["-s", "-w", "%{http_code} %{num_connects}\n", otherUrl, otherUrl]);
        break;
    default:
        await TransferTwiceAsync();
        break;
}

await WaitUntilEveryExchangeHasEndedAsync();
await PrintWhatTheServerCountedAsync();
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
async Task RunCurlAsync(string[] curlArguments)
{
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = ParseAnswer(ran);
    string writtenOut = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string outputOnOneLine = writtenOut.Replace("\n", " | ").TrimEnd(' ', '|');
    Console.WriteLine($"curl: exit {answer.GetProperty("exitCode")}, {outputOnOneLine}");
}

// transfer makes one attempt each call; a dropped connection is a failure with curl's exit code.
async Task TransferTwiceAsync()
{
    for (int attempt = 1; attempt <= 2; attempt++)
    {
        CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = helloUrl });
        JsonElement answer = ParseAnswer(fetched);
        JsonElement failure = answer.GetProperty("failure");
        bool hasFailed = failure.ValueKind == JsonValueKind.Object;
        if (hasFailed)
        {
            string toolErrorWord = fetched.IsError == true ? "yes" : "no";
            Console.WriteLine($"transfer {attempt}: curl exit {failure.GetProperty("exitCode")}, tool error: {toolErrorWord}");
            continue;
        }

        string bodyText = answer.GetProperty("body").GetProperty("content").GetString()!;
        Console.WriteLine($"transfer {attempt}: {answer.GetProperty("statusCode")} {bodyText.TrimEnd()}");
    }
}

// The server records an exchange a moment after curl has its answer: ask until every exchange
// that started has ended, for at most 10 s, before reading the record.
async Task WaitUntilEveryExchangeHasEndedAsync()
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (DateTime.UtcNow < deadline)
    {
        bool hasEveryExchangeEnded = await HasEveryExchangeEndedAsync();
        if (hasEveryExchangeEnded)
        {
            return;
        }

        await Task.Delay(100);
    }
}

async Task<bool> HasEveryExchangeEndedAsync()
{
    CallToolResult seen = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_started", "exchange_ended" },
    });
    List<string?> eventKinds = seen.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .Select(serverEvent => serverEvent.GetProperty("kind").GetString())
        .ToList();
    int startedCount = eventKinds.Count(kind => kind == "exchange_started");
    int endedCount = eventKinds.Count(kind => kind == "exchange_ended");
    return startedCount == endedCount;
}

// What the server counted: its exchanges, the times the rule acted, and what is left of the rule.
async Task PrintWhatTheServerCountedAsync()
{
    CallToolResult servers = await surl.CallToolAsync("list_servers", new Dictionary<string, object?>());
    JsonElement thisServer = servers.StructuredContent!.Value
        .GetProperty("servers")
        .EnumerateArray()
        .Single(listed => listed.GetProperty("server_id").GetString() == serverId);
    Console.WriteLine($"list_servers: exchange_count {thisServer.GetProperty("exchange_count")}");

    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
    });
    int faultsApplied = events.StructuredContent!.Value.GetProperty("events").GetArrayLength();
    Console.WriteLine($"get_events: {faultsApplied} fault_applied");

    CallToolResult faults = await surl.CallToolAsync("list_faults", new Dictionary<string, object?> { ["server_id"] = serverId });
    JsonElement rule = faults.StructuredContent!.Value.GetProperty("faults")[0];
    Console.WriteLine($"list_faults: {rule.GetProperty("fault_id")} remaining {rule.GetProperty("remaining")}");
}

static JsonElement ParseAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
