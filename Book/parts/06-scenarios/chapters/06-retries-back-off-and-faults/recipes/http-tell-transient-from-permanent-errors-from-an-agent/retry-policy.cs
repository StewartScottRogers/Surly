// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent makes a surl-mcp server fail four paths in four ways, fetches each through curl-mcp
// under a retry policy, and counts what the server saw. Run: dotnet run retry-policy.cs -- <case>
//   curl      the curl tool with -f --retry 2 --retry-delay 1 (the default)
//   all       the same with --retry-all-errors
//   transfer  transfer in a loop, with the agent's own policy: retry 408, 429, 500, 502, 503, 504
// A second argument, such as "retries", prints only the lines that start with it.
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "curl";

// A second argument, a label, prints only that label's lines, so each case checks one claim.
if (args.Length > 1)
{
    Console.SetOut(new LineFilter(Console.Out, args[1]));
}

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// A server with three files in memory and three rules: /report.txt busy (503) for one request,
// /broken.txt always 500, /locked.txt always 403. /missing.txt is not there, a plain 404.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string>
    {
        ["report.txt"] = "report ready\n",
        ["broken.txt"] = "never served\n",
        ["locked.txt"] = "never served\n",
    },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string baseUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

string[] faultRules =
[
    "error;scheme=http;reply=503;path=/report.txt;times=1",
    "error;scheme=http;reply=500;path=/broken.txt",
    "error;scheme=http;reply=403;path=/locked.txt",
];
foreach (string faultRule in faultRules)
{
    string faultId = await AddFaultAsync(faultRule);
    Console.Write($"{faultId} ");
}

Console.WriteLine("added");

string[] paths = ["report.txt", "missing.txt", "locked.txt", "broken.txt"];
int[] transientStatuses = [408, 429, 500, 502, 503, 504];
foreach (string path in paths)
{
    if (scenario == "transfer")
    {
        await FetchWithTransferAsync(path);
        continue;
    }

    await FetchWithCurlToolAsync(path, shouldRetryAllErrors: scenario == "all");
}

// What the server saw: the requests for each path, from the bytes each client sent, and how
// often each rule answered, from its fault_applied events.
await WaitForExchangesToEndAsync();
string receivedText = await ReadReceivedTextAsync();
IEnumerable<string> requestCounts = paths.Select(path => $"{path} {CountRequests(receivedText, path)}");
Console.WriteLine($"requests: {string.Join(", ", requestCounts)}");

IEnumerable<string> ruleCounts = await CountFaultsAppliedByRuleAsync();
Console.WriteLine($"fault_applied: {string.Join(", ", ruleCounts)}");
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

async Task<string> AddFaultAsync(string faultRule)
{
    CallToolResult added = await surl.CallToolAsync("add_fault", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["fault"] = faultRule,
    });
    return added.StructuredContent!.Value.GetProperty("fault_id").GetString()!;
}

// transfer makes one attempt per call and an error status is an answer, not a tool error:
// the agent reads statusCode and decides, one second apart, at most two retries.
async Task FetchWithTransferAsync(string path)
{
    (int status, int retries) = await TransferWithRetriesAsync(path, maxRetries: 2);
    Console.WriteLine($"transfer {path}: {status}, retries {retries}");
}

async Task<(int Status, int Retries)> TransferWithRetriesAsync(string path, int maxRetries)
{
    for (int retries = 0; ; retries++)
    {
        CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
        {
            ["url"] = baseUrl + path,
        });
        int status = ParseTextAnswer(fetched).GetProperty("statusCode").GetInt32();
        bool isSuccess = status < 400;
        bool hasRetriesLeft = retries < maxRetries;
        bool isTransient = transientStatuses.Contains(status);
        if (isSuccess || !hasRetriesLeft || !isTransient)
        {
            return (status, retries);
        }

        await Task.Delay(TimeSpan.FromSeconds(1));
    }
}

// The curl tool runs a curl command line in-process; -w prints the last status and the retries.
async Task FetchWithCurlToolAsync(string path, bool shouldRetryAllErrors)
{
    List<string> curlArguments = ["-s", "-f", "--retry", "2", "--retry-delay", "1", "-o", "-", "-w", "%{http_code} %{num_retries}"];
    if (shouldRetryAllErrors)
    {
        curlArguments.Add("--retry-all-errors");
    }

    curlArguments.Add(baseUrl + path);
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments.ToArray(),
    });
    JsonElement curlRun = ParseTextAnswer(ran);
    string written = curlRun.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string statusAndRetries = written.Split('\n')[^1];
    Console.WriteLine($"curl {path}: exit {curlRun.GetProperty("exitCode")}, {statusAndRetries}");
}

// The server records an exchange's end a moment after its client is done: ask again until every
// exchange it started has ended, for at most 10 s, before reading what it recorded.
async Task WaitForExchangesToEndAsync()
{
    var waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        if (await HaveAllExchangesEndedAsync())
        {
            return;
        }

        await Task.Delay(100);
    }
}

async Task<bool> HaveAllExchangesEndedAsync()
{
    CallToolResult exchangeEvents = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_started", "exchange_ended" },
        ["max_events"] = 500,
    });
    JsonElement[] events = exchangeEvents.StructuredContent!.Value.GetProperty("events").EnumerateArray().ToArray();
    int startedCount = events.Count(e => e.GetProperty("kind").GetString() == "exchange_started");
    int endedCount = events.Length - startedCount;
    return startedCount == endedCount;
}

// Every chunk the clients sent, joined in order.
async Task<string> ReadReceivedTextAsync()
{
    CallToolResult exchanges = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
    });
    IEnumerable<string?> receivedChunks = exchanges.StructuredContent!.Value.GetProperty("exchanges").EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(chunk => chunk.GetProperty("data").GetString());
    return string.Concat(receivedChunks);
}

async Task<IEnumerable<string>> CountFaultsAppliedByRuleAsync()
{
    CallToolResult faultEvents = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
    });
    return faultEvents.StructuredContent!.Value.GetProperty("events").EnumerateArray()
        .GroupBy(faultEvent => faultEvent.GetProperty("rule_id").GetString())
        .Select(rule => $"{rule.Key} {rule.Count()}");
}

static int CountRequests(string receivedText, string path) =>
    receivedText.Split($"GET /{path} HTTP/1.1").Length - 1;

// curl-mcp answers in text, as JSON.
static JsonElement ParseTextAnswer(CallToolResult result) =>
    JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;

// Shows only the lines that start with one label, and the indented lines under them.
sealed class LineFilter(TextWriter inner, string label) : TextWriter
{
    private readonly StringBuilder pendingLine = new();
    private bool isKeepingLines;

    public override Encoding Encoding => inner.Encoding;

    public override void Write(char value)
    {
        if (value is '\r')
        {
            return;
        }

        if (value is not '\n')
        {
            pendingLine.Append(value);
            return;
        }

        string text = pendingLine.ToString();
        pendingLine.Clear();
        bool isIndentedUnderKeptLine = isKeepingLines && text.StartsWith(' ');
        isKeepingLines = text.StartsWith(label) || isIndentedUnderKeptLine;
        if (isKeepingLines)
        {
            inner.Write(text + "\n");
            inner.Flush();
        }
    }
}
