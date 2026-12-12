// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tries a WebSocket server by hand: each message is one call of curl-mcp's curl tool with
// --ws-repl, the message as stdin, and the reply read from standardOutput. surl-mcp's exchange record
// then shows the frames each side sent, which standardOutput leaves out: pings, pongs and closes.
// Over the official MCP SDK.
// Run: dotnet run try-websocket.cs -- [mode]
//   (no argument)  an echo server; send hello, the bytes of abc, and a ping, one call each
//   slashes        an echo server; a line starting // and an unknown slash command in one call
//   too-big        an echo server with --max-message 10; a short line, a long one, one more
//   no-echo        a server without --ws-echo, which looks the path up as a file
//   subprotocol    --ws-repl with --ws-subprotocol
//   no-ws-repl     --ws-repl, then --no-ws-repl later on the line
//   no-stdin       --ws-repl with no stdin at all
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args is [string firstArgument, ..] ? firstArgument : "explore";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: a ws:// server on a free port. --ws-echo sends every whole message back.
var serverArguments = new List<string>();
if (mode != "no-echo")
{
    serverArguments.Add("--ws-echo");
}
if (mode == "too-big")
{
    serverArguments.AddRange(["--max-message", "10"]);
}
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ws://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string chatUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "chat";

switch (mode)
{
    case "explore":
        // One message per call: the agent reads each reply before it picks the next message.
        foreach (string message in new[] { "hello", "/binary abc", "/ping are you there" })
        {
            await SendSessionAsync(["-sS", "-m", "10", "--ws-repl", chatUrl], message + "\n");
        }
        break;
    case "slashes":
        await SendSessionAsync(["-sS", "-m", "10", "--ws-repl", chatUrl], "//close is only text\n/shout is not a command\n");
        break;
    case "too-big":
        await SendSessionAsync(["-sS", "-m", "10", "--ws-repl", chatUrl], "short\nthis one is far too long\nnever sent\n");
        break;
    case "no-echo":
        await SendSessionAsync(["-sS", "-m", "10", "--ws-repl", chatUrl], "hello\n");
        break;
    case "subprotocol":
        await SendSessionAsync(["-sS", "-m", "10", "--ws-repl", "--ws-subprotocol", "chat", chatUrl], "hello\n");
        break;
    case "no-ws-repl":
        await SendSessionAsync(["-sS", "-m", "3", "--ws-repl", "--no-ws-repl", chatUrl], "hello\n");
        break;
    case "no-stdin":
        await SendSessionAsync(["-sS", "-m", "10", "--ws-repl", chatUrl], stdin: null);
        break;
    default:
        throw new ArgumentException($"unknown mode {mode}");
}

JsonElement record = await ReadSettledRecordAsync(surl, serverId);
foreach (JsonElement exchange in record.GetProperty("exchanges").EnumerateArray())
{
    PrintFrames(exchange);
}
return 0;

// One curl tool call is one session: curl reads stdin a line at a time until it runs out, which
// closes the session as /close does. The reply is what curl wrote to standard output.
async Task SendSessionAsync(string[] curlArguments, string? stdin)
{
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments,
        ["stdin"] = stdin,
    });
    JsonElement answer = ReadJsonAnswer(ran);
    string reply = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string errorText = answer.GetProperty("standardError").GetProperty("content").GetString()!;
    bool isError = answer.GetProperty("isError").GetBoolean();

    Console.WriteLine($"sent: {DescribeLines(stdin)}");
    Console.WriteLine($"reply: {DescribeLines(reply)}");
    Console.WriteLine($"exitCode {answer.GetProperty("exitCode")}, isError {(isError ? "true" : "false")}");
    if (errorText.Length > 0)
    {
        Console.Write(errorText.Replace("\r\n", "\n"));
    }
}

static string DescribeLines(string? text)
{
    if (string.IsNullOrEmpty(text))
    {
        return "(nothing)";
    }

    string[] lines = text.Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
    return string.Join(" | ", lines);
}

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

// Each exchange is one session. After the upgrade's two heads come the frames: what the server
// received is the client's, masked as every client frame must be; what it sent is the server's.
static void PrintFrames(JsonElement exchange)
{
    long exchangeId = exchange.GetProperty("exchange_id").GetInt64();
    byte[] receivedBytes = BytesInDirection(exchange, "received");
    byte[] sentBytes = BytesInDirection(exchange, "sent");
    string answerStatus = Encoding.UTF8.GetString(sentBytes).Split("\r\n")[0];

    Console.WriteLine($"exchange {exchangeId}: {answerStatus}");
    Console.WriteLine($"  client: {string.Join(", ", ReadFrames(AfterHead(receivedBytes)))}");
    Console.WriteLine($"  server: {string.Join(", ", ReadFrames(AfterHead(sentBytes)))}");
}

static byte[] BytesInDirection(JsonElement exchange, string direction) => exchange
    .GetProperty("chunks")
    .EnumerateArray()
    .Where(chunk => chunk.GetProperty("direction").GetString() == direction)
    .SelectMany(ChunkBytes)
    .ToArray();

static byte[] ChunkBytes(JsonElement chunk)
{
    string data = chunk.GetProperty("data").GetString()!;
    bool isBase64 = chunk.GetProperty("encoding").GetString() == "base64";
    return isBase64 ? Convert.FromBase64String(data) : Encoding.UTF8.GetBytes(data);
}

static byte[] AfterHead(byte[] bytes)
{
    byte[] headEnd = "\r\n\r\n"u8.ToArray();
    int headEndAt = bytes.AsSpan().IndexOf(headEnd);
    return headEndAt < 0 ? [] : bytes[(headEndAt + headEnd.Length)..];
}

// A frame is two bytes, a longer length if the second byte says so, a 4-byte mask if its top bit is
// set, and the payload (RFC 6455, section 5.2).
static List<string> ReadFrames(byte[] bytes)
{
    var frames = new List<string>();
    int position = 0;
    while (position + 2 <= bytes.Length)
    {
        int opcode = bytes[position] & 0x0f;
        bool isMasked = (bytes[position + 1] & 0x80) != 0;
        int shortLength = bytes[position + 1] & 0x7f;
        (int lengthBytes, int payloadLength) = shortLength switch
        {
            126 => (2, (bytes[position + 2] << 8) | bytes[position + 3]),
            127 => (8, (int)ReadBigEndian(bytes.AsSpan(position + 2, 8))),
            _ => (0, shortLength),
        };
        int maskAt = position + 2 + lengthBytes;
        int payloadAt = maskAt + (isMasked ? 4 : 0);
        byte[] payload = bytes[payloadAt..(payloadAt + payloadLength)];
        if (isMasked)
        {
            for (int index = 0; index < payload.Length; index++)
            {
                payload[index] ^= bytes[maskAt + (index % 4)];
            }
        }

        frames.Add(DescribeFrame(opcode, payload));
        position = payloadAt + payloadLength;
    }
    return frames;
}

static string DescribeFrame(int opcode, byte[] payload) => opcode switch
{
    1 => $"text \"{Encoding.UTF8.GetString(payload)}\"",
    2 => $"binary {Convert.ToHexStringLower(payload)}",
    8 when payload.Length >= 2 => $"close {(payload[0] << 8) | payload[1]}",
    8 => "close",
    9 => $"ping, {payload.Length} bytes",
    10 => $"pong, {payload.Length} bytes",
    _ => $"opcode {opcode}",
};

static long ReadBigEndian(ReadOnlySpan<byte> lengthBytes)
{
    long value = 0;
    foreach (byte lengthByte in lengthBytes)
    {
        value = (value << 8) | lengthByte;
    }
    return value;
}

// get_exchanges, asked again until two answers 100 ms apart agree and every exchange has ended: the
// server's record can trail curl by a moment. At most 10 s, then the last answer.
static async Task<JsonElement> ReadSettledRecordAsync(McpClient surl, string serverId)
{
    JsonElement previousAnswer = default;
    var waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
        });
        JsonElement answer = result.StructuredContent!.Value.Clone();
        bool hasPreviousAnswer = previousAnswer.ValueKind is not JsonValueKind.Undefined;
        bool isSettled = hasPreviousAnswer && answer.GetRawText() == previousAnswer.GetRawText();
        if (isSettled)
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
