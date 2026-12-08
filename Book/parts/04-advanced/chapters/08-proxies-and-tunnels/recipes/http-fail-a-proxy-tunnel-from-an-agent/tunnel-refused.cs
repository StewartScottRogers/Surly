// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs an origin and a proxy that refuses every tunnel with surl-mcp, sends requests through
// the proxy with curl-mcp, and reads back from surl-mcp which side refused.
// Run: dotnet run tunnel-refused.cs -- <case>
//   refused   transfer of an https:// URL through the proxy, which needs a tunnel (the default)
//   forward   transfer of an http:// URL through the same proxy, forwarded without a tunnel
//   codes     the curl tool printing the proxy's and the origin's codes for the refused tunnel
//   busy      transfer of an http:// URL the origin itself answers with 503
//   forced    the curl tool with -p, tunnelling the http:// URL too
//   seen      the fault event the proxy kept, and the exchanges at the https origin
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "refused";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One server: the origin over http and https with the certificate openssl wrote, a proxy listener,
// and two fault rules: CONNECT on the proxy is answered 503, and so is the origin's /busy.txt.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0", "https://127.0.0.1:0" },
    ["arguments"] = new[]
    {
        "--proxy", "http://127.0.0.1:0", "--cert", "server.pem", "--key", "server.key",
        "--fault", "error;scheme=http-proxy;command=CONNECT;reply=503",
        "--fault", "error;scheme=http;reply=503;path=/busy.txt",
    },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string plainOriginUrl = boundUrls[0].GetString()!;
string secureOriginUrl = boundUrls[1].GetString()!;
string proxyUrl = boundUrls[2].GetString()!;

if (scenario is "codes" or "forced")
{
    await RunCurlToolAsync();
    return 0;
}

// curl-mcp transfer: proxy is curl -x, caFile is --cacert for the origin.
string requestedUrl = scenario switch
{
    "forward" => plainOriginUrl + "hello.txt",
    "busy" => plainOriginUrl + "busy.txt",
    _ => secureOriginUrl + "hello.txt",
};
CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
{
    ["url"] = requestedUrl,
    ["proxy"] = proxyUrl,
    ["caFile"] = "server.pem",
    ["timeoutSeconds"] = 20,
});
Console.WriteLine(DescribeTransfer(fetched));

if (scenario == "seen")
{
    await ShowFaultEventsAtTheProxyAsync();
    await ShowExchangeCountAtTheSecureOriginAsync();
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

// The curl tool takes curl's own words: -w for the two codes, -p to force a tunnel.
async Task RunCurlToolAsync()
{
    bool isAskingForCodes = scenario == "codes";
    string[] curlWords = isAskingForCodes
        ? ["-s", "--max-time", "20", "--cacert", "server.pem", "-o", "out.txt", "-w", "%{http_connect} %{http_code}", "-x", proxyUrl, secureOriginUrl + "hello.txt"]
        : ["-sS", "--max-time", "20", "-p", "-x", proxyUrl, plainOriginUrl + "hello.txt"];
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlWords });
    JsonElement run = ParseTextAnswer(ran);

    string? shownOutput;
    if (isAskingForCodes)
    {
        shownOutput = run.GetProperty("standardOutput").GetProperty("content").GetString();
    }
    else
    {
        string standardError = run.GetProperty("standardError").GetProperty("content").GetString()!;
        shownOutput = standardError.TrimEnd();
    }

    Console.WriteLine($"curl tool: exitCode {run.GetProperty("exitCode")}, {shownOutput}");
}

string DescribeTransfer(CallToolResult transferResult)
{
    JsonElement answer = ParseTextAnswer(transferResult);
    JsonElement failure = answer.GetProperty("failure");
    string toolError = transferResult.IsError == true ? "yes" : "no";

    bool hasFailed = failure.ValueKind != JsonValueKind.Null;
    if (hasFailed)
    {
        string firstFailureLine = failure.GetProperty("text").GetString()!.Split('\n')[0];
        return $"transfer: exitCode {failure.GetProperty("exitCode")}, {firstFailureLine}, tool error: {toolError}";
    }

    string body = answer.GetProperty("body").GetProperty("content").GetString()!.TrimEnd();
    return $"transfer: statusCode {answer.GetProperty("statusCode")}, {body}, tool error: {toolError}";
}

// surl-mcp get_events: the fault_applied event the proxy listener kept for the refused CONNECT.
async Task ShowFaultEventsAtTheProxyAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
        ["listen_url"] = proxyUrl,
    });
    JsonElement faultEvents = events.StructuredContent!.Value.GetProperty("events");
    foreach (JsonElement faultEvent in faultEvents.EnumerateArray())
    {
        Console.WriteLine($"fault_applied: rule {faultEvent.GetProperty("rule_id")}, kind {faultEvent.GetProperty("fault_kind")}, stage {faultEvent.GetProperty("stage")}");
    }
}

// surl-mcp get_exchanges for the https origin: nothing ever reached it.
async Task ShowExchangeCountAtTheSecureOriginAsync()
{
    CallToolResult exchanges = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["listen_url"] = secureOriginUrl,
    });
    int exchangeCount = exchanges.StructuredContent!.Value.GetProperty("exchanges").GetArrayLength();
    Console.WriteLine($"exchanges at the https origin: {exchangeCount}");
}

// curl-mcp answers in text, as JSON.
static JsonElement ParseTextAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
