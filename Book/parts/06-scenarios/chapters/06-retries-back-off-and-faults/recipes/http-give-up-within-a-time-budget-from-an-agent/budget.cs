// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent makes a surl-mcp server slow and failing, fetches from it through curl-mcp with a retry
// time budget, times the whole loop and counts what the server did. Run: dotnet run budget.cs -- <case>
//   curl       every try held 1.5 s then 503; curl tool, --retry 10 --retry-max-time 5 (the default)
//   no-budget  the same server; curl tool, --retry 3 and no budget
//   hang       every request held 5 s; curl tool, -m 1 --retry 10 --retry-max-time 3
//   transfer   every request held 5 s; transfer with timeoutSeconds 1, the agent's own 3 s budget
// A second argument, such as "retries", prints only the lines that start with it.
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "curl";

// A second argument, a label, prints only that label's lines, so each case checks one claim.
if (args.Length > 1)
{
    Console.SetOut(new LineFilter(Console.Out, args[1]));
}

bool isHanging = scenario is "hang" or "transfer";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["report.txt"] = "report ready\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string reportUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "report.txt";

// The first transfer in curl-mcp pays a one-time set-up: make it, untimed, before any rule.
await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = reportUrl, ["timeoutSeconds"] = 30 });

await AddFaultsAsync();

Stopwatch clock = Stopwatch.StartNew();
int tries = scenario == "transfer"
    ? await TransferWithTheAgentsOwnBudgetAsync()
    : await RunCurlWithItsOwnBudgetAsync();

double seconds = clock.Elapsed.TotalSeconds;
(double minimumSeconds, double maximumSeconds) = ExpectedSecondsFor(scenario);
bool isWithinRange = seconds >= minimumSeconds && seconds < maximumSeconds;
string verdict = isWithinRange ? "yes" : $"no, {seconds:0.0} s";
Console.WriteLine($"took {minimumSeconds} to {maximumSeconds} s: {verdict}");

await ReportWhatTheServerSawAsync();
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

// Now the faults: hold each connection 1.5 s and answer every request 503, or hold every request 5 s.
async Task AddFaultsAsync()
{
    string[] faults = isHanging
        ? ["delay;stage=command;ms=5000"]
        : ["delay;ms=1500", "error;scheme=http;reply=503"];
    foreach (string fault in faults)
    {
        await surl.CallToolAsync("add_fault", new Dictionary<string, object?> { ["server_id"] = serverId, ["fault"] = fault });
    }
}

// transfer makes one attempt per call; timeoutSeconds bounds it. The agent keeps the budget:
// after a failed call it stops once 3 s have passed, else waits 1 s and calls again.
async Task<int> TransferWithTheAgentsOwnBudgetAsync()
{
    int transferTries = 1;
    int exitCode = await TransferOnceAsync();
    while (!HasAgentGivenUp(transferTries))
    {
        await Task.Delay(TimeSpan.FromSeconds(1));
        transferTries++;
        exitCode = await TransferOnceAsync();
    }

    Console.WriteLine($"transfer: exit {exitCode} after {transferTries - 1} retries");
    return transferTries;
}

async Task<int> TransferOnceAsync()
{
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = reportUrl, ["timeoutSeconds"] = 1 });
    JsonElement failure = Answer(fetched).GetProperty("failure");
    return failure.GetProperty("exitCode").GetInt32();
}

bool HasAgentGivenUp(int transferTries)
{
    bool hasUsedTenRetries = transferTries == 11;
    bool hasBudgetPassed = clock.Elapsed >= TimeSpan.FromSeconds(3);
    return hasUsedTenRetries || hasBudgetPassed;
}

// The curl tool runs a curl command line in-process: curl keeps the budget itself.
async Task<int> RunCurlWithItsOwnBudgetAsync()
{
    string[] curlArguments = new[] { "-s", "-w", "%{http_code} %{num_retries}" }
        .Concat(RetryOptionsFor(scenario))
        .Append(reportUrl)
        .ToArray();
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments,
    });
    JsonElement answer = Answer(ran);
    string written = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"curl: exit {answer.GetProperty("exitCode")}, {written}");
    int retries = int.Parse(written.Split(' ')[1]);
    return retries + 1;
}

// What the server saw: each rule acts once per try.
async Task ReportWhatTheServerSawAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
    });
    List<IGrouping<string?, JsonElement>> eventsByRule = events.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .GroupBy(applied => applied.GetProperty("rule_id").GetString())
        .ToList();
    IEnumerable<string?> ruleIds = eventsByRule.Select(rule => rule.Key);
    bool isOncePerTry = eventsByRule.All(rule => rule.Count() == tries);
    string agreement = isOncePerTry ? "yes" : "no";
    Console.WriteLine($"fault_applied: {string.Join(" ", ruleIds)}, once per try: {agreement}");
}

static string[] RetryOptionsFor(string scenario) => scenario switch
{
    "no-budget" => ["-f", "--retry", "3", "--retry-delay", "1"],
    "hang" => ["-m", "1", "--retry", "10", "--retry-delay", "1", "--retry-max-time", "3"],
    _ => ["-f", "--retry", "10", "--retry-delay", "1", "--retry-max-time", "5"],
};

static (double Minimum, double Maximum) ExpectedSecondsFor(string scenario) => scenario switch
{
    "no-budget" => (9.0, 40.0),
    "curl" => (5.0, 15.0),
    _ => (3.0, 12.0),
};

// curl-mcp answers in text, as JSON.
static JsonElement Answer(CallToolResult result) =>
    JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;

// Shows only the lines that start with one label, and the indented lines under them.
sealed class LineFilter(TextWriter inner, string label) : TextWriter
{
    private readonly StringBuilder line = new();
    private bool isKeeping;

    public override Encoding Encoding => inner.Encoding;

    public override void Write(char value)
    {
        if (value == '\r')
        {
            return;
        }

        if (value != '\n')
        {
            line.Append(value);
            return;
        }

        string text = line.ToString();
        line.Clear();
        isKeeping = text.StartsWith(label) || (isKeeping && text.StartsWith(' '));
        if (isKeeping)
        {
            inner.Write(text + "\n");
            inner.Flush();
        }
    }
}
