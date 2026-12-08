// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Three clients share one surl-mcp test server, each given its own listen URL, and run their requests in turns
// through curl-mcp's curl tool. One of them sends malformed requests. The agent reads the record, groups the
// exchanges by the endpoint they arrived on, and names the client whose requests the server could not read.
// Run: dotnet run find-the-client.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string here = Directory.GetCurrentDirectory();
await using McpClient surl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "surl-mcp", Command = "surl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["SURL_MCP_ROOT"] = here },
}));
await using McpClient curl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "curl-mcp", Command = "curl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["CURL_MCP_ROOT"] = here },
}));

// One server, one store, three endpoints: each client is configured with its own.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0", "http://127.0.0.1:0", "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["invoices.csv"] = "id,total\n1,42\n", ["index.csv"] = "term,hits\na,3\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string[] endpoints = startedServer.GetProperty("bound_urls")
    .EnumerateArray()
    .Select(url => url.GetString()!)
    .ToArray();
string[] clientNames = ["billing", "search", "reports"];

// Their runs, in turns; each request is one curl call, so one connection and one exchange.
string[][][] runs =
[
    [["invoices.csv"], ["missing.csv"], ["invoices.csv"]],
    [["index.csv"], ["-H", "X-Request ID: 7", "index.csv?q=a"], ["-H", "X-Request ID: 8", "index.csv?q=b"], ["index.csv"]],
    [["invoices.csv"], ["index.csv"], ["invoices.csv"]],
];
Dictionary<string, List<int>> exitCodesByClient = await RunInTurnsAsync();
IEnumerable<string> exitSummaries = clientNames
    .Select(name => $"{name} {string.Join(" ", exitCodesByClient[name])}");
Console.WriteLine($"curl exits: {string.Join("; ", exitSummaries)}");

await WaitForEveryExchangeToEndAsync();

// Every exchange, grouped by the endpoint it arrived on.
CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId, ["max_exchanges"] = 100 });
List<JsonElement> exchanges = recorded.StructuredContent!.Value.GetProperty("exchanges").EnumerateArray().ToList();
foreach (IGrouping<string, JsonElement> endpointGroup in exchanges.GroupBy(ListenUrlOf))
{
    string clientName = ClientAt(endpointGroup.Key);
    IEnumerable<string> statusCounts = endpointGroup
        .Select(StatusOf)
        .GroupBy(status => status)
        .OrderBy(statusGroup => statusGroup.Key)
        .Select(statusGroup => $"{statusGroup.Key} x{statusGroup.Count()}");
    Console.WriteLine($"{endpointGroup.Key} ({clientName}): {endpointGroup.Count()} requests, {string.Join(", ", statusCounts)}");
}

// A 400 means the server could not read the request as HTTP; a 404 is a well-formed request for a missing path.
List<JsonElement> badExchanges = exchanges
    .Where(exchange => StatusOf(exchange) == "400")
    .ToList();
foreach (IGrouping<string, JsonElement> endpointGroup in badExchanges.GroupBy(ListenUrlOf))
{
    string clientName = ClientAt(endpointGroup.Key);
    Console.WriteLine($"bad requests: {endpointGroup.Count()}, all from {clientName}");
    foreach (JsonElement exchange in endpointGroup)
    {
        string[] requestHead = Text(exchange, "received").Split("\r\n\r\n")[0].Split("\r\n");
        IEnumerable<string> malformedHeaders = requestHead[1..].Where(line => !HasPlainHeaderName(line));
        Console.WriteLine($"  {requestHead[0]}, with {string.Join(", ", malformedHeaders)}");
    }
}

// The same answer from one endpoint alone, and why the client address could not have given it.
string searchEndpoint = endpoints[1];
CallToolResult searchRecorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId, ["listen_url"] = searchEndpoint });
List<JsonElement> searchExchanges = searchRecorded.StructuredContent!.Value.GetProperty("exchanges").EnumerateArray().ToList();
int searchBadCount = searchExchanges.Count(exchange => StatusOf(exchange) == "400");
Console.WriteLine($"listen_url {searchEndpoint}: {searchExchanges.Count} exchanges, {searchBadCount} answered 400");
int distinctAddressCount = searchExchanges
    .Select(exchange => exchange.GetProperty("client").GetString())
    .Distinct()
    .Count();
bool isEveryAddressLocal = searchExchanges.All(exchange => exchange.GetProperty("client").GetString()!.StartsWith("127.0.0.1:"));
Console.WriteLine($"client addresses of search's {searchExchanges.Count} connections: {distinctAddressCount} different, all 127.0.0.1: {isEveryAddressLocal}");
return 0;

async Task<Dictionary<string, List<int>>> RunInTurnsAsync()
{
    Dictionary<string, List<int>> exitCodes = clientNames.ToDictionary(name => name, _ => new List<int>());
    IEnumerable<(int Turn, int Client)> requestsInTurnOrder = Enumerable
        .Range(0, 4)
        .SelectMany(turn => Enumerable.Range(0, 3).Select(client => (Turn: turn, Client: client)))
        .Where(request => request.Turn < runs[request.Client].Length);
    foreach ((int turn, int client) in requestsInTurnOrder)
    {
        int exitCode = await SendRequestAsync(endpoints[client], runs[client][turn]);
        exitCodes[clientNames[client]].Add(exitCode);
    }

    return exitCodes;
}

// A request is its curl options followed by the path, which goes on the client's own endpoint.
async Task<int> SendRequestAsync(string endpoint, string[] request)
{
    string[] arguments = ["-s", "-m", "10", "-o", "out.txt", .. request[..^1], endpoint + request[^1]];
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = arguments });
    JsonElement curlAnswer = JsonDocument.Parse(ran.Content.OfType<TextContentBlock>().Single().Text).RootElement;
    return curlAnswer.GetProperty("exitCode").GetInt32();
}

// The record is whole once every exchange that started has ended: poll for that, at most 10 s.
async Task WaitForEveryExchangeToEndAsync()
{
    for (int attempt = 0; attempt < 50; attempt++)
    {
        CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
        {
            ["server_id"] = serverId, ["kinds"] = new[] { "exchange_started", "exchange_ended" }, ["max_events"] = 500,
        });
        List<JsonElement> allEvents = events.StructuredContent!.Value.GetProperty("events").EnumerateArray().ToList();
        int endedCount = allEvents.Count(serverEvent => serverEvent.GetProperty("kind").GetString() == "exchange_ended");
        bool isRecordWhole = allEvents.Count == 2 * 10 && endedCount == 10;
        if (isRecordWhole)
        {
            return;
        }

        await Task.Delay(200);
    }
}

string ClientAt(string endpoint) => clientNames[Array.IndexOf(endpoints, endpoint)];

static string ListenUrlOf(JsonElement exchange) => exchange.GetProperty("listen_url").GetString()!;

static bool HasPlainHeaderName(string headerLine) =>
    headerLine.Split(':')[0].All(character => char.IsAsciiLetterOrDigit(character) || character == '-');

static string Text(JsonElement exchange, string direction)
{
    IEnumerable<string?> data = exchange.GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == direction)
        .Select(chunk => chunk.GetProperty("data").GetString());
    return string.Concat(data);
}

static string StatusOf(JsonElement exchange) => Text(exchange, "sent")[9..12];
