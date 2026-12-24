// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run upload.cs -- SCENARIO`.
//   stored (the default), read-back, overwrite, several-blocks, several-blocks-read-back, no-subfolders,
//   no-dot-files, uploads-off, uploads-off-error-two, uploads-off-nothing-kept, over-the-limit, over-the-limit-kept-nothing
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "stored";
bool areUploadsOff = scenario.StartsWith("uploads-off");
bool hasSizeLimit = scenario.StartsWith("over-the-limit");

// One TFTP server in-process. Uploads are on, except for the uploads-off scenarios; the over-the-limit ones add a size limit.
var options = new SurlServerOptions
{
    ListenUrls = { "tftp://127.0.0.1:0" },
    AllowUploads = !areUploadsOff,
    MaxFileSize = hasSizeLimit ? 1000 : null,
    RecordExchanges = true,
};
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();

byte[] config = "hostname r1\n"u8.ToArray();
byte[] bigFile = Enumerable.Repeat((byte)'a', 1300).ToArray();

Task scenarioRun = scenario switch
{
    "stored" => UploadAndShowStoredAsync(),
    "read-back" => UploadAndReadBackAsync(),
    "overwrite" => OverwriteAndShowStoredAsync(),
    "several-blocks" => UploadSeveralBlocksAsync(),
    "several-blocks-read-back" => UploadSeveralBlocksAndReadBackAsync(),
    "no-subfolders" => ShowUploadAsync("configs/r1.cfg", config),
    "no-dot-files" => ShowUploadAsync(".hidden", config),
    "uploads-off" => ShowUploadAsync("router.cfg", config),
    "uploads-off-error-two" => ShowErrorPacketAsync(),
    "uploads-off-nothing-kept" => UploadAndShowReadRefusedAsync(),
    "over-the-limit" => ShowUploadAsync("big.bin", bigFile),
    "over-the-limit-kept-nothing" => UploadAndShowNothingStoredAsync(),
    _ => Task.CompletedTask,
};
await scenarioRun;
return 0;

async Task UploadAndShowStoredAsync()
{
    Console.WriteLine($"put: {await UploadAsync("router.cfg", config)}");
    Console.Write($"stored: {await ReadStoredAsync("router.cfg")}");
}

async Task UploadAndReadBackAsync()
{
    await UploadAsync("router.cfg", config);
    byte[] readBack = (await DownloadAsync("router.cfg"))!;
    Console.Write($"read: {Encoding.ASCII.GetString(readBack)}");
}

async Task OverwriteAndShowStoredAsync()
{
    await UploadAsync("router.cfg", config);
    await UploadAsync("router.cfg", "hostname r2\n"u8.ToArray());
    Console.Write($"stored: {await ReadStoredAsync("router.cfg")}");
}

async Task UploadSeveralBlocksAsync()
{
    Console.WriteLine($"put: {await UploadAsync("big.bin", bigFile)}");
    SurlFileContents stored = await server.Files.ReadAsync("/big.bin");
    Console.WriteLine($"stored: {stored.Bytes.Length} bytes");
}

async Task UploadSeveralBlocksAndReadBackAsync()
{
    await UploadAsync("big.bin", bigFile);
    byte[] readBack = (await DownloadAsync("big.bin"))!;
    Console.WriteLine($"read: {readBack.Length} bytes");
}

async Task ShowUploadAsync(string name, byte[] body)
{
    Console.WriteLine($"put: {await UploadAsync(name, body)}");
}

async Task UploadAndShowReadRefusedAsync()
{
    await UploadAsync("router.cfg", config);
    bool wasReadRefused = await DownloadAsync("router.cfg") is null;
    Console.WriteLine($"read: {wasReadRefused}");
}

async Task UploadAndShowNothingStoredAsync()
{
    await UploadAsync("big.bin", bigFile);
    Console.WriteLine($"stored: {await ReadStoredAsync("big.bin")}");
}

async Task ShowErrorPacketAsync()
{
    await UploadAsync("router.cfg", config);
    byte[] errorPacket = await WaitForErrorPacketAsync();
    int errorCode = errorPacket[2] * 256 + errorPacket[3];
    Console.WriteLine($"server sent: opcode {errorPacket[1]}, error {errorCode}");
}

// curl -T: a PUT with a body to a tftp:// URL is a TFTP write. The answer is the code that refused it, or "ok".
async Task<string> UploadAsync(string name, byte[] body)
{
    var request = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}{name}") { Body = body };
    try
    {
        await client.SendAsync(request, CancellationToken.None);
        return "ok";
    }
    catch (CurlException refusal)
    {
        return $"{refusal.Code} ({(int)refusal.Code})";
    }
}

// A read: the file's bytes, or null when the server refused it.
async Task<byte[]?> DownloadAsync(string name)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{name}");
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        using var buffer = new MemoryStream();
        await body.CopyToAsync(buffer);
        return buffer.ToArray();
    }
    catch (CurlException)
    {
        return null;
    }
}

// What the server holds under a name, read from its store; any failure to read means it holds nothing.
async Task<string> ReadStoredAsync(string name)
{
    try
    {
        SurlFileContents stored = await server.Files.ReadAsync("/" + name);
        return Encoding.ASCII.GetString(stored.Bytes.Span);
    }
    catch (Exception)
    {
        return "(nothing)";
    }
}

// The record can trail the client by a moment, so look again until the error packet is there, for up to 10 s.
async Task<byte[]> WaitForErrorPacketAsync()
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (!SentDatagrams().Any(IsErrorPacket) && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
    }

    return SentDatagrams().Single(IsErrorPacket);
}

// The datagrams the server has sent so far in its one exchange.
byte[][] SentDatagrams()
{
    return server.Exchanges
        .SelectMany(exchange => exchange.Chunks)
        .Where(chunk => chunk.Direction == SurlExchangeDirection.Sent)
        .Select(chunk => chunk.Bytes.ToArray())
        .ToArray();
}

// A TFTP error packet is opcode 5, in its second byte, then a two-byte error code.
static bool IsErrorPacket(byte[] datagram) => datagram[1] == 5;
