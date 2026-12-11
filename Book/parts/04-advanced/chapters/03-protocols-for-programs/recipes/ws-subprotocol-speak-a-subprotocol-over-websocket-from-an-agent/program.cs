// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent opens a WebSocket subprotocol with curl-mcp's curl tool and --ws-subprotocol, reads what
// came back, and reads from surl-mcp's exchange record what the server received and sent.
// surl serves none of the three subprotocols, so surl-mcp's server echoes each message instead.
// Over the official MCP SDK.
// Run: dotnet run program.cs -- <mode>
//   graphql         graphql-transport-ws with a subscription operation
//   stomp           v12.stomp with a destination
//   stomp-connect   v12.stomp alone
//   wamp            wamp.2.json with a realm and a topic
//   wamp-with-data  wamp.2.json with a realm, and -d hello
//   mqtt            a name the option does not speak
//   graphql-bare    graphql-transport-ws with no operation
//   wamp-bare       wamp.2.json with no realm
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args[0];
string subprotocolValue = mode switch
{
    "graphql" => "graphql-transport-ws subscription { tick }",
    "stomp" => "v12.stomp /topic/ticks",
    "stomp-connect" => "v12.stomp",
    "wamp" => "wamp.2.json realm1 com.example.tick",
    "wamp-with-data" => "wamp.2.json realm1",
    "mqtt" => "mqtt",
    "graphql-bare" => "graphql-transport-ws",
    "wamp-bare" => "wamp.2.json",
    _ => throw new ArgumentException($"unknown mode {mode}"),
};

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: a ws:// server on a free port that sends every message back.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ws://127.0.0.1:0" },
    ["arguments"] = new[] { "--ws-echo" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// curl-mcp: curl names the subprotocol and sends its opening messages. -m 2 ends the wait for the
// answers a real server would send.
var curlArguments = new List<string> { "-sS", "-m", "2" };
if (mode == "wamp-with-data")
{
    curlArguments.AddRange(["-d", "hello"]);
}
curlArguments.AddRange(["--ws-subprotocol", subprotocolValue, serverUrl]);

CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
JsonElement answer = ReadJsonAnswer(ran);
Console.WriteLine($"exitCode {answer.GetProperty("exitCode")}, isError {(answer.GetProperty("isError").GetBoolean() ? "true" : "false")}");

bool wasRefused = answer.GetProperty("exitCode").GetInt32() == 2;
if (wasRefused)
{
    Console.Write(answer.GetProperty("standardError").GetProperty("content").GetString()!.Replace("\r\n", "\n"));
    JsonElement emptyRecord = await ReadSettledRecordAsync(surl, serverId, minimumExchangeCount: 0);
    Console.WriteLine($"exchanges the server saw: {emptyRecord.GetProperty("exchanges").GetArrayLength()}");
    return 0;
}

// A STOMP frame ends with a NUL byte, which a terminal does not show; <NUL> stands for it here.
string received = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
Console.WriteLine($"received: {received.Replace("\0", "<NUL>")}");

JsonElement record = await ReadSettledRecordAsync(surl, serverId, minimumExchangeCount: 1);
JsonElement exchange = record.GetProperty("exchanges")[0];
PrintHandshake(exchange);
PrintMessagesSentBack(exchange);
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

// The request head the server received names the subprotocol; its 101 answer names one only if the
// server picked it.
static void PrintHandshake(JsonElement exchange)
{
    List<string> textChunks = exchange
        .GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("encoding").GetString() == "text")
        .Select(chunk => chunk.GetProperty("data").GetString()!)
        .ToList();
    string requestHead = textChunks[0];
    string answerHead = textChunks[1];

    string? askedFor = ReadHeader(requestHead, "Sec-WebSocket-Protocol");
    string? picked = ReadHeader(answerHead, "Sec-WebSocket-Protocol");
    Console.WriteLine($"request names: {askedFor ?? "none"}");
    Console.WriteLine($"{answerHead.Split("\r\n")[0]}, names: {picked ?? "none"}");
}

static string? ReadHeader(string head, string headerName)
{
    string prefix = headerName + ": ";
    string? line = head
        .Split("\r\n")
        .FirstOrDefault(headLine => headLine.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    return line?[prefix.Length..];
}

// What the server sent after the 101, as base64, is its echo of each message curl sent: one frame per
// message. A server's frames are not masked, so each is two bytes, a longer length if the second byte
// says so, and the payload. Opcode 1 in the low bits of the first byte is a text message.
static void PrintMessagesSentBack(JsonElement exchange)
{
    byte[] sentBytes = exchange
        .GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "sent")
        .Where(chunk => chunk.GetProperty("encoding").GetString() == "base64")
        .SelectMany(chunk => Convert.FromBase64String(chunk.GetProperty("data").GetString()!))
        .ToArray();

    var messageKinds = new List<string>();
    int position = 0;
    while (position < sentBytes.Length)
    {
        int opcode = sentBytes[position] & 0x0f;
        int shortLength = sentBytes[position + 1] & 0x7f;
        (int headerLength, long payloadLength) = shortLength switch
        {
            126 => (4, (sentBytes[position + 2] << 8) | sentBytes[position + 3]),
            127 => (10, ReadBigEndian(sentBytes.AsSpan(position + 2, 8))),
            _ => (2, shortLength),
        };
        messageKinds.Add(opcode == 1 ? "text" : $"opcode {opcode}");
        position += headerLength + (int)payloadLength;
    }

    Console.WriteLine($"messages sent back: {messageKinds.Count}, {string.Join(", ", messageKinds)}");
}

static long ReadBigEndian(ReadOnlySpan<byte> lengthBytes)
{
    long value = 0;
    foreach (byte lengthByte in lengthBytes)
    {
        value = (value << 8) | lengthByte;
    }
    return value;
}

// get_exchanges, asked again until the record holds the exchanges expected and two answers 100 ms
// apart agree: the server's record can trail curl by a moment. At most 10 s, then the last answer.
static async Task<JsonElement> ReadSettledRecordAsync(McpClient surl, string serverId, int minimumExchangeCount)
{
    JsonElement previousAnswer = default;
    var waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["after_exchange_id"] = 0,
        });
        JsonElement answer = result.StructuredContent!.Value.Clone();
        bool hasEveryExchange = answer.GetProperty("exchanges").GetArrayLength() >= minimumExchangeCount;
        bool hasPreviousAnswer = previousAnswer.ValueKind is not JsonValueKind.Undefined;
        bool isSettled = hasPreviousAnswer && answer.GetRawText() == previousAnswer.GetRawText();
        if (hasEveryExchange && isSettled)
        {
            return answer;
        }

        previousAnswer = answer;
        await Task.Delay(100);
    }

    return previousAnswer;
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
