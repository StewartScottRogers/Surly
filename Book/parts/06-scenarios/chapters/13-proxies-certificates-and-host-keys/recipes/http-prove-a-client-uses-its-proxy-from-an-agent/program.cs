// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent proves a client went through its proxy: surl-mcp serves the origin and the proxy, curl-mcp's
// transfer tool is the client, and get_exchanges shows whether each request the origin got carries Via.
// Run: dotnet run program.cs -- <scenario>
//   proxied  the client fetches hello.txt and prices.json through the proxy
//   bypass   it fetches hello.txt through the proxy, then once more without it
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];

string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: the origin is the listen URL, and --proxy in arguments adds the proxy listener.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--proxy", "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string>
    {
        ["hello.txt"] = "hello from surl\n",
        ["prices.json"] = "{\"widget\": 3}\n",
    },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string origin = boundUrls[0].GetString()!;
string proxy = boundUrls[1].GetString()!;

if (scenario == "proxied")
{
    await FetchAsync("hello.txt", shouldUseProxy: true);
    await FetchAsync("prices.json", shouldUseProxy: true);
}
else
{
    await FetchAsync("hello.txt", shouldUseProxy: true);
    await FetchAsync("hello.txt", shouldUseProxy: false);
}

List<string> headsAtProxy = await RequestHeadsReceivedByAsync(proxy);
int requestsForwardedByProxy = headsAtProxy.Count(head => head.StartsWith($"GET {origin}"));
List<string> headsAtOrigin = await RequestHeadsReceivedByAsync(origin);
int headsViaProxy = headsAtOrigin.Count(head => head.Contains("\r\nVia: 1.1 surl"));
int headsDirect = headsAtOrigin.Count - headsViaProxy;

Console.WriteLine($"proxy received {requestsForwardedByProxy} requests for the origin");
Console.WriteLine($"origin: {headsViaProxy} via the proxy, {headsDirect} direct");

bool didEveryRequestUseProxy = headsDirect == 0;
return didEveryRequestUseProxy ? 0 : 1;

// Each host is confined to this folder by its root variable.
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

// curl-mcp's transfer tool is the client; its proxy field is curl -x.
async Task FetchAsync(string path, bool shouldUseProxy)
{
    var fields = new Dictionary<string, object?> { ["url"] = origin + path };
    if (shouldUseProxy)
    {
        fields["proxy"] = proxy;
    }

    CallToolResult result = await curl.CallToolAsync("transfer", fields);
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    JsonElement statusCode = answer.GetProperty("statusCode");
    JsonElement totalBytes = answer.GetProperty("body").GetProperty("totalBytes");
    string via = ViaHeaderOf(answer);
    Console.WriteLine($"{path}: {statusCode}, {totalBytes} bytes, Via: {via}");
}

string ViaHeaderOf(JsonElement answer)
{
    return answer
        .GetProperty("headers")
        .EnumerateArray()
        .Where(header => header.GetProperty("name").GetString()!.Equals("Via", StringComparison.OrdinalIgnoreCase))
        .Select(header => header.GetProperty("value").GetString())
        .FirstOrDefault() ?? "none";
}

// The test: every request head a listener received, from get_exchanges with listen_url. Text chunks
// that were received are joined, then split at the blank line that ends each head (GET has no body).
async Task<List<string>> RequestHeadsReceivedByAsync(string listener)
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["listen_url"] = listener,
    });
    return recorded.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .Select(exchange => ReceivedText(exchange))
        .SelectMany(text => text.Split("\r\n\r\n", StringSplitOptions.RemoveEmptyEntries))
        .ToList();
}

string ReceivedText(JsonElement exchange)
{
    IEnumerable<string?> receivedChunks = exchange
        .GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(chunk => chunk.GetProperty("data").GetString());
    return string.Concat(receivedChunks);
}
