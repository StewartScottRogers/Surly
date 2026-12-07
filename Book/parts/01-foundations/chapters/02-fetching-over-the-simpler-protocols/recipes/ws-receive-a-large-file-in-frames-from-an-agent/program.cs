// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent receives files bigger than 64 KiB over WebSocket with curl-mcp, compares each with the original,
// and reads from surl-mcp's exchange record how the server framed it. Over the official MCP SDK.
// Run: dotnet run program.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

Dictionary<string, byte[]> originalsByName = CreateRandomFiles();
JsonElement startedServer = await StartServerWithFilesAsync(surl, originalsByName);
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

await SaveAndCompareBigFileAsync(curl, serverUrl, originalsByName["big.bin"]);

foreach ((string fileName, byte[] original) in originalsByName)
{
    await TransferAndCompareAsync(curl, serverUrl + fileName, fileName, original);
}

// big.bin is fetched twice, so there is one exchange more than there are files.
JsonElement recorded = await ReadSettledRecordAsync(surl, serverId, minimumExchangeCount: originalsByName.Count + 1);
PrintFirstFrameOfEachFile(recorded);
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

// Three files of random bytes: one well past 64 KiB, one at it, and one a byte over.
static Dictionary<string, byte[]> CreateRandomFiles()
{
    byte[] big = new byte[200_000];
    new Random(7).NextBytes(big);
    return new Dictionary<string, byte[]>
    {
        ["big.bin"] = big,
        ["at-limit.bin"] = big[..65_536],
        ["over-limit.bin"] = big[..65_537],
    };
}

// surl-mcp: a WebSocket server on a free port, the files in memory, sent as base64.
static async Task<JsonElement> StartServerWithFilesAsync(McpClient surl, Dictionary<string, byte[]> originalsByName)
{
    Dictionary<string, string> base64ByName = originalsByName.ToDictionary(
        file => file.Key,
        file => Convert.ToBase64String(file.Value));
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "ws://127.0.0.1:0" },
        ["files_base64"] = base64ByName,
    });
    return started.StructuredContent!.Value;
}

// curl-mcp: curl writes the message it receives to the file named by -o, in its folder. The program reads
// that file and compares it with the original.
static async Task SaveAndCompareBigFileAsync(McpClient curl, string serverUrl, byte[] original)
{
    CallToolResult saved = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-o", "got.bin", serverUrl + "big.bin" },
    });
    JsonElement exitCode = ReadJsonAnswer(saved).GetProperty("exitCode");
    bool isIdentical = File.ReadAllBytes("got.bin").AsSpan().SequenceEqual(original);
    Console.WriteLine($"big.bin: curl exit {exitCode}, identical: {YesOrNo(isIdentical)}");
}

// curl-mcp's transfer tool answers the status, the body and what curl counted. sizeDownload counts the bytes
// that crossed, frame headers and the server's close included, so what it has over the file is the framing.
static async Task TransferAndCompareAsync(McpClient curl, string fileUrl, string fileName, byte[] original)
{
    CallToolResult transferred = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = fileUrl });
    JsonElement answer = ReadJsonAnswer(transferred);
    JsonElement body = answer.GetProperty("body");
    long bytesCounted = answer.GetProperty("info").GetProperty("sizeDownload").GetInt64();
    byte[] message = Convert.FromBase64String(body.GetProperty("content").GetString()!);

    bool isBase64 = body.GetProperty("isBase64").GetBoolean();
    bool isIdentical = message.AsSpan().SequenceEqual(original);
    long framingBytes = bytesCounted - message.Length;
    Console.WriteLine(
        $"{fileName}: transfer {answer.GetProperty("statusCode")}, isBase64 {(isBase64 ? "true" : "false")}, " +
        $"{message.Length} bytes, identical: {YesOrNo(isIdentical)}, framing {framingBytes}");
}

// surl-mcp: each exchange as the server saw it, the request head, the 101 head and the bytes it sent, as
// base64. The record shows the first 64 KiB only, so it holds the first frame's header and no more.
static void PrintFirstFrameOfEachFile(JsonElement recorded)
{
    var shownFileNames = new HashSet<string>();
    foreach (JsonElement exchange in recorded.GetProperty("exchanges").EnumerateArray())
    {
        string fileName = ReadRequestedFileName(exchange);
        bool isFirstExchangeForFile = shownFileNames.Add(fileName);
        if (!isFirstExchangeForFile)
        {
            continue;
        }

        PrintFirstFrameHeader(exchange, fileName);
        if (fileName == "big.bin")
        {
            PrintRecordSize(exchange, fileName);
        }
    }
}

static string ReadRequestedFileName(JsonElement exchange)
{
    string requestHead = exchange
        .GetProperty("chunks")
        .EnumerateArray()
        .First(chunk => chunk.GetProperty("direction").GetString() == "received")
        .GetProperty("data")
        .GetString()!;
    string requestTarget = requestHead.Split(' ')[1];
    return requestTarget.TrimStart('/');
}

// The first byte holds the final-frame flag in its top bit; a second byte of 0x7f means the payload
// length follows in the next eight bytes, most significant first.
static void PrintFirstFrameHeader(JsonElement exchange, string fileName)
{
    JsonElement firstSentFrame = exchange
        .GetProperty("chunks")
        .EnumerateArray()
        .First(chunk => chunk.GetProperty("encoding").GetString() == "base64");
    byte[] frame = Convert.FromBase64String(firstSentFrame.GetProperty("data").GetString()!);

    ulong payloadLength = 0;
    foreach (byte lengthByte in frame[2..10])
    {
        payloadLength = (payloadLength << 8) | lengthByte;
    }

    bool isFinalFrame = (frame[0] & 0x80) != 0;
    Console.WriteLine($"{fileName}: first frame 0x{frame[0]:x2} 0x{frame[1]:x2}, final: {YesOrNo(isFinalFrame)}, length {payloadLength}");
}

static void PrintRecordSize(JsonElement exchange, string fileName)
{
    bool hasRecordedMoreThanFile = exchange.GetProperty("recorded_bytes").GetInt64() > 200_000;
    Console.WriteLine(
        $"{fileName}: recorded more than the file: {YesOrNo(hasRecordedMoreThanFile)}, " +
        $"shown {exchange.GetProperty("shown_bytes")}, cut: {exchange.GetProperty("is_cut")}");
}

static string YesOrNo(bool answer) => answer ? "yes" : "no";

// get_exchanges, asked again until the record holds every exchange and two answers 100 ms apart
// agree: the server's record can trail curl by a moment. At most 10 s, then the last answer.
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
