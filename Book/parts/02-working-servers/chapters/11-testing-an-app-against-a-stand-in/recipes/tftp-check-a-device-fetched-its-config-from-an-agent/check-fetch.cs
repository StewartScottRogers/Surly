// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent serves a device's config over TFTP with surl-mcp, lets the device fetch it with curl-mcp, and confirms
// from get_exchanges that the device read the right file whole, and at what block size, over the official MCP SDK.
// Run: dotnet run check-fetch.cs -- <case>
//   solution        the device fetches r1.cfg asking for 1,024-byte blocks; the check
//   got-the-file    the same fetch; are the device's bytes the served ones?
//   after-another   the device fetches r2.cfg, then r1.cfg; the check for r1.cfg
//   default         the device asks for no block size of its own; the check
//   no-options      the device sends no options at all; the check
//   missing         the device asks for r9.cfg, which is not served; the check
//   device-missing  the same fetch, from the device's side
//   never           no device fetches r5.cfg; the check
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Each TFTP datagram starts with a two-byte opcode whose first byte is always zero (RFC 1350, RFC 2347).
const int ReadRequestOpcode = 1;
const int DataOpcode = 3;
const int AcknowledgementOpcode = 4;
const int ErrorOpcode = 5;
const int OptionAcknowledgementOpcode = 6;

string scenario = args[0];

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: the stand-in TFTP server on a free port, holding four configs of 27 bytes in memory.
string[] devices = ["r1", "r2", "r3", "r5"];
Dictionary<string, string> configs = devices.ToDictionary(
    device => $"{device}.cfg",
    device => $"hostname {device}\ninterface eth0\n");
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "tftp://127.0.0.1:0" },
    ["files"] = configs,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string tftpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

switch (scenario)
{
    case "solution":
        await FetchAsync("r1.cfg", "--tftp-blksize", "1024");
        return await CheckAsync("r1.cfg");
    case "got-the-file":
        await FetchAsync("r1.cfg", "--tftp-blksize", "1024");
        bool isIdentical = File.ReadAllText("got.cfg") == configs["r1.cfg"];
        Console.WriteLine(isIdentical ? "identical" : "different");
        return 0;
    case "after-another":
        await FetchAsync("r2.cfg");
        await FetchAsync("r1.cfg", "--tftp-blksize", "1024");
        return await CheckAsync("r1.cfg");
    case "default":
        await FetchAsync("r2.cfg");
        return await CheckAsync("r2.cfg");
    case "no-options":
        await FetchAsync("r3.cfg", "--tftp-no-options");
        return await CheckAsync("r3.cfg");
    case "missing":
        await FetchAsync("r9.cfg");
        return await CheckAsync("r9.cfg");
    case "device-missing":
        JsonElement deviceRun = await FetchAsync("r9.cfg");
        JsonElement exitCode = deviceRun.GetProperty("exitCode");
        string errorText = deviceRun.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
        Console.WriteLine($"device: exit code {exitCode}, {errorText}");
        return 0;
    default:
        return await CheckAsync("r5.cfg");
}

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

// The device: curl-mcp's curl tool reads one file over TFTP into got.cfg, as the device's boot loader would.
async Task<JsonElement> FetchAsync(string fileName, params string[] tftpOptions)
{
    string[] curlArguments = ["-s", "-S", "-m", "10", "-o", "got.cfg", .. tftpOptions, tftpUrl + fileName];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}

// The check: waits, ten seconds at most in all, for each exchange to end, and reads the packets of each with
// get_exchanges until one is a read request for the file.
async Task<int> CheckAsync(string fileName)
{
    long afterSequence = 0;
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed < TimeSpan.FromSeconds(10))
    {
        JsonElement? nextEnded = await WaitForNextExchangeToEndAsync(afterSequence, waited);
        if (nextEnded is not JsonElement ended)
        {
            break;
        }

        afterSequence = ended.GetProperty("sequence").GetInt64();
        long exchangeId = ended.GetProperty("exchange_id").GetInt64();
        List<Packet> packets = await RecordedPacketsAsync(exchangeId);
        if (RequestedFileName(packets) != fileName)
        {
            continue;
        }

        return JudgeRead(fileName, packets);
    }

    Console.WriteLine($"{fileName}: never read");
    return 1;
}

// The event of the next TFTP exchange to end, or null when none ends within what is left of the ten seconds.
async Task<JsonElement?> WaitForNextExchangeToEndAsync(long afterSequence, Stopwatch waited)
{
    int millisecondsLeft = Math.Max(1, 10000 - (int)waited.ElapsedMilliseconds);
    CallToolResult result = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["scheme"] = "tftp",
        ["after_sequence"] = afterSequence,
        ["timeout_ms"] = millisecondsLeft,
    });
    JsonElement answer = result.StructuredContent!.Value;
    bool hasTimedOut = answer.TryGetProperty("timed_out", out JsonElement timedOut) && timedOut.GetBoolean();
    if (hasTimedOut)
    {
        return null;
    }

    return answer.GetProperty("event");
}

// Every TFTP exchange is binary, so each chunk is a base64 datagram: a two-byte opcode, then its fields.
async Task<List<Packet>> RecordedPacketsAsync(long exchangeId)
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_exchange_id"] = exchangeId - 1,
        ["max_exchanges"] = 1,
    });
    return recorded.StructuredContent!.Value
        .GetProperty("exchanges")[0]
        .GetProperty("chunks")
        .EnumerateArray()
        .Select(chunk => new Packet(
            IsSent: chunk.GetProperty("direction").GetString() == "sent",
            Bytes: Convert.FromBase64String(chunk.GetProperty("data").GetString()!)))
        .ToList();
}

// A read request is opcode 1, then the file name and the mode, each ending in a zero byte.
static string? RequestedFileName(List<Packet> packets)
{
    byte[]? readRequest = packets
        .Where(packet => !packet.IsSent)
        .Select(packet => packet.Bytes)
        .FirstOrDefault(bytes => Opcode(bytes) == ReadRequestOpcode);
    if (readRequest is null)
    {
        return null;
    }

    int nameEnd = Array.IndexOf(readRequest, (byte)0, 2);
    return Encoding.ASCII.GetString(readRequest, 2, nameEnd - 2);
}

static int JudgeRead(string fileName, List<Packet> packets)
{
    List<byte[]> sentPackets = packets
        .Where(packet => packet.IsSent)
        .Select(packet => packet.Bytes)
        .ToList();

    byte[]? errorPacket = sentPackets.FirstOrDefault(bytes => Opcode(bytes) == ErrorOpcode);
    if (errorPacket is not null)
    {
        Console.WriteLine($"{fileName}: asked for, not on the server (error {NumberField(errorPacket)})");
        return 1;
    }

    // A block sent again after a lost datagram counts once.
    List<byte[]> dataPackets = sentPackets
        .Where(bytes => Opcode(bytes) == DataOpcode)
        .DistinctBy(NumberField)
        .ToList();
    if (dataPackets.Count == 0)
    {
        Console.WriteLine($"{fileName}: asked for, no data sent");
        return 1;
    }

    int lastBlock = NumberField(dataPackets[^1]);
    bool isLastBlockAcknowledged = packets.Any(packet =>
        !packet.IsSent
        && Opcode(packet.Bytes) == AcknowledgementOpcode
        && NumberField(packet.Bytes) == lastBlock);

    int byteCount = dataPackets.Sum(bytes => bytes.Length - 4);
    string blockWord = dataPackets.Count == 1 ? "block" : "blocks";
    string acknowledgement = isLastBlockAcknowledged ? "all acknowledged" : "not all acknowledged";
    Console.WriteLine($"{fileName}: read, {byteCount} bytes in {dataPackets.Count} data {blockWord}, {acknowledgement}");
    Console.WriteLine(AgreedOptions(sentPackets));
    return isLastBlockAcknowledged ? 0 : 1;
}

// The option acknowledgement holds the options the server agreed, as name and value pairs ending in a zero byte.
static string AgreedOptions(List<byte[]> sentPackets)
{
    byte[]? optionAcknowledgement = sentPackets.FirstOrDefault(bytes => Opcode(bytes) == OptionAcknowledgementOpcode);
    if (optionAcknowledgement is null)
    {
        return "agreed: no options, 512 by default";
    }

    string[] fields = Encoding.ASCII
        .GetString(optionAcknowledgement, 2, optionAcknowledgement.Length - 2)
        .Split('\0');
    int blockSizeAt = Array.IndexOf(fields, "blksize");
    if (blockSizeAt < 0)
    {
        return "agreed: no options, 512 by default";
    }

    return $"agreed: blksize {fields[blockSizeAt + 1]}";
}

static int Opcode(byte[] packet) => packet[1];

// The two bytes after the opcode: a block number in data and acknowledgements, the error code in an error.
static int NumberField(byte[] packet) => packet[2] * 256 + packet[3];

record Packet(bool IsSent, byte[] Bytes);
