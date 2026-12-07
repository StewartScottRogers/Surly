// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent follows a surl-mcp server's events a page at a time, keeping the sequence number of the
// last event it has seen and asking only for what came after it. Run: dotnet run program.cs -- <case>
//   solution   three requests, then the events read in pages of four from the first
//   after      a fourth request, then only the events after the last one seen
//   quiet      nothing new: an empty page, and a wait that times out
//   wait       a wait for what comes after the last event seen, sent before the request
//   kinds      a filter on kind together with the cursor
//   one-at-a-time  pages of one event
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

WatchedServer server = await StartWatchedServerAsync(surl, curl);

// Three clients, one after the other. Each one's exchange has ended in the record before the next starts.
for (int requestNumber = 1; requestNumber <= 3; requestNumber++)
{
    await RequestAsync(server, requestNumber);
}

if (scenario == "solution")
{
    await ReadInPagesOfFourAsync(server);
    return 0;
}

// The other cases start from a cursor at the end of the three requests.
long lastSeen = await LastSequenceAsync(server);

switch (scenario)
{
    case "after":
        await ShowEventsAfterAFourthRequestAsync(server, lastSeen);
        break;
    case "quiet":
        await ShowNothingNewAsync(server, lastSeen);
        break;
    case "kinds":
        await ShowKindFilterWithCursorAsync(server);
        break;
    case "one-at-a-time":
        await ReadInPagesOfOneAsync(server);
        break;
    case "wait":
        await WaitBeforeTheRequestAsync(server, lastSeen);
        break;
}

return 0;

static async Task<McpClient> StartHostAsync(string command, string rootVariable, string rootFolder)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

static async Task<WatchedServer> StartWatchedServerAsync(McpClient surl, McpClient curl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    JsonElement answer = started.StructuredContent!.Value;
    string serverId = answer.GetProperty("server_id").GetString()!;
    string serverUrl = answer.GetProperty("bound_urls")[0].GetString()!;
    return new WatchedServer(surl, curl, serverId, serverUrl);
}

static async Task ReadInPagesOfFourAsync(WatchedServer server)
{
    // The agent's cursor: the sequence number of the last event it has seen, 0 before the first.
    long lastSeen = 0;
    List<long> seen = [];
    bool hasMore = true;
    for (int page = 1; hasMore; page++)
    {
        JsonElement answer = await GetEventsAsync(server, new() { ["after_sequence"] = lastSeen, ["max_events"] = 4 });
        JsonElement[] events = answer.GetProperty("events").EnumerateArray().ToArray();
        JsonElement hasMoreAnswer = answer.GetProperty("has_more");
        Console.WriteLine($"page {page}: {Letters(events)}, has_more {hasMoreAnswer.GetRawText()}");
        seen.AddRange(events.Select(Sequence));
        lastSeen = seen[^1];
        hasMore = hasMoreAnswer.GetBoolean();
    }

    // The pages together are the whole record, once each and in order.
    JsonElement wholeRecord = await GetEventsAsync(server, new() { ["after_sequence"] = 0 });
    List<long> whole = wholeRecord
        .GetProperty("events")
        .EnumerateArray()
        .Select(Sequence)
        .ToList();
    bool isWholeRecord = seen.SequenceEqual(whole);
    bool hasNoRepeats = seen.Distinct().Count() == seen.Count;
    bool isInOrder = seen.SequenceEqual(seen.Order());
    bool isWholeRecordInOrder = isWholeRecord && hasNoRepeats && isInOrder;
    Console.WriteLine($"pages together are the whole record, in order, no repeats: {isWholeRecordInOrder}");
}

static async Task<long> LastSequenceAsync(WatchedServer server)
{
    JsonElement answer = await GetEventsAsync(server, new());
    return answer
        .GetProperty("events")
        .EnumerateArray()
        .Max(Sequence);
}

static async Task ShowEventsAfterAFourthRequestAsync(WatchedServer server, long lastSeen)
{
    await RequestAsync(server, 4);
    JsonElement answer = await GetEventsAsync(server, new() { ["after_sequence"] = lastSeen });
    JsonElement[] events = answer.GetProperty("events").EnumerateArray().ToArray();
    Console.WriteLine($"after the last event seen: {Letters(events)}, has_more {answer.GetProperty("has_more").GetRawText()}");
    bool areAllAfterIt = events.All(e => Sequence(e) > lastSeen);
    Console.WriteLine($"all after it: {areAllAfterIt}");
}

static async Task ShowNothingNewAsync(WatchedServer server, long lastSeen)
{
    JsonElement answer = await GetEventsAsync(server, new() { ["after_sequence"] = lastSeen });
    int eventCount = answer.GetProperty("events").GetArrayLength();
    Console.WriteLine($"after the last event seen: {eventCount} events, has_more {answer.GetProperty("has_more").GetRawText()}");
    CallToolResult result = await server.Surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = server.ServerId,
        ["after_sequence"] = lastSeen,
        ["timeout_ms"] = 300,
    });
    JsonElement waited = result.StructuredContent!.Value;
    Console.WriteLine($"wait_for_event after it: timed_out {waited.GetProperty("timed_out").GetRawText()}");
}

// The cursor and the filter work together: only the kinds asked for, only after the cursor.
static async Task ShowKindFilterWithCursorAsync(WatchedServer server)
{
    JsonElement[] allEnded = await EndedExchangesAfterAsync(server, 0);
    Console.WriteLine($"exchange_ended from the start: {Letters(allEnded)}");
    JsonElement[] restEnded = await EndedExchangesAfterAsync(server, Sequence(allEnded[0]));
    Console.WriteLine($"exchange_ended after the first of them: {Letters(restEnded)}");
}

static async Task<JsonElement[]> EndedExchangesAfterAsync(WatchedServer server, long afterSequence)
{
    JsonElement answer = await GetEventsAsync(server, new()
    {
        ["after_sequence"] = afterSequence,
        ["kinds"] = new[] { "exchange_ended" },
    });
    return answer.GetProperty("events").EnumerateArray().ToArray();
}

// A page of one event: six calls, each with a more to come but the last.
static async Task ReadInPagesOfOneAsync(WatchedServer server)
{
    long cursor = 0;
    List<bool> hasMoreByPage = [];
    while (true)
    {
        JsonElement answer = await GetEventsAsync(server, new() { ["after_sequence"] = cursor, ["max_events"] = 1 });
        JsonElement[] events = answer.GetProperty("events").EnumerateArray().ToArray();
        if (events.Length == 0)
        {
            break;
        }

        cursor = Sequence(events[0]);
        hasMoreByPage.Add(answer.GetProperty("has_more").GetBoolean());
    }

    int pagesWithMore = hasMoreByPage.Count(hasMore => hasMore);
    bool isLastPageFinal = !hasMoreByPage[^1];
    Console.WriteLine($"pages of one event: {hasMoreByPage.Count}, has_more true on {pagesWithMore} of them, false on the last: {isLastPageFinal}");
}

// The wait is sent first; the fourth request makes the event it answers.
static async Task WaitBeforeTheRequestAsync(WatchedServer server, long lastSeen)
{
    Task<CallToolResult> waiting = server.Surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = server.ServerId,
        ["after_sequence"] = lastSeen,
        ["timeout_ms"] = 10000,
    }).AsTask();
    await RequestAsync(server, 4);
    CallToolResult result = await waiting;
    JsonElement arrived = result.StructuredContent!.Value.GetProperty("event");
    bool isAfterLastSeen = Sequence(arrived) > lastSeen;
    Console.WriteLine($"wait_for_event: {arrived.GetProperty("kind").GetString()}, after the last event seen: {isAfterLastSeen}");
}

// One request through curl-mcp, then wait, with a bound, until the record holds that many ended exchanges.
static async Task RequestAsync(WatchedServer server, int requestNumber)
{
    await server.Curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = server.Url + "hello.txt" });
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (DateTime.UtcNow < deadline)
    {
        JsonElement answer = await GetEventsAsync(server, new() { ["kinds"] = new[] { "exchange_ended" } });
        int endedCount = answer.GetProperty("events").GetArrayLength();
        if (endedCount >= requestNumber)
        {
            return;
        }

        await Task.Delay(100);
    }
}

// get_events answers the events kept, oldest first, from after_sequence, at most max_events of them.
static async Task<JsonElement> GetEventsAsync(WatchedServer server, Dictionary<string, object?> filters)
{
    filters["server_id"] = server.ServerId;
    CallToolResult result = await server.Surl.CallToolAsync("get_events", filters);
    return result.StructuredContent!.Value;
}

static long Sequence(JsonElement serverEvent) => serverEvent.GetProperty("sequence").GetInt64();

// Each event's kind as one letter: S for an exchange started, E for one ended.
static string Letters(IEnumerable<JsonElement> events)
{
    IEnumerable<string> letters = events.Select(KindLetter);
    return string.Join(" ", letters);
}

static string KindLetter(JsonElement serverEvent)
{
    bool isStarted = serverEvent.GetProperty("kind").GetString() == "exchange_started";
    return isStarted ? "S" : "E";
}

record WatchedServer(McpClient Surl, McpClient Curl, string ServerId, string Url);
