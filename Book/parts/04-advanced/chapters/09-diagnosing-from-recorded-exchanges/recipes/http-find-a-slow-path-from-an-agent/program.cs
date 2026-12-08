// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test run fetches three paths, one of them slow; the agent then reads what the server recorded and
// says which path took longest. Run: dotnet run program.cs [-- <case>]
//   one-each        the test fetches each path with its own transfer call (the default)
//   one-connection  the test fetches all three with one curl call, over one kept-alive connection
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "one-each";
bool shouldShareOneConnection = scenario == "one-connection";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The server under test: /reports/weekly.csv is held 1.5 s before every answer.
var files = new Dictionary<string, string>
{
    ["index.html"] = "<p>reports</p>\n",
    ["reports/daily.csv"] = "day,total\nmon,3\n",
    ["reports/weekly.csv"] = "week,total\n47,21\n",
};
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--fault", "delay;stage=command;path=/reports/weekly.csv;ms=1500" },
    ["files"] = files,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string httpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

await WarmUpTheTransferEngineAsync();
await RunTheTestsAsync();

// The agent's part, from what the server recorded.
JsonElement events = await WaitForEveryExchangeToEndAsync();
Dictionary<int, DateTimeOffset> startTimeByExchange = TimesOf(events, "exchange_started");
Dictionary<int, DateTimeOffset> endTimeByExchange = TimesOf(events, "exchange_ended");
List<string> heldRequests = HeldRequestsIn(events);
List<TimedExchange> timedExchanges = await TimeEachExchangeAsync();

foreach (TimedExchange timed in timedExchanges)
{
    Console.WriteLine($"exchange {timed.ExchangeId}: {timed.Requests}: {DescribeDuration(timed.Duration)}");
}

TimedExchange slowest = timedExchanges.MaxBy(timed => timed.Duration)!;
Console.WriteLine($"slowest: {slowest.Requests}");
Console.WriteLine($"held by a fault: {string.Join(", ", heldRequests)}");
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

// The first transfer curl-mcp makes sets its engine up: make it against a server of its own,
// so the setup stays out of the recorded run.
async Task WarmUpTheTransferEngineAsync()
{
    CallToolResult spareStarted = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["ready.txt"] = "ready\n" },
    });
    string spareUrl = spareStarted.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
    await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = spareUrl + "ready.txt", ["timeoutSeconds"] = 10 });
}

// The test run. Every call is bounded at 10 s.
async Task RunTheTestsAsync()
{
    string[] paths = ["index.html", "reports/weekly.csv", "reports/daily.csv"];
    if (shouldShareOneConnection)
    {
        var curlArguments = new List<string> { "-s", "--max-time", "10" };
        foreach (string path in paths)
        {
            curlArguments.AddRange(["-o", "got/" + path, "--create-dirs", httpUrl + path]);
        }

        await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
        return;
    }

    foreach (string path in paths)
    {
        await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = httpUrl + path, ["timeoutSeconds"] = 10 });
    }
}

// get_events: when each exchange (for HTTP, a connection) started and ended.
// An exchange ends once the server sees its connection close, a moment after the client is done:
// ask again until every started exchange has ended, 5 s at most.
async Task<JsonElement> WaitForEveryExchangeToEndAsync()
{
    JsonElement latestEvents = default;
    for (int attempt = 0; attempt < 50; attempt++)
    {
        latestEvents = await GetTimingEventsAsync();
        if (OpenExchangeCount(latestEvents) == 0)
        {
            break;
        }

        await Task.Delay(100);
    }

    return latestEvents;
}

async Task<JsonElement> GetTimingEventsAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_started", "exchange_ended", "fault_applied" },
    });
    return result.StructuredContent!.Value.GetProperty("events").Clone();
}

static int OpenExchangeCount(JsonElement events)
{
    int startedCount = events.EnumerateArray().Count(e => KindOf(e) == "exchange_started");
    int endedCount = events.EnumerateArray().Count(e => KindOf(e) == "exchange_ended");
    return startedCount - endedCount;
}

static Dictionary<int, DateTimeOffset> TimesOf(JsonElement events, string kind)
{
    var timeByExchange = new Dictionary<int, DateTimeOffset>();
    IEnumerable<JsonElement> eventsOfKind = events
        .EnumerateArray()
        .Where(e => KindOf(e) == kind);
    foreach (JsonElement e in eventsOfKind)
    {
        timeByExchange[ExchangeIdOf(e)] = e.GetProperty("at").GetDateTimeOffset();
    }

    return timeByExchange;
}

static List<string> HeldRequestsIn(JsonElement events)
{
    return events
        .EnumerateArray()
        .Where(e => KindOf(e) == "fault_applied")
        .Select(e => $"{e.GetProperty("target")} (exchange {ExchangeIdOf(e)})")
        .ToList();
}

// get_exchanges: what each exchange carried; every request line a client sent starts a received chunk.
async Task<List<TimedExchange>> TimeEachExchangeAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    JsonElement exchanges = result.StructuredContent!.Value.GetProperty("exchanges");

    var timedExchanges = new List<TimedExchange>();
    foreach (JsonElement exchange in exchanges.EnumerateArray())
    {
        int exchangeId = ExchangeIdOf(exchange);
        bool hasStarted = startTimeByExchange.TryGetValue(exchangeId, out DateTimeOffset startedAt);
        bool hasEnded = endTimeByExchange.TryGetValue(exchangeId, out DateTimeOffset endedAt);
        if (!hasStarted || !hasEnded)
        {
            continue;
        }

        string requests = string.Join(", ", RequestsIn(exchange));
        timedExchanges.Add(new TimedExchange(exchangeId, requests, endedAt - startedAt));
    }

    return timedExchanges;
}

// Each request line, without its " HTTP/1.1" version, is the method and the path.
static IEnumerable<string> RequestsIn(JsonElement exchange)
{
    return exchange.GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Where(chunk => chunk.GetProperty("encoding").GetString() == "text")
        .Select(chunk => chunk.GetProperty("data").GetString()!.Split("\r\n")[0])
        .Where(line => line.EndsWith(" HTTP/1.1"))
        .Select(line => line[..^" HTTP/1.1".Length]);
}

// A duration in the bands the recipe's cases check, so the output does not depend on the machine's speed.
static string DescribeDuration(TimeSpan duration) => duration.TotalSeconds switch
{
    < 1 => "under 1 s",
    >= 1.5 and < 4 => "1.5 to 4 s",
    var seconds => $"{seconds:F1} s",
};

static string KindOf(JsonElement element) => element.GetProperty("kind").GetString()!;

static int ExchangeIdOf(JsonElement element) => element.GetProperty("exchange_id").GetInt32();

// One exchange, the requests it carried, and how long it lasted from start to end.
record TimedExchange(int ExchangeId, string Requests, TimeSpan Duration);
