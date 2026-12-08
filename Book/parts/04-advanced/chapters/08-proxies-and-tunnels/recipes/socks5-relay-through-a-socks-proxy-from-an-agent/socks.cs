// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs an origin and a SOCKS5 server with surl-mcp, fetches through it with curl-mcp, and
// reads the SOCKS request and reply back from the exchange the server recorded.
// Run: dotnet run socks.cs -- <case>
//   fetch        transfer through socks5h://: the server resolves localhost (the default)
//   local        the curl tool through socks5://, resolving origin.test itself with --resolve
//   remote-name  the same through socks5h://: the server cannot resolve the name
//   socks4       transfer through socks4://
//   outside      transfer to an origin outside loopback, 192.0.2.1
//   no-login     a server with an account, and no login in the proxy URL
//   in-clear     the same server and the right login in the proxy URL
//   plaintext    the same, to a server started with --allow-plaintext-auth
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

// One server: the origin on localhost and a SOCKS5 server; -U gives every proxy listener an account.
List<string> surlArguments = scenario switch
{
    "no-login" or "in-clear" => ["-U", "app:socks-pw"],
    "plaintext" => ["-U", "app:socks-pw", "--allow-plaintext-auth"],
    _ => [],
};
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://localhost:0", "socks5h://127.0.0.1:0" },
    ["arguments"] = surlArguments,
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string originUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string socksUrl = startedServer.GetProperty("bound_urls")[1].GetString()!.TrimEnd('/');
int originPort = new Uri(originUrl).Port;

bool isNameResolutionCase = scenario is "local" or "remote-name";
bool wasRelayed = isNameResolutionCase
    ? await FetchWithCurlToolAsync()
    : await FetchWithTransferAsync();

JsonElement recordedExchanges = await WaitForSocksExchangesToSettleAsync(wasRelayed);
foreach (JsonElement exchange in recordedExchanges.EnumerateArray())
{
    DescribeSocksExchange(exchange);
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

// transfer has no field for --resolve: the curl tool takes curl's own words.
async Task<bool> FetchWithCurlToolAsync()
{
    string proxyScheme = scenario == "local" ? "socks5" : "socks5h";
    string proxyUrl = socksUrl.Replace("socks5h", proxyScheme);
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[]
        {
            "-sS", "--max-time", "20",
            "--resolve", $"origin.test:{originPort}:127.0.0.1",
            "-x", proxyUrl,
            $"http://origin.test:{originPort}/hello.txt",
        },
    });
    JsonElement run = ParseTextAnswer(ran);
    int exitCode = run.GetProperty("exitCode").GetInt32();
    bool hasSucceeded = exitCode == 0;
    string shownStream = hasSucceeded ? "standardOutput" : "standardError";
    string output = run.GetProperty(shownStream).GetProperty("content").GetString()!;
    Console.WriteLine($"curl tool: exitCode {exitCode}, {output.TrimEnd()}");
    return hasSucceeded;
}

// curl-mcp transfer: proxy takes the scheme, and a login as user:password@ in the URL.
async Task<bool> FetchWithTransferAsync()
{
    string proxyUrl = scenario switch
    {
        "socks4" => socksUrl.Replace("socks5h", "socks4"),
        "in-clear" or "plaintext" => socksUrl.Replace("socks5h://", "socks5h://app:socks-pw@"),
        _ => socksUrl,
    };
    string requestedUrl = scenario == "outside" ? "http://192.0.2.1/hello.txt" : originUrl + "hello.txt";
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = requestedUrl,
        ["proxy"] = proxyUrl,
        ["timeoutSeconds"] = 20,
    });
    JsonElement answer = ParseTextAnswer(fetched);
    JsonElement failure = answer.GetProperty("failure");
    bool hasFailed = failure.ValueKind != JsonValueKind.Null;
    if (hasFailed)
    {
        string firstFailureLine = failure.GetProperty("text").GetString()!.Split('\n')[0];
        string toolError = fetched.IsError == true ? "yes" : "no";
        Console.WriteLine($"transfer: exitCode {failure.GetProperty("exitCode")}, {firstFailureLine}, tool error: {toolError}");
        return false;
    }

    string body = answer.GetProperty("body").GetProperty("content").GetString()!.TrimEnd();
    Console.WriteLine($"transfer: statusCode {answer.GetProperty("statusCode")}, {body}");
    return true;
}

// surl-mcp get_exchanges: the SOCKS exchange's chunks, base64 when they are not text. The record can
// trail curl's answer by a moment: ask again until each SOCKS message has its reply, and a relayed
// request is there when the fetch worked, for at most 10 s.
async Task<JsonElement> WaitForSocksExchangesToSettleAsync(bool wasRelayed)
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (true)
    {
        CallToolResult exchanges = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["listen_url"] = socksUrl + "/",
        });
        JsonElement recorded = exchanges.StructuredContent!.Value.GetProperty("exchanges").Clone();
        bool isSettled = recorded.EnumerateArray().All(exchange => HasSettled(exchange, wasRelayed));
        if (isSettled || DateTime.UtcNow >= deadline)
        {
            return recorded;
        }

        await Task.Delay(100);
    }
}

static bool HasSettled(JsonElement exchange, bool wasRelayed)
{
    List<JsonElement> chunks = exchange.GetProperty("chunks").EnumerateArray().ToList();
    int lastSocksMessageIndex = chunks.FindLastIndex(chunk => IsReceived(chunk) && ChunkEncoding(chunk) != "text");
    bool hasReplyToLastMessage = chunks
        .Skip(lastSocksMessageIndex + 1)
        .Any(chunk => chunk.GetProperty("direction").GetString() == "sent");
    if (!hasReplyToLastMessage)
    {
        return false;
    }

    if (!wasRelayed)
    {
        return true;
    }

    return chunks.Any(chunk => ChunkEncoding(chunk) == "text" && chunk.GetProperty("data").GetString()!.StartsWith("GET /hello.txt"));
}

void DescribeSocksExchange(JsonElement exchange)
{
    List<RecordedChunk> chunks = exchange
        .GetProperty("chunks")
        .EnumerateArray()
        .Select(ToRecordedChunk)
        .ToList();

    int requestIndex = chunks.FindIndex(IsSocksRequest);
    if (requestIndex < 0)
    {
        byte[] lastReply = chunks.Last(chunk => chunk.IsSent).Bytes;
        Console.WriteLine($"no SOCKS request; the server's last reply: {Convert.ToHexString(lastReply)}");
        return;
    }

    byte[] request = chunks[requestIndex].Bytes;
    byte[] reply = chunks.Skip(requestIndex + 1).First(chunk => chunk.IsSent).Bytes;
    Console.WriteLine($"asked for {DescribeWhatWasAsked(request)}; replied {reply[0]:X2} {reply[1]:X2}");

    bool isGetRelayedInClear = chunks.Any(chunk => !chunk.IsSent && chunk.IsText && Encoding.UTF8.GetString(chunk.Bytes).StartsWith("GET /hello.txt"));
    Console.WriteLine($"relayed in clear: {(isGetRelayedInClear ? "GET /hello.txt" : "nothing")}");
}

static RecordedChunk ToRecordedChunk(JsonElement chunk)
{
    bool isSent = chunk.GetProperty("direction").GetString() == "sent";
    string? encoding = ChunkEncoding(chunk);
    string data = chunk.GetProperty("data").GetString()!;
    byte[] bytes = encoding == "base64" ? Convert.FromBase64String(data) : Encoding.UTF8.GetBytes(data);
    return new RecordedChunk(isSent, encoding == "text", bytes);
}

// The request is the received chunk that starts 05 01 (SOCKS5 CONNECT) or 04 (SOCKS4); its reply is
// the next sent chunk.
static bool IsSocksRequest(RecordedChunk chunk)
{
    if (chunk.IsSent || chunk.IsText)
    {
        return false;
    }

    bool isSocks4Request = chunk.Bytes[0] == 4;
    bool isSocks5Connect = chunk.Bytes.Length > 4 && chunk.Bytes[0] == 5 && chunk.Bytes[1] == 1;
    return isSocks4Request || isSocks5Connect;
}

static string DescribeWhatWasAsked(byte[] request)
{
    if (request[0] == 4)
    {
        return "a SOCKS4 request";
    }

    byte addressType = request[3];
    return addressType switch
    {
        3 => $"a name, {Encoding.ASCII.GetString(request, 5, request[4])}",
        1 => $"an address, {string.Join('.', request[4..8])}",
        _ => $"address type {addressType}",
    };
}

static bool IsReceived(JsonElement chunk) => chunk.GetProperty("direction").GetString() == "received";

static string? ChunkEncoding(JsonElement chunk) => chunk.GetProperty("encoding").GetString();

// curl-mcp answers in text, as JSON.
static JsonElement ParseTextAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

// One chunk of a recorded exchange: which way it went, whether it was text, and its bytes.
record RecordedChunk(bool IsSent, bool IsText, byte[] Bytes);
