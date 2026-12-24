// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Fetches a 3,000-byte file from an in-process TFTP server with different block sizes, and reads from
// the server's recorded datagrams what the client asked for and what the server agreed to.
// Run: dotnet run block-size.cs [-- default|max|range|none|missing]
//   (no argument) block size 1024
//   default       no CurlTftpOptions at all
//   max           the largest block size, 65464
//   range         block sizes of 70000, 4 and -1, out of range three ways
//   none          NoOptions: no options in the request
//   missing       a file the server does not have
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

const int DataOpcode = 3;
const int ErrorOpcode = 5;

string scenario = args.Length > 0 ? args[0] : "1024";

if (scenario == "range")
{
    ShowOutOfRangeBlockSizes();
    return 0;
}

byte[] fileImage = RandomNumberGenerator.GetBytes(3000);
var options = new SurlServerOptions { ListenUrls = { "tftp://127.0.0.1:0" }, RecordExchanges = true };
options.Files["big.bin"] = fileImage;
await using SurlServer server = await SurlServer.StartAsync(options);

string fileName = scenario == "missing" ? "nope.bin" : "big.bin";
await FetchAndCompareAsync(server.BoundUrl, fileName, ChooseTftpOptions(scenario), fileImage);

await WaitForEveryExchangeToEndAsync(server);
ReportDatagrams(server.Exchanges.Single());
return 0;

// As curl --tftp-blksize does: too large is clamped, too small falls back to 512, negative throws.
static void ShowOutOfRangeBlockSizes()
{
    Console.WriteLine($"70000 -> {new CurlTftpOptions { BlockSize = 70000 }.BlockSize}");
    Console.WriteLine($"4 -> {new CurlTftpOptions { BlockSize = 4 }.BlockSize}");
    try
    {
        _ = new CurlTftpOptions { BlockSize = -1 };
    }
    catch (ArgumentOutOfRangeException)
    {
        Console.WriteLine("-1 -> ArgumentOutOfRangeException");
    }
}

static CurlTftpOptions? ChooseTftpOptions(string scenario) => scenario switch
{
    "1024" => new CurlTftpOptions { BlockSize = 1024 },
    "max" => new CurlTftpOptions { BlockSize = 65464 },
    "none" => new CurlTftpOptions { NoOptions = true },
    _ => null,
};

static async Task FetchAndCompareAsync(Uri serverUrl, string fileName, CurlTftpOptions? tftpOptions, byte[] fileImage)
{
    var request = new CurlRequest(HttpMethod.Get, $"{serverUrl}{fileName}") { Tftp = tftpOptions };
    await using CurlClient client = CurlClient.Create();
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        using var receivedBytes = new MemoryStream();
        await body.CopyToAsync(receivedBytes);

        bool isIdentical = receivedBytes.ToArray().AsSpan().SequenceEqual(fileImage);
        Console.WriteLine(isIdentical ? $"{receivedBytes.Length} bytes, identical" : "different");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{failure.Code} ({(int)failure.Code})");
    }
}

// The datagrams of the one exchange: each chunk is one datagram, and its first two bytes are the opcode.
static void ReportDatagrams(SurlExchangeRecord exchange)
{
    List<byte[]> datagrams = exchange.Chunks
        .Select(chunk => chunk.Bytes.ToArray())
        .ToList();

    byte[] request = datagrams[0];
    Console.WriteLine($"request: opcode {ReadOpcode(request)}, {Describe(request)}");

    byte[] reply = datagrams[1];
    Console.WriteLine($"reply: opcode {ReadOpcode(reply)}, {Describe(reply)}");

    int dataBlockCount = exchange.Chunks
        .Where(chunk => chunk.Direction == SurlExchangeDirection.Sent)
        .Count(chunk => ReadOpcode(chunk.Bytes.ToArray()) == DataOpcode);
    Console.WriteLine($"data blocks: {dataBlockCount}");
}

// Opcodes are two bytes, and every one TFTP defines fits in the second.
static int ReadOpcode(byte[] datagram) => datagram[1];

static int ReadBlockOrErrorNumber(byte[] datagram) => datagram[2] * 256 + datagram[3];

// A request's file name, mode and options, or an option acknowledgement's options, or a data block's number.
static string Describe(byte[] datagram)
{
    int opcode = ReadOpcode(datagram);
    if (opcode == DataOpcode)
    {
        return $"block {ReadBlockOrErrorNumber(datagram)}";
    }

    if (opcode == ErrorOpcode)
    {
        return $"error {ReadBlockOrErrorNumber(datagram)}";
    }

    string[] fields = Encoding.ASCII
        .GetString(datagram[2..])
        .Split('\0', StringSplitOptions.RemoveEmptyEntries);
    return string.Join(" ", fields);
}

// The server records an exchange a moment after the client has gone, so wait (at most 10 s) until
// every exchange it started has ended before reading the record.
static async Task WaitForEveryExchangeToEndAsync(SurlServer server)
{
    var startedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeStarted };
    var endedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded };
    var waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        bool hasEveryExchangeEnded = server.FindEvents(endedQuery).Count >= server.FindEvents(startedQuery).Count;
        if (hasEveryExchangeEnded)
        {
            return;
        }

        await Task.Delay(100);
    }
}
