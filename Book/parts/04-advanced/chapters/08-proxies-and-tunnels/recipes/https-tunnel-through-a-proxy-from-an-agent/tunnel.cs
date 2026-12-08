// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs a TLS origin and a proxy with surl-mcp, fetches the origin's https:// URL through a
// CONNECT tunnel with curl-mcp, and reads back what the proxy and the origin received.
// Run: dotnet run tunnel.cs -- <case>
//   fetch        fetch hello.txt through the http proxy, then read the exchanges (the default)
//   untrusted    the same fetch without caFile
//   https-proxy  through the https proxy: transfer, then the curl tool with --proxy-cacert
//   refused      through a proxy whose fault rule answers CONNECT with 503
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One server: the TLS origin on the listen URL, an http and an https proxy listener from arguments.
List<string> surlArguments =
[
    "--proxy", "http://127.0.0.1:0",
    "--proxy", "https://127.0.0.1:0",
    "--cert", "server.pem", "--key", "server.key",
];
if (scenario == "refused")
{
    surlArguments.AddRange(["--fault", "error;scheme=http-proxy;command=CONNECT;reply=503"]);
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0" },
    ["arguments"] = surlArguments,
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string originUrl = boundUrls[0].GetString()!;
string httpProxyUrl = boundUrls[1].GetString()!;
string httpsProxyUrl = boundUrls[2].GetString()!;
string fileUrl = originUrl + "hello.txt";

switch (scenario)
{
    case "fetch":
        await TransferAsync(httpProxyUrl, "server.pem");
        await ShowWhatEachListenerSawAsync();
        break;
    case "untrusted":
        await TransferAsync(httpProxyUrl, null);
        break;
    case "https-proxy":
        // transfer's caFile is the origin's; it has no field for the proxy's certificate.
        await TransferAsync(httpsProxyUrl, "server.pem");
        await FetchWithCurlToolThroughHttpsProxyAsync();
        break;
    case "refused":
        await TransferAsync(httpProxyUrl, "server.pem");
        break;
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

// curl-mcp transfer: an https:// URL through a proxy goes in a CONNECT tunnel.
async Task TransferAsync(string proxyUrl, string? caFile)
{
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = fileUrl,
        ["proxy"] = proxyUrl,
        ["caFile"] = caFile,
    });
    JsonElement answer = ParseTextAnswer(fetched);
    JsonElement failure = answer.GetProperty("failure");
    bool hasFailed = failure.ValueKind != JsonValueKind.Null;
    if (hasFailed)
    {
        string lastFailureLine = failure.GetProperty("text").GetString()!.Split('\n')[^1];
        string toolError = fetched.IsError == true ? "yes" : "no";
        Console.WriteLine($"failure: exitCode {failure.GetProperty("exitCode")}, {lastFailureLine}, tool error: {toolError}");
        return;
    }

    string body = answer.GetProperty("body").GetProperty("content").GetString()!.TrimEnd();
    Console.WriteLine($"statusCode: {answer.GetProperty("statusCode")}, {body}");
}

async Task FetchWithCurlToolThroughHttpsProxyAsync()
{
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "--proxy-cacert", "server.pem", "--cacert", "server.pem", "-x", httpsProxyUrl, fileUrl },
    });
    JsonElement run = ParseTextAnswer(ran);
    string standardOutput = run.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"curl tool: exitCode {run.GetProperty("exitCode")}, {standardOutput.TrimEnd()}");
}

// surl-mcp get_exchanges: each chunk is text, or base64 when it is not.
async Task ShowWhatEachListenerSawAsync()
{
    JsonElement recordedExchanges = await WaitForBothListenersToAnswerAsync();
    foreach (JsonElement exchange in recordedExchanges.EnumerateArray())
    {
        DescribeExchange(exchange);
    }
}

// The record can trail curl's answer by a moment: ask again until the proxy and the origin have each
// sent something, for at most 10 s.
async Task<JsonElement> WaitForBothListenersToAnswerAsync()
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (true)
    {
        CallToolResult exchanges = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
        JsonElement recorded = exchanges.StructuredContent!.Value.GetProperty("exchanges").Clone();
        bool haveBothAnswered = HasAnswered(recorded, httpProxyUrl) && HasAnswered(recorded, originUrl);
        if (haveBothAnswered || DateTime.UtcNow >= deadline)
        {
            return recorded;
        }

        await Task.Delay(100);
    }
}

static bool HasAnswered(JsonElement recorded, string listenUrl)
{
    return recorded
        .EnumerateArray()
        .Where(exchange => exchange.GetProperty("listen_url").GetString() == listenUrl)
        .Any(exchange => exchange.GetProperty("chunks").EnumerateArray().Any(chunk => Direction(chunk) == "sent"));
}

void DescribeExchange(JsonElement exchange)
{
    string listenerName = exchange.GetProperty("listen_url").GetString() == httpProxyUrl ? "proxy" : "origin";
    string scheme = exchange.GetProperty("scheme").GetString()!;
    List<JsonElement> chunks = exchange.GetProperty("chunks").EnumerateArray().ToList();

    string firstReceivedLine = FirstLineInDirection(chunks, "received");
    string firstSentLine = FirstLineInDirection(chunks, "sent");
    bool isGetInClear = chunks.Any(chunk => ChunkEncoding(chunk) == "text" && ChunkText(chunk).Contains("GET /hello.txt"));
    Console.WriteLine($"{listenerName} ({scheme}) received: {firstReceivedLine} | sent: {firstSentLine} | GET /hello.txt in clear: {(isGetInClear ? "yes" : "no")}");

    if (listenerName == "proxy")
    {
        // The first two chunks are the CONNECT and its answer; what follows is the tunnel.
        List<JsonElement> tunnelChunks = chunks.Skip(2).ToList();
        int base64ChunkCount = tunnelChunks.Count(chunk => ChunkEncoding(chunk) == "base64");
        Console.WriteLine($"proxy chunks after the CONNECT: {base64ChunkCount} of {chunks.Count - 2} in base64");
    }
}

static string FirstLineInDirection(List<JsonElement> chunks, string direction)
{
    JsonElement firstChunk = chunks.First(chunk => Direction(chunk) == direction);
    return ChunkText(firstChunk).Split("\r\n")[0];
}

static string ChunkText(JsonElement chunk)
{
    string data = chunk.GetProperty("data").GetString()!;
    if (ChunkEncoding(chunk) == "base64")
    {
        return Encoding.Latin1.GetString(Convert.FromBase64String(data));
    }

    return data;
}

static string? Direction(JsonElement chunk) => chunk.GetProperty("direction").GetString();

static string? ChunkEncoding(JsonElement chunk) => chunk.GetProperty("encoding").GetString();

// curl-mcp answers in text, as JSON.
static JsonElement ParseTextAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
