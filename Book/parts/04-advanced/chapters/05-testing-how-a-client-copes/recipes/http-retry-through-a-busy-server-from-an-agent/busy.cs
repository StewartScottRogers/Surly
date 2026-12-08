// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent makes a surl-mcp server busy (503) for the first two requests for a report, fetches it
// through curl-mcp with retries, and asks the server what it saw. Run: dotnet run busy.cs -- <case>
//   curl       the curl tool with --retry 2 --retry-delay 1 (the default)
//   curl-few   the curl tool with -f --retry 1
//   health     the curl tool with --retry 2 on a path that is never busy
//   transfer   transfer in a loop, with the agent's own one-second wait
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "curl";
bool isCurlToolScenario = scenario is "curl" or "curl-few" or "health";
bool isTimedScenario = scenario is "curl" or "transfer";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// A server on a free port with two files in memory, then a rule that makes /report.txt busy for two requests.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["report.txt"] = "report ready\n", ["health.txt"] = "up\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string baseUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
CallToolResult added = await surl.CallToolAsync("add_fault", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["fault"] = "error;scheme=http;reply=503;path=/report.txt;times=2",
});
Console.WriteLine($"add_fault: {added.StructuredContent!.Value.GetProperty("fault_id")}");

// The first transfer curl-mcp makes has one-time set-up costs: make one, to a path that is never busy,
// before anything is timed.
await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = baseUrl + "health.txt" });

string wantedFile = scenario == "health" ? "health.txt" : "report.txt";
string wantedUrl = baseUrl + wantedFile;
var clock = Stopwatch.StartNew();
if (isCurlToolScenario)
{
    await FetchWithCurlRetriesAsync();
}
else
{
    await FetchWithTheAgentsOwnRetriesAsync();
}

// Timing as a range that holds on a loaded machine: two waits of one second, nowhere near twenty.
if (isTimedScenario)
{
    bool hasWaitedAboutTwoSeconds = clock.Elapsed.TotalSeconds is >= 2 and < 20;
    Console.WriteLine($"waited between 2 and 20 s: {hasWaitedAboutTwoSeconds}");
}

await WaitUntilEveryExchangeHasEndedAsync();
await PrintWhatTheServerSawAsync();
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
async Task FetchWithCurlRetriesAsync()
{
    string[] retryArguments = scenario switch
    {
        "curl" => ["--retry", "2", "--retry-delay", "1"],
        "curl-few" => ["-f", "--retry", "1", "--retry-delay", "1"],
        _ => ["--retry", "2"],
    };
    string[] curlArguments = ["--no-progress-meter", "-w", "%{http_code} %{num_retries}\n", .. retryArguments, wantedUrl];
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = ParseAnswer(ran);
    Console.WriteLine($"curl: exit {answer.GetProperty("exitCode")}, tool error: {ToolErrorWord(ran)}");

    IEnumerable<string> outputLines = LinesOf(answer, "standardOutput").Concat(LinesOf(answer, "standardError"));
    foreach (string line in outputLines)
    {
        Console.WriteLine($"  {line}");
    }
}

// transfer makes one attempt each call; a 503 is an answer, so the agent decides to wait and ask again.
async Task FetchWithTheAgentsOwnRetriesAsync()
{
    for (int attempt = 1; attempt <= 4; attempt++)
    {
        CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = wantedUrl });
        JsonElement answer = ParseAnswer(fetched);
        int statusCode = answer.GetProperty("statusCode").GetInt32();
        string failureKind = answer.GetProperty("failure").ValueKind.ToString().ToLowerInvariant();
        Console.Write($"transfer {attempt}: {statusCode}, failure {failureKind}, tool error: {ToolErrorWord(fetched)}");

        bool isBusy = statusCode == 503;
        if (!isBusy)
        {
            string bodyText = answer.GetProperty("body").GetProperty("content").GetString()!;
            Console.WriteLine($", {bodyText.TrimEnd()}");
            return;
        }

        Console.WriteLine(", waiting 1 s");
        await Task.Delay(TimeSpan.FromSeconds(1));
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

// What the server saw: the request lines it received for the path, the times the rule acted, what is left of it.
async Task PrintWhatTheServerSawAsync()
{
    CallToolResult exchanges = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    IEnumerable<string?> receivedData = exchanges.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(chunk => chunk.GetProperty("data").GetString());
    string receivedText = string.Concat(receivedData);
    int requestCount = Regex.Count(receivedText, $"GET /{wantedFile} HTTP/1.1");
    Console.WriteLine($"get_exchanges: {requestCount} requests for /{wantedFile}");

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

static string ToolErrorWord(CallToolResult result) => result.IsError == true ? "yes" : "no";

// One stream of the curl tool's answer, line by line, without line ends.
static IEnumerable<string> LinesOf(JsonElement answer, string streamName)
{
    string streamText = answer.GetProperty(streamName).GetProperty("content").GetString() ?? "";
    return streamText
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.TrimEnd('\r'));
}
