// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Streams a 16 MiB download to disk, hashing it as it arrives, and compares the hash with the
// SHA-256 of the file the server stores.
// Run: dotnet run stream-and-hash.cs -- <case>
//   whole    the server sends the whole file (the default)
//   dropped  the server drops the connection after 1,000,000 bytes
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Security.Cryptography;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

const int OneMebibyte = 1024 * 1024;

string caseName = args.Length > 0 ? args[0] : "whole";

// The server: 16 MiB of seeded random bytes in memory, and a small file to warm up on.
byte[] originalBytes = new byte[16 * OneMebibyte];
new Random(7).NextBytes(originalBytes);
var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
options.Files["warm-up.txt"] = "ready\n"u8.ToArray();
options.Files["big.bin"] = originalBytes;
await using SurlServer server = await SurlServer.StartAsync(options);

// The first request in a process sets the engine up, which takes a few seconds: get it out of the way.
await WarmUpTheEngineAsync(server);

if (caseName == "dropped")
{
    // From now on every new connection is dropped once 1,000,000 bytes have been sent on it.
    server.Faults.Add(SurlFault.DropConnection() with { AfterBytes = 1_000_000 });
}

// Timeout bounds the whole transfer, body included: a break the client is never told of still ends, as a CurlException.
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Timeout = TimeSpan.FromSeconds(15) });
long heapBefore = GC.GetTotalMemory(true);
using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}big.bin"), CancellationToken.None);
StreamedDownload download = await StreamToFileAndHashAsync(response, hash, heapBefore);

long heapGrowth = Math.Max(download.HeapPeak, GC.GetTotalMemory(true)) - heapBefore;
string streamedHash = Convert.ToHexStringLower(hash.GetHashAndReset());

// The server's own copy, hashed for comparison.
SurlFileContents storedFile = await server.Files.ReadAsync("/big.bin");
string storedHash = Convert.ToHexStringLower(SHA256.HashData(storedFile.Bytes.Span));
bool isSameHash = streamedHash == storedHash;
bool didDownloadFail = download.FailureName is not null;

Console.WriteLine($"status: {response.StatusCode}");
if (didDownloadFail)
{
    bool isShortOfTheFile = download.ReceivedBytes < storedFile.ByteCount;
    Console.WriteLine($"failed: {download.FailureName} after fewer than {storedFile.ByteCount} bytes: {YesOrNo(isShortOfTheFile)}");
}
else
{
    Console.WriteLine($"received: {download.ReceivedBytes} bytes");
}

Console.WriteLine($"same SHA-256 as the server's copy: {YesOrNo(isSameHash)}");
Console.WriteLine($"heap grew by less than 4 MiB: {YesOrNo(heapGrowth < 4 * OneMebibyte)}");

// Keep the file only when it matches; a partial or wrong download is removed, never left to be trusted.
if (didDownloadFail || !isSameHash)
{
    File.Delete("big.bin.part");
    Console.WriteLine("removed big.bin.part");
    return 1;
}

File.Move("big.bin.part", "big.bin", overwrite: true);
Console.WriteLine("kept as big.bin");
return 0;

static async Task WarmUpTheEngineAsync(SurlServer server)
{
    await using CurlClient warmUpClient = CurlClient.Create();
    var warmUpRequest = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}warm-up.txt");
    CurlResponse warmUpResponse = await warmUpClient.SendAsync(warmUpRequest, CancellationToken.None);
    await using (warmUpResponse.Body) { }
}

// Each block read from the body goes to the file and into the hash, so the whole file is never in memory.
static async Task<StreamedDownload> StreamToFileAndHashAsync(CurlResponse response, IncrementalHash hash, long heapBefore)
{
    long receivedBytes = 0;
    long heapPeak = heapBefore;
    await using Stream body = response.Body;
    await using FileStream partFile = File.Create("big.bin.part");
    byte[] block = new byte[81920];
    try
    {
        int bytesRead = await body.ReadAsync(block);
        while (bytesRead > 0)
        {
            hash.AppendData(block, 0, bytesRead);
            await partFile.WriteAsync(block.AsMemory(0, bytesRead));
            receivedBytes += bytesRead;

            // At each mebibyte, collect and look at the heap while the transfer is still running.
            bool hasCrossedAMebibyte = receivedBytes % OneMebibyte < bytesRead;
            if (hasCrossedAMebibyte)
            {
                heapPeak = Math.Max(heapPeak, GC.GetTotalMemory(true));
            }

            bytesRead = await body.ReadAsync(block);
        }
    }
    catch (CurlException exception)
    {
        return new StreamedDownload(receivedBytes, heapPeak, exception.GetType().Name);
    }

    return new StreamedDownload(receivedBytes, heapPeak, FailureName: null);
}

static string YesOrNo(bool answer) => answer ? "yes" : "no";

record StreamedDownload(long ReceivedBytes, long HeapPeak, string? FailureName);
