// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An app should reach one host only, through a test proxy. The agent reads the proxy listener's
// exchanges from surl-mcp and lists every target the app asked the proxy for.
// Run: dotnet run list-proxy-targets.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One server, three listeners: the app's host, another host, and the proxy (bound_urls in that order).
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0", "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--proxy", "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["orders.csv"] = "id,total\n1,40\n", ["stock.csv"] = "sku,count\nA1,4\n", ["collect"] = "ok\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string[] boundUrls = startedServer
    .GetProperty("bound_urls")
    .EnumerateArray()
    .Select(url => url.GetString()!)
    .ToArray();
string otherHostUrl = boundUrls[1];
string proxyUrl = boundUrls[2];
string appHost = new Uri(boundUrls[0]).Authority;
string otherHost = new Uri(otherHostUrl).Authority;

// The app's traffic, each request a curl tool call through the proxy (-x). Two are what it should
// do; one goes to another host; one to an address outside loopback; one tunnels with CONNECT (-p).
string[][] appRequests =
[
    ["-x", proxyUrl, $"http://{appHost}/orders.csv"],
    ["-x", proxyUrl, $"http://{appHost}/stock.csv"],
    ["-x", proxyUrl, $"http://{otherHost}/collect"],
    ["-x", proxyUrl, "http://192.0.2.1/beacon"],
    ["-x", proxyUrl, "-p", $"http://{otherHost}/collect"],
];
foreach (string[] appRequest in appRequests)
{
    await RunAppRequestAsync(appRequest);
}

bool hasRecordEnded = await WaitForEveryExchangeToEndAsync();
if (!hasRecordEnded)
{
    Console.WriteLine("the exchanges did not end within 10 s");
    return 1;
}

List<string> proxyTargets = await PrintWhatWentThroughTheProxyAsync();
List<string> distinctTargets = proxyTargets
    .Distinct()
    .ToList();
IEnumerable<string> strayTargets = distinctTargets
    .Where(target => target != appHost)
    .Select(NameOfHost);
Console.WriteLine($"targets: {distinctTargets.Count}; besides the app's host: {string.Join(", ", strayTargets)}");

await PrintWhatTheOtherHostReceivedAsync();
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

string NameOfHost(string target)
{
    if (target == appHost)
    {
        return "the app's host";
    }

    if (target == otherHost)
    {
        return "another host";
    }

    return target;
}

async Task RunAppRequestAsync(string[] appRequest)
{
    string[] quietArguments = ["-s", "--max-time", "30", "-o", "out.txt", "-w", "%{http_code}"];
    string[] curlArguments = [.. quietArguments, .. appRequest];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    string statusCode = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string requestedUrl = appRequest[^1]
        .Replace(appHost, "<app>")
        .Replace(otherHost, "<other>");
    Console.WriteLine($"app: {requestedUrl} -> {statusCode}, exitCode {exitCode}");
}

// Wait, at most 10 s, until every exchange that started has ended, so the record is whole.
async Task<bool> WaitForEveryExchangeToEndAsync()
{
    Stopwatch clock = Stopwatch.StartNew();
    while (await CountEventsAsync("exchange_ended") < await CountEventsAsync("exchange_started"))
    {
        if (clock.Elapsed > TimeSpan.FromSeconds(10))
        {
            return false;
        }

        await Task.Delay(100);
    }

    return true;
}

async Task<int> CountEventsAsync(string kind)
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?> { ["server_id"] = serverId, ["kinds"] = new[] { kind } });
    return events.StructuredContent!.Value.GetProperty("events").GetArrayLength();
}

// The proxy listener's exchanges only. A request to a proxy names its target: absolute form
// (GET http://host:port/path) for a forwarded request, CONNECT host:port for a tunnel. The answer
// head is the first sent chunk after it.
async Task<List<string>> PrintWhatWentThroughTheProxyAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId, ["listen_url"] = proxyUrl });
    JsonElement exchanges = recorded.StructuredContent!.Value.GetProperty("exchanges");

    var targets = new List<string>();
    Console.WriteLine("through the proxy:");
    foreach (JsonElement exchange in exchanges.EnumerateArray())
    {
        foreach (ProxiedRequest proxied in ProxiedRequestsIn(exchange))
        {
            targets.Add(proxied.Target);
            if (proxied.Status is null)
            {
                continue;
            }

            Console.WriteLine($"  {NameOfHost(proxied.Target)}: {proxied.Description}, answered {proxied.Status}");
        }
    }

    return targets;
}

static IEnumerable<ProxiedRequest> ProxiedRequestsIn(JsonElement exchange)
{
    RequestLine? awaitingAnswer = null;
    foreach (JsonElement chunk in exchange.GetProperty("chunks").EnumerateArray())
    {
        bool isText = chunk.GetProperty("encoding").GetString() == "text";
        if (!isText)
        {
            continue;
        }

        string firstLine = chunk.GetProperty("data").GetString()!.Split("\r\n")[0];
        string direction = chunk.GetProperty("direction").GetString()!;
        bool isRequestLine = direction == "received" && awaitingAnswer is null && RequestLine.IsRequestLine(firstLine);
        if (isRequestLine)
        {
            awaitingAnswer = RequestLine.Parse(firstLine);
            continue;
        }

        bool isAnswerHead = direction == "sent" && awaitingAnswer is not null && firstLine.StartsWith("HTTP/1.1 ");
        if (!isAnswerHead)
        {
            continue;
        }

        string status = firstLine.Split(' ')[1];
        yield return new ProxiedRequest(awaitingAnswer!.Target, awaitingAnswer.Description, status);
        awaitingAnswer = null;

        // What follows an established tunnel is the tunnel's own traffic, not requests to the proxy.
        bool isTunnelEstablished = firstLine.Contains("Connection established");
        if (isTunnelEstablished)
        {
            yield break;
        }
    }

    // A request the proxy never answered still names a target the app asked for.
    if (awaitingAnswer is not null)
    {
        yield return new ProxiedRequest(awaitingAnswer.Target, awaitingAnswer.Description, Status: null);
    }
}

// The other host's own record shows the paths, the tunnelled one included: a forwarded request
// carries Via: 1.1 surl, a tunnelled one does not.
async Task PrintWhatTheOtherHostReceivedAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId, ["listen_url"] = otherHostUrl });
    JsonElement exchanges = recorded.StructuredContent!.Value.GetProperty("exchanges");
    foreach (JsonElement exchange in exchanges.EnumerateArray())
    {
        string requestHead = exchange.GetProperty("chunks")
            .EnumerateArray()
            .First(chunk => chunk.GetProperty("direction").GetString() == "received")
            .GetProperty("data")
            .GetString()!;
        string requestLine = requestHead.Split("\r\n")[0];
        bool hasVia = requestHead.Contains("\r\nVia: 1.1 surl\r\n");
        string viaNote = hasVia ? "with Via" : "no Via";
        Console.WriteLine($"another host received: {requestLine}, {viaNote}");
    }
}

// A request to the proxy: the host and port it asked for, and what it asked for there.
record RequestLine(string Target, string Description)
{
    public static bool IsRequestLine(string line)
    {
        string[] words = line.Split(' ');
        return words.Length == 3 && words[2].StartsWith("HTTP/");
    }

    public static RequestLine Parse(string line)
    {
        string[] words = line.Split(' ');
        string method = words[0];
        string requestTarget = words[1];
        if (method == "CONNECT")
        {
            return new RequestLine(requestTarget, "CONNECT (a tunnel: no path is seen)");
        }

        var absoluteUrl = new Uri(requestTarget);
        return new RequestLine(absoluteUrl.Authority, $"{method} {absoluteUrl.AbsolutePath}");
    }
}

// A request to the proxy paired with the status the proxy answered it with, or null if it never answered.
record ProxiedRequest(string Target, string Description, string? Status);
