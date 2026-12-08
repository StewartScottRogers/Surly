// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A client run fails in places while fault rules are set. Before blaming the client, the agent
// matches every failed exchange against surl-mcp's fault_applied events.
// Run: dotnet run bug-or-fault.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["report.txt"] = "report\n", ["status.txt"] = "ok\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string httpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// The fault rules the test set: the first request for /report.txt gets 503, and the first
// connection that asks for /status.txt is dropped without an answer.
string[] faultRules = ["error;scheme=http;path=/report.txt;reply=503;times=1", "drop;stage=command;path=/status.txt;times=1"];
foreach (string faultRule in faultRules)
{
    CallToolResult added = await surl.CallToolAsync("add_fault", new Dictionary<string, object?> { ["server_id"] = serverId, ["fault"] = faultRule });
    Console.WriteLine($"add_fault: {added.StructuredContent!.Value.GetProperty("fault_id")}");
}

// The client run: one curl tool call per request, so one exchange per request. One path has a typo.
string[] requestedPaths = ["report.txt", "report.txt", "status.txt", "reports.txt", "status.txt"];
foreach (string path in requestedPaths)
{
    await FetchAsTheClientAsync(path);
}

bool hasRecordEnded = await WaitForEveryExchangeToEndAsync();
if (!hasRecordEnded)
{
    Console.WriteLine("the exchanges did not end within 10 s");
    return 1;
}

// The fault events, by the exchange each acted on.
List<JsonElement> faultEvents = await EventsOfAsync("fault_applied");
Dictionary<long, JsonElement> faultEventByExchangeId = faultEvents.ToDictionary(faultEvent => faultEvent.GetProperty("exchange_id").GetInt64());

await JudgeEveryFailedExchangeAsync();
await PrintRemainingFaultsAsync();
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

async Task FetchAsTheClientAsync(string path)
{
    string[] curlArguments = ["-s", "--max-time", "30", "-o", "out.txt", "-w", "%{http_code}", httpUrl + path];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    string statusCode = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    Console.WriteLine($"client: /{path} {statusCode}, exitCode {exitCode}");
}

// Wait, at most 10 s, until every exchange that started has ended, so the record is whole.
async Task<bool> WaitForEveryExchangeToEndAsync()
{
    Stopwatch clock = Stopwatch.StartNew();
    while ((await EventsOfAsync("exchange_ended")).Count < (await EventsOfAsync("exchange_started")).Count)
    {
        if (clock.Elapsed > TimeSpan.FromSeconds(10))
        {
            return false;
        }

        await Task.Delay(100);
    }

    return true;
}

async Task<List<JsonElement>> EventsOfAsync(string kind)
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?> { ["server_id"] = serverId, ["kinds"] = new[] { kind } });
    return events.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .ToList();
}

// Every exchange: its request, its answer (or none), and whether a fault rule acted on it.
async Task JudgeEveryFailedExchangeAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    JsonElement exchanges = recorded.StructuredContent!.Value.GetProperty("exchanges");
    foreach (JsonElement exchange in exchanges.EnumerateArray())
    {
        long exchangeId = exchange.GetProperty("exchange_id").GetInt64();
        List<JsonElement> chunks = exchange.GetProperty("chunks")
            .EnumerateArray()
            .ToList();
        string requestLine = RequestLineOf(chunks);
        string answer = AnswerStatusOf(chunks);
        bool didSucceed = answer == "200";
        if (didSucceed)
        {
            continue;
        }

        Console.WriteLine($"exchange {exchangeId}: {requestLine} -> {answer}; {VerdictOn(exchangeId)}");
    }
}

static string RequestLineOf(List<JsonElement> chunks)
{
    JsonElement requestHead = chunks.First(chunk => chunk.GetProperty("direction").GetString() == "received");
    return requestHead.GetProperty("data").GetString()!.Split("\r\n")[0];
}

static string AnswerStatusOf(List<JsonElement> chunks)
{
    JsonElement answerHead = chunks.FirstOrDefault(chunk => chunk.GetProperty("direction").GetString() == "sent");
    bool hasAnswer = answerHead.ValueKind != JsonValueKind.Undefined;
    if (!hasAnswer)
    {
        return "no answer";
    }

    return answerHead.GetProperty("data").GetString()!.Split(' ')[1];
}

string VerdictOn(long exchangeId)
{
    bool wasFaultApplied = faultEventByExchangeId.TryGetValue(exchangeId, out JsonElement faultEvent);
    if (!wasFaultApplied)
    {
        return "no fault rule acted on it: look at the client";
    }

    return $"fault rule {faultEvent.GetProperty("rule_id")} ({faultEvent.GetProperty("fault_kind")}) acted on it: not the client";
}

// The rules are spent: each had times=1 and acted once.
async Task PrintRemainingFaultsAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_faults", new Dictionary<string, object?> { ["server_id"] = serverId });
    IEnumerable<string> remainingByFault = listed.StructuredContent!.Value
        .GetProperty("faults")
        .EnumerateArray()
        .Select(fault => $"{fault.GetProperty("fault_id")}={fault.GetProperty("remaining")}");
    Console.WriteLine($"list_faults remaining: {string.Join(" ", remainingByFault)}");
}
