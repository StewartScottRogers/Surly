// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves a device's config over TFTP from an in-process Surl.Api server, lets the device fetch it, and checks with
// FindExchanges that the server recorded the read, whole, and the block size it agreed.
// Run: dotnet run check-fetch.cs -- <case>
//   solution        the device fetches r1.cfg asking for 1,024-byte blocks; the check
//   got-the-file    the same fetch; are the device's bytes the served ones?
//   default         the device asks for no block size of its own; the check
//   no-options      the device sends no options at all; the check
//   missing         the device asks for r9.cfg, which is not served; the check
//   device-missing  the same fetch, from the device's side
//   never           no device fetches r5.cfg; the check
//   late-ack        a device that lets the server send block 1 twice before acknowledging it; the check
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

// Each TFTP datagram starts with a two-byte opcode (RFC 1350, RFC 2347).
const int ReadRequestOpcode = 1;
const int DataOpcode = 3;
const int AcknowledgementOpcode = 4;
const int ErrorOpcode = 5;
const int OptionAcknowledgementOpcode = 6;

string scenario = args[0];

// The stand-in TFTP server, in memory, with four configs of 27 bytes. RecordExchanges keeps every packet.
var options = new SurlServerOptions
{
    ListenUrls = { "tftp://127.0.0.1:0" },
    RecordExchanges = true,
};
string[] devices = ["r1", "r2", "r3", "r5"];
foreach (string device in devices)
{
    options.Files[$"{device}.cfg"] = Encoding.ASCII.GetBytes($"hostname {device}\ninterface eth0\n");
}

await using SurlServer server = await SurlServer.StartAsync(options);
string tftpUrl = server.BoundUrl.ToString();

switch (scenario)
{
    case "solution":
        await FetchAsync("r1.cfg", new CurlTftpOptions { BlockSize = 1024 });
        return await CheckAsync("r1.cfg");
    case "got-the-file":
        byte[] fetched = await FetchAsync("r1.cfg", new CurlTftpOptions { BlockSize = 1024 });
        bool isIdentical = fetched.AsSpan().SequenceEqual(options.Files["r1.cfg"]);
        Console.WriteLine(isIdentical ? "identical" : "different");
        return 0;
    case "default":
        await FetchAsync("r2.cfg", null);
        return await CheckAsync("r2.cfg");
    case "no-options":
        await FetchAsync("r3.cfg", new CurlTftpOptions { NoOptions = true });
        return await CheckAsync("r3.cfg");
    case "missing":
        await FetchIgnoringRefusalAsync("r9.cfg");
        return await CheckAsync("r9.cfg");
    case "device-missing":
        return await FetchAsTheDeviceSeesItAsync("r9.cfg");
    case "late-ack":
        await FetchAcknowledgingLateAsync("r1.cfg");
        return await CheckAsync("r1.cfg");
    default:
        return await CheckAsync("r5.cfg");
}

// The device: reads one file over TFTP, as its boot loader would, at the block size it asks for.
async Task<byte[]> FetchAsync(string fileName, CurlTftpOptions? tftpOptions)
{
    var request = new CurlRequest(HttpMethod.Get, tftpUrl + fileName) { Tftp = tftpOptions };
    using var ceiling = new CancellationTokenSource(TimeSpan.FromSeconds(10));

    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(request, ceiling.Token);
    await using Stream body = response.Body;
    using var copy = new MemoryStream();
    await body.CopyToAsync(copy, ceiling.Token);
    return copy.ToArray();
}

// The check judges what the server recorded, so the device's own failure is not the test's concern here.
async Task FetchIgnoringRefusalAsync(string fileName)
{
    try
    {
        await FetchAsync(fileName, null);
    }
    catch (CurlException)
    {
    }
}

async Task<int> FetchAsTheDeviceSeesItAsync(string fileName)
{
    try
    {
        await FetchAsync(fileName, null);
        return 0;
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"device: curl code {(int)failure.Code} {failure.Code}");
        return (int)failure.Code;
    }
}

// A hand-made device on a bare socket: a read request, silence until the data comes again, then the
// acknowledgement of block 1.
async Task FetchAcknowledgingLateAsync(string fileName)
{
    using var device = new UdpClient(0, AddressFamily.InterNetwork);
    byte[] readRequest = [0, ReadRequestOpcode, .. Encoding.ASCII.GetBytes(fileName), 0, .. "octet"u8, 0];
    await device.SendAsync(readRequest, new IPEndPoint(IPAddress.Loopback, server.BoundUrl.Port));

    using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
    await device.ReceiveAsync(limit.Token);
    UdpReceiveResult sentAgain = await device.ReceiveAsync(limit.Token);
    byte[] acknowledgeBlockOne = [0, AcknowledgementOpcode, 0, 1];
    await device.SendAsync(acknowledgeBlockOne, sentAgain.RemoteEndPoint);
}

// The check: waits, at most ten seconds, for a finished TFTP exchange whose read request names the file, then reads
// the packets the server recorded for it.
async Task<int> CheckAsync(string fileName)
{
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed < TimeSpan.FromSeconds(10))
    {
        int? verdict = JudgeRecordedRead(fileName);
        if (verdict is int exitCode)
        {
            return exitCode;
        }

        await Task.Delay(200);
    }

    Console.WriteLine($"{fileName}: never read");
    return 1;
}

// 0 or 1 once the server has recorded a finished read of the file, or null while there is none yet.
int? JudgeRecordedRead(string fileName)
{
    SurlExchangeRecord? read = LastFinishedReadOf(fileName);
    if (read is null)
    {
        return null;
    }

    List<byte[]> sentPackets = PacketsOf(read, SurlExchangeDirection.Sent);
    List<byte[]> receivedPackets = PacketsOf(read, SurlExchangeDirection.Received);

    byte[]? errorPacket = sentPackets.FirstOrDefault(packet => Opcode(packet) == ErrorOpcode);
    if (errorPacket is not null)
    {
        Console.WriteLine($"{fileName}: asked for, not on the server (error {NumberField(errorPacket)})");
        return 1;
    }

    // A block the server had to send again is recorded again; count each block number once.
    List<byte[]> dataPackets = sentPackets
        .Where(packet => Opcode(packet) == DataOpcode)
        .DistinctBy(NumberField)
        .ToList();
    List<ushort> acknowledgedBlocks = receivedPackets
        .Where(packet => Opcode(packet) == AcknowledgementOpcode)
        .Select(NumberField)
        .ToList();
    bool isLastBlockAcknowledged = dataPackets.Count > 0 && acknowledgedBlocks.Contains(NumberField(dataPackets[^1]));
    if (!isLastBlockAcknowledged)
    {
        return null;
    }

    int byteCount = dataPackets.Sum(packet => packet.Length - 4);
    string blockWord = dataPackets.Count == 1 ? "block" : "blocks";
    Console.WriteLine($"{fileName}: read, {byteCount} bytes in {dataPackets.Count} data {blockWord}, all acknowledged");
    Console.WriteLine(AgreedOptions(sentPackets));
    return 0;
}

SurlExchangeRecord? LastFinishedReadOf(string fileName)
{
    HashSet<long?> endedExchangeIds = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded, Scheme = "tftp" })
        .Select(ended => ended.ExchangeId)
        .ToHashSet();
    return server
        .FindExchanges(new SurlEventQuery { Scheme = "tftp" })
        .LastOrDefault(exchange => endedExchangeIds.Contains(exchange.ExchangeId) && RequestedFileName(exchange) == fileName);
}

// Each chunk is one datagram.
static List<byte[]> PacketsOf(SurlExchangeRecord exchange, SurlExchangeDirection direction)
{
    return exchange.Chunks
        .Where(chunk => chunk.Direction == direction)
        .Select(chunk => chunk.Bytes.ToArray())
        .ToList();
}

// The option acknowledgement holds the options the server agreed, as name and value pairs ending in a zero byte.
static string AgreedOptions(List<byte[]> sentPackets)
{
    byte[]? optionAcknowledgement = sentPackets.FirstOrDefault(packet => Opcode(packet) == OptionAcknowledgementOpcode);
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

static int Opcode(byte[] packet) => packet.Length >= 2 ? BinaryPrimitives.ReadUInt16BigEndian(packet) : -1;

// The two bytes after the opcode: a block number in data and acknowledgements, the error code in an error.
static ushort NumberField(byte[] packet) => BinaryPrimitives.ReadUInt16BigEndian(packet.AsSpan(2));

// A read request is opcode 1, then the file name and the mode, each ending in a zero byte.
static string? RequestedFileName(SurlExchangeRecord exchange)
{
    byte[]? readRequest = PacketsOf(exchange, SurlExchangeDirection.Received)
        .FirstOrDefault(packet => Opcode(packet) == ReadRequestOpcode);
    if (readRequest is null)
    {
        return null;
    }

    int nameEnd = Array.IndexOf(readRequest, (byte)0, 2);
    return Encoding.ASCII.GetString(readRequest, 2, nameEnd - 2);
}
