// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Copies a 64 MiB file served by Surl.Api straight to disk from Curl.Api's body stream, and
// checks the copy: its length, its SHA-256, and how much memory the program held while copying.
// Run: dotnet run stream-to-disk.cs [-- buffer]
//   (no argument) stream the body to a file, a buffer at a time
//   buffer        read the whole body into memory first, then write it
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Security.Cryptography;
using Curl.Api;
using Surl.Api;

const long Mebibyte = 1024 * 1024;
const long FileSize = 64 * Mebibyte;
bool shouldBufferWholeBody = args is ["buffer"];

await WriteServedFileAsync();

// The server serves the folder from disk.
var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, DataDirectory = "served" };
await using SurlServer server = await SurlServer.StartAsync(options);

var memory = new PeakMemory();
memory.Measure();
long heapBefore = memory.Highest;

await using (CurlClient client = CurlClient.Create())
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}large.bin");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    string contentLength = response.Headers.First(header => header.Key == "Content-Length").Value;
    Console.WriteLine($"{response.StatusCode}, Content-Length {contentLength}");

    await using Stream body = response.Body;
    await using FileStream file = File.Create("large.bin");
    if (shouldBufferWholeBody)
    {
        await CopyThroughMemoryAsync(body, file, memory);
    }
    else
    {
        await StreamToDiskAsync(body, file, memory);
    }
}

using (FileStream copy = File.OpenRead("large.bin"))
{
    string digest = Convert.ToHexStringLower(await SHA256.HashDataAsync(copy));
    Console.WriteLine($"written: {copy.Length} bytes, sha256 {digest[..16]}");
}

long mebibytesHeld = (memory.Highest - heapBefore) / Mebibyte;
string heldDescription = mebibytesHeld < 16 ? "under 16 MiB" : "16 MiB or more";
Console.WriteLine($"most memory held while copying: {heldDescription}");
Console.Error.WriteLine($"held {mebibytesHeld} MiB");
return 0;

// The large file, written to disk a block at a time so it is never whole in memory either.
static async Task WriteServedFileAsync()
{
    Directory.CreateDirectory("served");
    byte[] block = new byte[Mebibyte];
    using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    await using FileStream served = File.Create("served/large.bin");

    var seededRandom = new Random(1);
    for (long bytesWritten = 0; bytesWritten < FileSize; bytesWritten += block.Length)
    {
        seededRandom.NextBytes(block);
        hash.AppendData(block);
        await served.WriteAsync(block);
    }

    string digest = Convert.ToHexStringLower(hash.GetHashAndReset());
    Console.WriteLine($"served: {FileSize} bytes, sha256 {digest[..16]}");
}

// The way to avoid: the whole body in memory before a byte reaches the disk.
static async Task CopyThroughMemoryAsync(Stream body, FileStream file, PeakMemory memory)
{
    var wholeBody = new MemoryStream();
    await body.CopyToAsync(wholeBody);
    memory.Measure();
    wholeBody.Position = 0;
    await wholeBody.CopyToAsync(file);
}

// Straight to disk: one buffer, refilled from the body as the transfer delivers it.
static async Task StreamToDiskAsync(Stream body, FileStream file, PeakMemory memory)
{
    byte[] buffer = new byte[81920];
    long bytesCopied = 0;
    long nextMeasurementAt = 0;
    while (true)
    {
        int bytesRead = await body.ReadAsync(buffer);
        if (bytesRead == 0)
        {
            break;
        }

        await file.WriteAsync(buffer.AsMemory(0, bytesRead));
        bytesCopied += bytesRead;
        if (bytesCopied >= nextMeasurementAt)
        {
            memory.Measure();
            nextMeasurementAt += 8 * Mebibyte;
        }
    }
}

// The highest managed heap seen, each reading taken after a full garbage collection.
sealed class PeakMemory
{
    public long Highest { get; private set; }

    public void Measure()
    {
        long heapNow = GC.GetTotalMemory(forceFullCollection: true);
        Highest = Math.Max(Highest, heapNow);
    }
}
