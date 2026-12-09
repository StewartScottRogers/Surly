// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs an origin and a SOCKS4 server with surl-mcp, fetches through it with curl-mcp, and
// reads from the exchange the server recorded which address the proxy was asked to connect to.
// Run: dotnet run socks.cs -- <case>
//   fetch     transfer through socks4://: curl sends the origin's address (the default)
//   name      transfer through socks4a://: curl sends the origin's name, localhost
//   outside   transfer to an origin outside loopback, 192.0.2.1
//   refused   transfer to an origin that is allowed but not listening, 127.0.0.1 port 1
//   socks5    transfer through socks5://, a client the SOCKS4 server cannot serve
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

// One server: the origin on localhost and a SOCKS4 server.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://localhost:0", "socks4://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string originUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string socksUrl = startedServer.GetProperty("bound_urls")[1].GetString()!.TrimEnd('/');
int originPort = new Uri(originUrl).Port;

bool wasRelayed = await FetchWithTransferAsync();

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

// curl-mcp transfer: proxy takes the scheme, and the url is the origin.
async Task<bool> FetchWithTransferAsync()
{
    string proxyUrl = scenario switch
    {
        "name" => socksUrl.Replace("socks4", "socks4a"),
        "socks5" => socksUrl.Replace("socks4", "socks5"),
        _ => socksUrl,
    };
    string requestedUrl = scenario switch
    {
        "outside" => "http://192.0.2.1/hello.txt",
        "refused" => "http://127.0.0.1:1/hello.txt",
        _ => originUrl + "hello.txt",
    };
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

    int requestIndex = chunks.FindIndex(IsSocks4Request);
    if (requestIndex < 0)
    {
        byte[] lastReply = chunks.Last(chunk => chunk.IsSent).Bytes;
        Console.WriteLine($"no SOCKS4 request; the server's last reply: {Convert.ToHexString(lastReply)}");
        return;
    }

    byte[] request = chunks[requestIndex].Bytes;
    byte[] reply = chunks.Skip(requestIndex + 1).First(chunk => chunk.IsSent).Bytes;
    Console.WriteLine($"asked to connect to {DescribeWhereAsked(request)}; replied {reply[0]:X2} {reply[1]:X2}");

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

// A SOCKS4 request is the received chunk that starts 04 01: version 4, command CONNECT.
static bool IsSocks4Request(RecordedChunk chunk)
{
    return !chunk.IsSent && !chunk.IsText && chunk.Bytes.Length >= 9 && chunk.Bytes[0] == 4 && chunk.Bytes[1] == 1;
}

// 04 01, a port in two bytes, an address in four, the user id and a zero byte. SOCKS4a marks a name
// with the address 0.0.0.x, x not zero, and puts the name after the user id's zero byte.
string DescribeWhereAsked(byte[] request)
{
    int port = request[2] * 256 + request[3];
    string portText = port == originPort ? "the origin's port" : $"port {port}";
    bool isNameFollowing = request[4] == 0 && request[5] == 0 && request[6] == 0 && request[7] != 0;
    if (isNameFollowing)
    {
        int nameStart = Array.IndexOf(request, (byte)0, 8) + 1;
        string name = Encoding.ASCII.GetString(request, nameStart, request.Length - nameStart - 1);
        return $"the name {name}, {portText}";
    }

    return $"{string.Join('.', request[4..8])}, {portText}";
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
