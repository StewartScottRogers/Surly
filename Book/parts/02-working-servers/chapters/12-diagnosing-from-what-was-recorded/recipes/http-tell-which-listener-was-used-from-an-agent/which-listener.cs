// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent's side: one surl-mcp server listens on two HTTP URLs and an FTP one, three clients
// fetch a report, and the agent asks which listener each exchange came through.
// Run: dotnet run which-listener.cs [-- no-anonymous]
//   (no argument)  the three clients, then what the server recorded
//   no-anonymous   the FTP fetch from a server started without --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One server, three listeners on free ports, one report; --allow-anonymous opens FTP to anyone.
bool isNoAnonymousScenario = args.Length > 0 && args[0] == "no-anonymous";
bool shouldAllowAnonymous = !isNoAnonymousScenario;
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0", "http://127.0.0.1:0", "ftp://127.0.0.1:0" },
    ["arguments"] = shouldAllowAnonymous ? new[] { "--allow-anonymous" } : Array.Empty<string>(),
    ["files"] = new Dictionary<string, string> { ["report.csv"] = "id,total\n1,40\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string[] boundUrls = startedServer
    .GetProperty("bound_urls")
    .EnumerateArray()
    .Select(boundUrl => boundUrl.GetString()!)
    .ToArray();
string appListenerUrl = boundUrls[0];
string otherListenerUrl = boundUrls[1];
string ftpListenerUrl = boundUrls[2];

if (!shouldAllowAnonymous)
{
    await PrintRefusedFtpFetchAsync();
    return 1;
}

for (int index = 0; index < boundUrls.Length; index++)
{
    Console.WriteLine($"listener {index + 1}: {boundUrls[index]}");
}

// The clients: the app, meant for listener 1 and configured with 2; an FTP download from 3; and a
// client that connects to 2 with a Host naming 1 (only the curl tool takes -H Host as given).
await FetchWithTransferAsync($"{otherListenerUrl}report.csv");
await FetchWithTransferAsync($"{ftpListenerUrl}report.csv");
await FetchWithHostNamingTheAppListenerAsync();

bool hasEveryExchangeEnded = await WaitForEveryExchangeToEndAsync();
if (!hasEveryExchangeEnded)
{
    Console.WriteLine("the exchanges did not end within 10 s");
    return 1;
}

await PrintListenerOfEachExchangeAsync();
await PrintExchangesOfListenerAsync(1, appListenerUrl);
await PrintExchangesOfListenerAsync(2, otherListenerUrl);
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

async Task PrintRefusedFtpFetchAsync()
{
    CallToolResult refused = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = $"{ftpListenerUrl}report.csv" });
    string refusalText = refused.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument refusal = JsonDocument.Parse(refusalText);
    int exitCode = refusal.RootElement.GetProperty("failure").GetProperty("exitCode").GetInt32();
    string toolErrorAnswer = refused.IsError == true ? "yes" : "no";
    Console.WriteLine($"ftp without --allow-anonymous: exitCode {exitCode}, tool error: {toolErrorAnswer}");
}

async Task FetchWithTransferAsync(string url)
{
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = url });
    string answerText = fetched.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    Console.WriteLine($"client {url}: status {answer.RootElement.GetProperty("statusCode").GetInt32()}");
}

async Task FetchWithHostNamingTheAppListenerAsync()
{
    string appHost = new Uri(appListenerUrl).Authority;
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-o", "lied.out", "-w", "%{http_code}", "-H", $"Host: {appHost}", $"{otherListenerUrl}report.csv" },
    });
    string answerText = ran.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    string statusCode = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
    Console.WriteLine($"client {otherListenerUrl}report.csv with Host {appHost}: status {statusCode}");
}

// The record is whole once every exchange that started has ended: wait for that, at most 10 s.
async Task<bool> WaitForEveryExchangeToEndAsync()
{
    Stopwatch waited = Stopwatch.StartNew();
    while ((await EventsAsync("exchange_ended")).Length < (await EventsAsync("exchange_started")).Length)
    {
        if (waited.Elapsed > TimeSpan.FromSeconds(10))
        {
            return false;
        }

        await Task.Delay(100);
    }

    return true;
}

async Task<JsonElement[]> EventsAsync(string kind)
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { kind },
    });
    return events.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .ToArray();
}

// Each exchange's listen URL, from its exchange_started event, beside the Host its request carried.
async Task PrintListenerOfEachExchangeAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    Dictionary<long, string> requestTextByExchangeId = recorded.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .ToDictionary(
            exchange => exchange.GetProperty("exchange_id").GetInt64(),
            TextTheClientSent);

    foreach (JsonElement exchangeStarted in await EventsAsync("exchange_started"))
    {
        long exchangeId = exchangeStarted.GetProperty("exchange_id").GetInt64();
        string listenUrl = exchangeStarted.GetProperty("listen_url").GetString()!;
        string scheme = exchangeStarted.GetProperty("scheme").GetString()!;
        string? hostLine = requestTextByExchangeId[exchangeId]
            .Split("\r\n")
            .FirstOrDefault(line => line.StartsWith("Host: ", StringComparison.Ordinal));
        string hostPart = hostLine is null ? "" : $", {hostLine}";
        Console.WriteLine($"exchange {exchangeId}: {listenUrl}, scheme {scheme}{hostPart}");
    }
}

string TextTheClientSent(JsonElement exchange)
{
    IEnumerable<string?> receivedData = exchange
        .GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(chunk => chunk.GetProperty("data").GetString());
    return string.Concat(receivedData);
}

// get_exchanges filtered by listen_url answers one listener's exchanges alone.
async Task PrintExchangesOfListenerAsync(int listenerNumber, string listenUrl)
{
    CallToolResult listenerExchanges = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["listen_url"] = listenUrl,
    });
    List<long> exchangeIds = listenerExchanges.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .Select(exchange => exchange.GetProperty("exchange_id").GetInt64())
        .ToList();

    if (exchangeIds.Count == 0)
    {
        Console.WriteLine($"listener {listenerNumber}: no exchanges");
        return;
    }

    Console.WriteLine($"listener {listenerNumber}: exchanges {string.Join(", ", exchangeIds)}");
}
