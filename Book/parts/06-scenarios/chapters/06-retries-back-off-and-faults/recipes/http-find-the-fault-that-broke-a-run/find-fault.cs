// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent sets four fault rules on a surl-mcp server, runs a client that fails, and matches the
// faults the server applied to the exchanges that failed. Run: dotnet run find-fault.cs -- <part>
//   match   the run, then each failed request with the rule that broke it, if any (the default)
//   answers the run, then each exchange the server did not answer 2xx, with its faults
//   rules   the run, then each rule with how often it fired
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string part = args.Length > 0 ? args[0] : "match";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string>
    {
        ["index.html"] = "<p>shop</p>\n",
        ["orders.json"] = "[]\n",
        ["reports/q3.txt"] = "q3\n",
        ["export.csv"] = "id\n",
    },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string baseUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// The first transfer in curl-mcp pays a one-time set-up: make it, with room, before the run's -m 1.
await curl.CallToolAsync("transfer", new Dictionary<string, object?>
{
    ["url"] = baseUrl + "index.html",
    ["timeoutSeconds"] = 30,
});

// The rules a test set up: f1 503 on /orders.json, f2 holds /reports 3 s, f3 drops /export.csv,
// f4 answers /admin 500.
string[] faultRules =
[
    "error;scheme=http;reply=503;path=/orders.json",
    "delay;stage=command;ms=3000;path=/reports",
    "drop;stage=command;path=/export.csv",
    "error;scheme=http;reply=500;path=/admin",
];
foreach (string fault in faultRules)
{
    await surl.CallToolAsync("add_fault", new Dictionary<string, object?> { ["server_id"] = serverId, ["fault"] = fault });
}

// The run: one curl tool call per request, so one connection and one exchange each, every one
// bounded by -m 1. Four of the six fail.
string[] runPaths = ["index.html", "orders.json", "reports/q3.txt", "export.csv", "missing.txt", "index.html"];
var failedRequests = new List<(string Path, string Result)>();
foreach (string path in runPaths)
{
    string result = await RunRequestAsync(path);
    Console.WriteLine($"run /{path}: {result}");
    bool isSuccess = result.StartsWith('2') && result.EndsWith(" 0");
    if (!isSuccess)
    {
        failedRequests.Add(("/" + path, result));
    }
}

// The held request is still held when its client gives up; let the 3 s hold run out first.
await Task.Delay(TimeSpan.FromSeconds(3));

// The server's side: every exchange with its request line and the first line it sent back,
// and every fault_applied event with the exchange it acted on.
JsonElement exchanges = await CallSurlForListAsync("get_exchanges", "exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
JsonElement appliedFaults = await CallSurlForListAsync("get_events", "events", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["kinds"] = new[] { "fault_applied" },
});
JsonElement rules = await CallSurlForListAsync("list_faults", "faults", new Dictionary<string, object?> { ["server_id"] = serverId });

if (part == "rules")
{
    PrintHowOftenEachRuleFired();
    return 0;
}

if (part == "answers")
{
    PrintExchangesNotAnswered2xx();
    return 0;
}

PrintFailedRequestsWithTheirFaults();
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

// One request through the curl tool; the answer's last line is the status and curl's exit code.
async Task<string> RunRequestAsync(string path)
{
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-m", "1", "-o", "-", "-w", "\n%{http_code} %{exitcode}", baseUrl + path },
    });
    string standardOutput = ParseToolAnswer(ran).GetProperty("standardOutput").GetProperty("content").GetString()!;
    return standardOutput.Split('\n')[^1];
}

async Task<JsonElement> CallSurlForListAsync(string toolName, string listName, Dictionary<string, object?> arguments)
{
    CallToolResult result = await surl.CallToolAsync(toolName, arguments);
    return result.StructuredContent!.Value.GetProperty(listName);
}

void PrintHowOftenEachRuleFired()
{
    foreach (JsonElement rule in rules.EnumerateArray())
    {
        string ruleId = rule.GetProperty("fault_id").GetString()!;
        int timesFired = appliedFaults.EnumerateArray()
            .Count(faultEvent => faultEvent.GetProperty("rule_id").GetString() == ruleId);
        Console.WriteLine($"{ruleId} {rule.GetProperty("item").GetString()}: fired {timesFired}");
    }
}

// The server's side alone: each exchange it did not answer 2xx, and the faults applied to it.
void PrintExchangesNotAnswered2xx()
{
    foreach (JsonElement exchange in exchanges.EnumerateArray())
    {
        long exchangeId = ExchangeId(exchange);
        string sentLine = FirstLine(exchange, "sent");
        if (sentLine.StartsWith("HTTP/1.1 2"))
        {
            continue;
        }

        string sentShown = sentLine == "" ? "nothing sent" : sentLine;
        string requestLine = FirstLine(exchange, "received");
        Console.WriteLine($"exchange {exchangeId}: {requestLine} -> {sentShown}: {DescribeFaultsApplied(exchangeId)}");
    }
}

// Each failed request of the run, matched to its exchange by request line (one exchange per
// call, in order), with what the server sent and the faults it applied there.
void PrintFailedRequestsWithTheirFaults()
{
    var matchedExchangeIds = new HashSet<long>();
    foreach ((string path, string result) in failedRequests)
    {
        JsonElement exchange = exchanges.EnumerateArray()
            .First(candidate => !matchedExchangeIds.Contains(ExchangeId(candidate))
                && FirstLine(candidate, "received") == $"GET {path} HTTP/1.1");
        long exchangeId = ExchangeId(exchange);
        matchedExchangeIds.Add(exchangeId);
        string sentLine = FirstLine(exchange, "sent");
        string sentShown = sentLine == "" ? "nothing" : sentLine;
        Console.WriteLine($"{path} ({result}): exchange {exchangeId}, sent {sentShown}: {DescribeFaultsApplied(exchangeId)}");
    }
}

// The faults applied to one exchange, or a note that there were none.
string DescribeFaultsApplied(long exchangeId)
{
    List<string> faults = appliedFaults.EnumerateArray()
        .Where(faultEvent => IsOnExchange(faultEvent, exchangeId))
        .Select(faultEvent => $"{faultEvent.GetProperty("rule_id").GetString()} {faultEvent.GetProperty("fault_kind").GetString()}")
        .ToList();
    if (faults.Count == 0)
    {
        return "no fault, the server's own answer";
    }

    return string.Join(", ", faults);
}

static bool IsOnExchange(JsonElement faultEvent, long exchangeId) =>
    faultEvent.TryGetProperty("exchange_id", out JsonElement eventExchangeId)
    && eventExchangeId.ValueKind is JsonValueKind.Number
    && eventExchangeId.GetInt64() == exchangeId;

static long ExchangeId(JsonElement exchange) => exchange.GetProperty("exchange_id").GetInt64();

// The first line of what one side of an exchange carried, or "" if nothing.
static string FirstLine(JsonElement exchange, string direction)
{
    IEnumerable<string?> chunkData = exchange.GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == direction)
        .Select(chunk => chunk.GetProperty("data").GetString());
    return string.Concat(chunkData).Split("\r\n")[0];
}

// curl-mcp answers in text, as JSON.
static JsonElement ParseToolAnswer(CallToolResult result) =>
    JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;
