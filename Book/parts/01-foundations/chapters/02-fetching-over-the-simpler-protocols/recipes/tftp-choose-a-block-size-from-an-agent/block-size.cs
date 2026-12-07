// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent serves a 3,000-byte file over TFTP with surl-mcp, fetches it with curl-mcp at a chosen block
// size, and reads the datagrams back with get_exchanges, over the official MCP SDK.
// Run: dotnet run block-size.cs [-- <case>]
//   fetch      block size 1024: what curl said, what the server saw, the data blocks (the default)
//   default    no --tftp-blksize
//   none       --tftp-no-options
//   large      a block size of 70000
//   missing    a file the server does not have
//   transfer   the transfer tool, which has no TFTP option
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const int DataOpcode = 3;
const int ErrorOpcode = 5;

string scenario = args.Length > 0 ? args[0] : "fetch";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

byte[] fileImage = RandomNumberGenerator.GetBytes(3000);
JsonElement startedServer = await StartServerWithFileAsync(surl, fileImage);
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

if (scenario == "transfer")
{
    await FetchWithTransferToolAsync(curl, serverUrl);
    List<JsonElement> transferChunks = await ReadChunksAsync(surl, serverId);
    Console.WriteLine($"request: {Describe(DecodeDatagram(transferChunks[0]))}");
    return 0;
}

string fileName = scenario == "missing" ? "nope.bin" : "big.bin";
await FetchWithCurlToolAsync(curl, serverUrl + fileName, ChooseBlockSizeOptions(scenario), fileImage);

// surl-mcp: what the server received and sent, datagram by datagram.
List<JsonElement> chunks = await ReadChunksAsync(surl, serverId);
Console.WriteLine($"request: {Describe(DecodeDatagram(chunks[0]))}");
Console.WriteLine($"reply: {Describe(DecodeDatagram(chunks[1]))}");
int dataBlockCount = chunks
    .Where(chunk => chunk.GetProperty("direction").GetString() == "sent")
    .Count(chunk => DecodeDatagram(chunk)[1] == DataOpcode);
Console.WriteLine($"data blocks: {dataBlockCount}");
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

// surl-mcp: a TFTP server on a free UDP port. The file is binary, so it goes in files_base64.
static async Task<JsonElement> StartServerWithFileAsync(McpClient surl, byte[] fileImage)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "tftp://127.0.0.1:0" },
        ["files_base64"] = new Dictionary<string, string> { ["big.bin"] = Convert.ToBase64String(fileImage) },
    });
    return started.StructuredContent!.Value;
}

// transfer takes no TFTP options: the block size is whatever curl asks for by default.
static async Task FetchWithTransferToolAsync(McpClient curl, string serverUrl)
{
    CallToolResult transferred = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = serverUrl + "big.bin" });
    JsonElement answer = ReadJsonAnswer(transferred);
    string bodyBase64 = answer.GetProperty("body").GetProperty("content").GetString()!;
    Console.WriteLine($"statusCode: {answer.GetProperty("statusCode")}");
    Console.WriteLine($"bytes: {Convert.FromBase64String(bodyBase64).Length}");
}

static string[] ChooseBlockSizeOptions(string scenario) => scenario switch
{
    "default" => [],
    "none" => ["--tftp-no-options"],
    "large" => ["--tftp-blksize", "70000"],
    _ => ["--tftp-blksize", "1024"],
};

// curl-mcp: the curl tool with the block-size option the case calls for. -v puts curl's trace in standardError.
static async Task FetchWithCurlToolAsync(McpClient curl, string fileUrl, string[] blockSizeOptions, byte[] fileImage)
{
    string[] curlArguments = new[] { "-v", "-o", "copy.bin" }
        .Concat(blockSizeOptions)
        .Append(fileUrl)
        .ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = ReadJsonAnswer(result);

    int exitCode = answer.GetProperty("exitCode").GetInt32();
    Console.WriteLine($"exit: {exitCode}");
    if (exitCode != 0)
    {
        string failureText = answer.GetProperty("failure").GetProperty("text").GetString()!;
        Console.WriteLine(failureText.Split('\n').Last());
        return;
    }

    PrintAcknowledgedOptions(answer);
    bool isCopyIdentical = File.ReadAllBytes("copy.bin").AsSpan().SequenceEqual(fileImage);
    Console.WriteLine(isCopyIdentical ? "copy: identical" : "copy: different");
}

// What curl itself says it was answered with.
static void PrintAcknowledgedOptions(JsonElement answer)
{
    string trace = answer.GetProperty("standardError").GetProperty("content").GetString()!;
    IEnumerable<string> acknowledgementLines = trace
        .Split('\n')
        .Where(line => line.Contains("parsed from OACK"));
    foreach (string line in acknowledgementLines)
    {
        Console.WriteLine($"curl: {line.TrimStart('*', ' ').TrimEnd('\r')}");
    }
}

static async Task<List<JsonElement>> ReadChunksAsync(McpClient surl, string serverId)
{
    JsonElement recorded = await ReadSettledRecordAsync(surl, serverId);
    return recorded
        .GetProperty("exchanges")[0]
        .GetProperty("chunks")
        .EnumerateArray()
        .ToList();
}

// Every TFTP exchange is binary, so each chunk is base64.
static byte[] DecodeDatagram(JsonElement chunk) =>
    Convert.FromBase64String(chunk.GetProperty("data").GetString()!);

static int ReadBlockOrErrorNumber(byte[] datagram) => datagram[2] * 256 + datagram[3];

// The opcode, then the file name, mode and options of a request, the options of an option acknowledgement,
// the number of a data block or the number of an error. Every opcode TFTP defines fits in the second byte.
static string Describe(byte[] datagram)
{
    int opcode = datagram[1];
    if (opcode == DataOpcode)
    {
        return $"opcode 3, block {ReadBlockOrErrorNumber(datagram)}";
    }

    if (opcode == ErrorOpcode)
    {
        return $"opcode 5, error {ReadBlockOrErrorNumber(datagram)}";
    }

    string[] fields = Encoding.ASCII
        .GetString(datagram[2..])
        .Split('\0', StringSplitOptions.RemoveEmptyEntries);
    return $"opcode {opcode}, {string.Join(" ", fields)}";
}

// get_exchanges, asked again until the record holds an exchange and two answers 100 ms apart
// agree: the server's record can trail curl by a moment. At most 10 s, then the last answer.
static async Task<JsonElement> ReadSettledRecordAsync(McpClient surl, string serverId)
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
        bool hasAnyExchange = answer.GetProperty("exchanges").GetArrayLength() > 0;
        bool hasPreviousAnswer = previousAnswer.ValueKind is not JsonValueKind.Undefined;
        bool isSettled = hasPreviousAnswer && answer.GetRawText() == previousAnswer.GetRawText();
        if (hasAnyExchange && isSettled)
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
