// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Three clients use one surl-mcp server, each from a local port of its own; one sends a malformed
// request. The agent sifts get_exchanges for the answer 400 and says which client sent it.
// Run: dotnet run find-the-misbehaving-client.cs -- <billing port> <search port> <reports port>
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

var portByClientName = new Dictionary<string, string> { ["billing"] = args[0], ["search"] = args[1], ["reports"] = args[2] };

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string helloUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

foreach ((string clientName, string port) in portByClientName)
{
    await RunClientAsync(clientName, port);
}

bool hasEveryExchangeEnded = await WaitForEveryExchangeToEndAsync();
if (!hasEveryExchangeEnded)
{
    Console.WriteLine("the exchanges did not end within 10 s");
    return 1;
}

CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
List<JsonElement> exchanges = recorded.StructuredContent!.Value
    .GetProperty("exchanges")
    .EnumerateArray()
    .ToList();
IEnumerable<string> clientAddresses = exchanges
    .Select(exchange => exchange.GetProperty("client").GetString()!.Split(':')[0])
    .Distinct();
Console.WriteLine($"exchanges: {exchanges.Count}, clients: {string.Join(" ", clientAddresses)}");

foreach (JsonElement exchange in exchanges)
{
    PrintMalformedRequests(exchange);
}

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

// The clients: one curl tool call each, from its own local port. Search's second request has a
// header whose name has a space in it.
async Task RunClientAsync(string clientName, string port)
{
    bool isMisbehavingClient = clientName == "search";
    string[] curlArguments = isMisbehavingClient
        ?
        [
            "-s", "--max-time", "30", "--local-port", port, "-w", "%{http_code} ", "--create-dirs", "-o", "out/a.txt", helloUrl,
            "--next", "-s", "--max-time", "30", "--local-port", port, "-w", "%{http_code} ", "-H", "X-Request ID: 7", "-o", "out/b.txt", helloUrl,
        ]
        :
        [
            "-s", "--max-time", "30", "--local-port", port, "-w", "%{http_code} ", "--create-dirs", "-o", "out/a.txt", helloUrl,
            "-o", "out/b.txt", helloUrl,
        ];
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = ran.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string statusCodes = answer.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
    Console.WriteLine($"{clientName}: exitCode {exitCode}, {statusCodes}");
}

// The record: wait (at most 10 s) until every exchange that started has ended, then read it.
async Task<bool> WaitForEveryExchangeToEndAsync()
{
    Stopwatch waited = Stopwatch.StartNew();
    while (await CountEventsAsync("exchange_ended") < await CountEventsAsync("exchange_started"))
    {
        if (waited.Elapsed > TimeSpan.FromSeconds(10))
        {
            return false;
        }

        await Task.Delay(100);
    }

    return true;
}

async Task<int> CountEventsAsync(string kind)
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { kind },
    });
    return events.StructuredContent!.Value.GetProperty("events").GetArrayLength();
}

// Each exchange's chunks in the order they crossed: remember the last request head received, and
// when an answer of 400 goes out, that request is the malformed one.
void PrintMalformedRequests(JsonElement exchange)
{
    string clientEndpoint = exchange.GetProperty("client").GetString()!;
    string lastRequest = "";
    foreach (JsonElement chunk in exchange.GetProperty("chunks").EnumerateArray())
    {
        string direction = chunk.GetProperty("direction").GetString()!;
        string data = chunk.GetProperty("data").GetString()!;
        bool isRequestHead = direction == "received" && data.StartsWith("GET ", StringComparison.Ordinal);
        bool isBadRequestAnswer = direction == "sent" && data.StartsWith("HTTP/1.1 400 ", StringComparison.Ordinal);

        if (isRequestHead)
        {
            lastRequest = data;
            continue;
        }

        if (isBadRequestAnswer)
        {
            PrintBadRequest(exchange, clientEndpoint, lastRequest);
        }
    }
}

void PrintBadRequest(JsonElement exchange, string clientEndpoint, string request)
{
    string clientName = portByClientName
        .FirstOrDefault(entry => clientEndpoint.EndsWith(":" + entry.Value, StringComparison.Ordinal))
        .Key ?? "an unknown client";
    Console.WriteLine($"answered 400: exchange {exchange.GetProperty("exchange_id")}, from {clientEndpoint}, the {clientName} client");

    IEnumerable<string> headLines = request
        .Split("\r\n")
        .TakeWhile(line => line.Length > 0);
    foreach (string line in headLines)
    {
        Console.WriteLine($"  {line}");
    }
}
