// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs an origin and an HTTP proxy with surl-mcp, fetches through the proxy with curl-mcp,
// and reads back what each listener received.
// Run: dotnet run run-a-proxy.cs -- <case>
//   fetch           fetch hello.txt from the origin through the proxy (the default)
//   outside         ask the proxy for an origin outside loopback, 192.0.2.1
//   tunnel-outside  the same through a CONNECT tunnel, with the curl tool and -p
//   refused         ask start_server for a proxy with --proxy-allow-origin 192.0.2.1
//   allowed         the same, from a surl-mcp started with --allow-non-loopback
//   every-origin    as allowed, with --proxy-allow-origin *, and show the server's log lines
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
// Only whoever starts surl-mcp can let its proxies reach past loopback, with --allow-non-loopback.
bool canReachPastLoopback = scenario is "allowed" or "every-origin";
string[] surlHostArguments = canReachPastLoopback ? ["--allow-non-loopback"] : [];
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", surlHostArguments);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", []);

// One server: the origin on the listen URL, and a proxy from --proxy in arguments.
List<string> surlArguments = ["--proxy", "http://127.0.0.1:0"];
if (scenario is "refused" or "allowed")
{
    surlArguments.AddRange(["--proxy-allow-origin", "192.0.2.1", "--head-timeout", "2"]);
}

if (scenario == "every-origin")
{
    surlArguments.AddRange(["--proxy-allow-origin", "*"]);
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = surlArguments,
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
if (started.IsError == true)
{
    Console.WriteLine($"start_server refused: {started.Content.OfType<TextContentBlock>().Single().Text}");
    return 1;
}

JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string originUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string proxyUrl = startedServer.GetProperty("bound_urls")[1].GetString()!;

if (scenario == "every-origin")
{
    foreach (JsonElement logLine in startedServer.GetProperty("log_lines").EnumerateArray())
    {
        Console.WriteLine(logLine.GetString());
    }

    return 0;
}

string targetUrl = scenario == "fetch" ? originUrl + "hello.txt" : "http://192.0.2.1/hello.txt";
if (scenario == "tunnel-outside")
{
    await TunnelWithCurlToolAsync();
    return 0;
}

// curl-mcp: one request through the proxy, as curl -x sends it.
CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
{
    ["url"] = targetUrl,
    ["proxy"] = proxyUrl,
});
JsonElement answer = ParseTextAnswer(fetched);
string via = answer
    .GetProperty("headers")
    .EnumerateArray()
    .Where(header => header.GetProperty("name").GetString() == "Via")
    .Select(header => header.GetProperty("value").GetString())
    .FirstOrDefault() ?? "none";
Console.WriteLine($"statusCode: {answer.GetProperty("statusCode")}, Via: {via}, failure: {answer.GetProperty("failure").GetRawText()}");

JsonElement recordedExchanges = await WaitForWholeRequestHeadsAsync();
foreach (JsonElement exchange in recordedExchanges.EnumerateArray())
{
    Console.WriteLine(DescribeWhatTheListenerReceived(exchange));
}

bool isToolError = fetched.IsError == true;
Console.WriteLine($"tool error: {(isToolError ? "yes" : "no")}");
return isToolError ? 1 : 0;

async Task<McpClient> StartHostAsync(string command, string rootVariable, string[] hostArguments)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        Arguments = hostArguments,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}

// transfer has no tunnel field: the curl tool takes curl's own -p.
async Task TunnelWithCurlToolAsync()
{
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-sS", "-p", "-x", proxyUrl, targetUrl },
    });
    JsonElement run = ParseTextAnswer(ran);
    Console.WriteLine($"exitCode: {run.GetProperty("exitCode")}");
    Console.WriteLine(run.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd());
    Console.WriteLine($"tool error: {(ran.IsError == true ? "yes" : "no")}");
}

// The record can trail curl's answer by a moment: ask again until every exchange holds a whole
// request head, for at most 10 s.
async Task<JsonElement> WaitForWholeRequestHeadsAsync()
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (true)
    {
        JsonElement recorded = await RecordedExchangesAsync();
        bool isEveryHeadWhole = recorded.EnumerateArray().All(HoldsWholeRequestHead);
        if (isEveryHeadWhole || DateTime.UtcNow >= deadline)
        {
            return recorded;
        }

        await Task.Delay(100);
    }
}

async Task<JsonElement> RecordedExchangesAsync()
{
    CallToolResult exchanges = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    return exchanges.StructuredContent!.Value.GetProperty("exchanges").Clone();
}

static bool HoldsWholeRequestHead(JsonElement exchange)
{
    IEnumerable<string?> receivedData = exchange
        .GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(chunk => chunk.GetProperty("data").GetString());
    return string.Concat(receivedData).Contains("\r\n\r\n");
}

// surl-mcp: the request line each listener received, and its Via header if any.
string DescribeWhatTheListenerReceived(JsonElement exchange)
{
    string requestHead = exchange
        .GetProperty("chunks")
        .EnumerateArray()
        .First(chunk => chunk.GetProperty("direction").GetString() == "received")
        .GetProperty("data")
        .GetString()!;
    string[] headLines = requestHead.Split("\r\n");
    IEnumerable<string> shownLines = headLines
        .Where(line => line.StartsWith("Via:"))
        .Prepend(headLines[0]);
    string listenerName = exchange.GetProperty("listen_url").GetString() == proxyUrl ? "proxy" : "origin";
    return $"{listenerName} received: {string.Join(" | ", shownLines)}";
}

// curl-mcp answers in text, as JSON.
static JsonElement ParseTextAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
