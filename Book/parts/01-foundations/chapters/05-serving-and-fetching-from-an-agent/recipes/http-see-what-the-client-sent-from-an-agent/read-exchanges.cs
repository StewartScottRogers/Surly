// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a server with surl-mcp, lets curl-mcp make a request, and reads back the bytes
// that crossed the wire with get_exchanges.
// Run: dotnet run read-exchanges.cs -- <case>
//   all      one request from transfer, then every exchange (the default)
//   after    a second request from the curl tool, then the exchanges after the first
//   page     two requests, then one exchange at a time
//   filter   two requests, then only those through the http listener the server bound
//   unknown  get_exchanges for a server ID this host is not running
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "all";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// A server on a free port with one file in memory; its ID names it in every later call.
JsonElement server = await StartHelloServerAsync(surl);
string serverId = server.GetProperty("server_id").GetString()!;
string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;

// The client under test: one GET from transfer, and for some cases a second from the curl tool.
await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = serverUrl + "hello.txt" });
bool hasSecondRequest = scenario is "after" or "page" or "filter";
if (hasSecondRequest)
{
    string[] curlArguments = ["-s", "-A", "surly-reader", serverUrl + "hello.txt"];
    await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
}

int expectedExchangeCount = hasSecondRequest ? 2 : 1;
await WaitUntilRecordedAsync(surl, serverId, expectedExchangeCount);

Dictionary<string, object?> query = BuildExchangeQuery(scenario, serverId, serverUrl);
CallToolResult result = await surl.CallToolAsync("get_exchanges", query);
if (result.IsError == true)
{
    Console.WriteLine(result.Content.OfType<TextContentBlock>().Single().Text);
    return 1;
}

JsonElement answer = result.StructuredContent!.Value;
foreach (JsonElement exchange in answer.GetProperty("exchanges").EnumerateArray())
{
    PrintExchange(exchange);
}

Console.WriteLine($"has_more: {answer.GetProperty("has_more").GetRawText()}");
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

static async Task<JsonElement> StartHelloServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    return started.StructuredContent!.Value;
}

// get_exchanges, asked again until the record holds the expected exchanges, the newest finished, and
// two answers 100 ms apart agree: the server's record can trail curl by a moment. At most 10 s.
static async Task WaitUntilRecordedAsync(McpClient surl, string serverId, int expectedExchangeCount)
{
    JsonElement lastAnswer = default;
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        JsonElement answer = await ReadAllExchangesAsync(surl, serverId);
        bool hasExpectedExchanges = answer.GetProperty("exchanges").GetArrayLength() >= expectedExchangeCount;
        bool isReady = hasExpectedExchanges && EndsWithReply(answer);
        bool hasSettled = lastAnswer.ValueKind is not JsonValueKind.Undefined && answer.GetRawText() == lastAnswer.GetRawText();
        if (isReady && hasSettled)
        {
            return;
        }

        lastAnswer = answer;
        await Task.Delay(100);
    }
}

static async Task<JsonElement> ReadAllExchangesAsync(McpClient surl, string serverId)
{
    var everyExchange = new Dictionary<string, object?> { ["server_id"] = serverId, ["after_exchange_id"] = 0 };
    CallToolResult result = await surl.CallToolAsync("get_exchanges", everyExchange);
    return result.StructuredContent!.Value.Clone();
}

// True once the newest exchange ends with something the server sent, as every finished exchange here does.
static bool EndsWithReply(JsonElement answer)
{
    JsonElement newestExchange = answer.GetProperty("exchanges").EnumerateArray().LastOrDefault();
    if (newestExchange.ValueKind is not JsonValueKind.Object)
    {
        return false;
    }

    JsonElement finalChunk = newestExchange.GetProperty("chunks").EnumerateArray().LastOrDefault();
    if (finalChunk.ValueKind is not JsonValueKind.Object)
    {
        return false;
    }

    return finalChunk.GetProperty("direction").GetString() == "sent";
}

static Dictionary<string, object?> BuildExchangeQuery(string scenario, string serverId, string serverUrl)
{
    string queriedServerId = scenario == "unknown" ? "s9" : serverId;
    var query = new Dictionary<string, object?> { ["server_id"] = queriedServerId };
    switch (scenario)
    {
        case "after":
            query["after_exchange_id"] = 1;
            break;
        case "page":
            query["max_exchanges"] = 1;
            break;
        case "filter":
            query["scheme"] = "HTTP";
            query["listen_url"] = serverUrl;
            break;
    }

    return query;
}

// Each exchange's first chunk is the request as received; its last is the end of the response.
// Data is printed as JSON spells it, so each carriage return and line feed shows as \r\n.
static void PrintExchange(JsonElement exchange)
{
    Console.WriteLine($"exchange {exchange.GetProperty("exchange_id")}: {exchange.GetProperty("scheme")} via {exchange.GetProperty("listen_url")}");
    JsonElement[] chunks = exchange.GetProperty("chunks").EnumerateArray().ToArray();
    JsonElement[] firstAndLastChunks = [chunks[0], chunks[^1]];
    foreach (JsonElement chunk in firstAndLastChunks)
    {
        Console.WriteLine($"  {chunk.GetProperty("direction")} {chunk.GetProperty("layer")} {chunk.GetProperty("encoding")}: {chunk.GetProperty("data").GetRawText()}");
    }
}
