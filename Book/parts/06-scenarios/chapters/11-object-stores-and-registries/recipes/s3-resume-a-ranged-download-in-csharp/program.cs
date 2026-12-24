// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# test of a downloader that fetches an S3 object in byte ranges and, when a connection is cut
// mid-range, asks only for the bytes it is missing. Surl.Api serves the bucket and cuts every
// connection after 1,500,000 bytes; Curl.Api signs each ranged get. server.pem and server.key are in
// the folder.
// Run: dotnet run program.cs [-- <case>]
//   range    bytes 0-1999999, cut and resumed (the default)
//   whole    both halves of the object, joined and compared with it
//   short    a range of 1,000,000 bytes, under the cut
//   refused  a range signed with a wrong secret
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Security.Cryptography;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "range";
const int MostTries = 5;
const int PartialContent = 206;

// big.bin: 4,000,000 random bytes in the bucket media. The server closes every connection once it has
// sent 1,500,000 bytes on it, the response head included.
byte[] wholeObject = RandomNumberGenerator.GetBytes(4_000_000);
var options = new SurlServerOptions
{
    ListenUrls = { "s3://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    Accounts = { new SurlAccount("AKIAIOSFODNN7EXAMPLE", "s3cret") },
    Faults = { SurlFault.DropConnection() with { AfterBytes = 1_500_000, Close = FaultClose.Graceful } },
    RecordExchanges = true,
};
options.Files["media/big.bin"] = wholeObject;
await using SurlServer server = await SurlServer.StartAsync(options);

// The bucket's own host name, sent to the local port; SigV4 signing; the test certificate trusted.
// The timeout bounds every try, the body included.
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Timeout = TimeSpan.FromSeconds(30) });
var routeToTheServer = new CurlNetworkOptions { ConnectTo = [$"::127.0.0.1:{server.BoundUrl.Port}"] };
var trustTheServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = File.ReadAllBytes("server.pem") },
};
string secret = scenario == "refused" ? "wrong" : "s3cret";
int cutConnections = 0;

switch (scenario)
{
    case "whole":
        await FetchBothHalvesAsync();
        break;
    case "short":
        await GetRangeAsync(1_000_000, 1_999_999, new MemoryStream());
        break;
    default:
        await FetchTheFirstHalfAsync();
        ShowTheCutsTheServerCounted();
        break;
}

return 0;

async Task FetchBothHalvesAsync()
{
    var joined = new MemoryStream();
    await GetRangeAsync(0, 1_999_999, joined);
    await GetRangeAsync(2_000_000, 3_999_999, joined);
    bool isTheWholeObject = joined.ToArray().AsSpan().SequenceEqual(wholeObject);
    Console.WriteLine($"object whole: {YesOrNo(isTheWholeObject)}");
}

async Task FetchTheFirstHalfAsync()
{
    var firstHalf = new MemoryStream();
    bool isWhole = await GetRangeAsync(0, 1_999_999, firstHalf);
    if (!isWhole)
    {
        return;
    }

    bool isTheObjectsFirstHalf = firstHalf.ToArray().AsSpan().SequenceEqual(wholeObject.AsSpan(0, 2_000_000));
    Console.WriteLine($"matches the object: {YesOrNo(isTheObjectsFirstHalf)}");
}

// The server's own account: one fault_applied event, a drop, for each cut connection.
void ShowTheCutsTheServerCounted()
{
    List<FaultAppliedEvent> drops = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.FaultApplied })
        .OfType<FaultAppliedEvent>()
        .ToList();
    bool areAllDrops = drops.All(d => d.Kind == FaultKind.Drop);
    Console.WriteLine($"fault events: {drops.Count} for {cutConnections} cut connections, all Drop: {areAllDrops}");
}

// The downloader: bytes first..last into the stream. After a try that ends short it asks only for the
// bytes after those it holds; at most 5 tries. An answer other than 206 is not a cut: it stops there.
async Task<bool> GetRangeAsync(long first, long last, MemoryStream destination)
{
    long lengthBefore = destination.Length;
    long bytesFetched = 0;
    for (int tryNumber = 0; tryNumber < MostTries; tryNumber++)
    {
        long from = first + destination.Length - lengthBefore;
        if (from > last)
        {
            break;
        }

        long? bytesThisTry = await FetchOnceAsync(from, last, destination);
        if (bytesThisTry is null)
        {
            return false;
        }

        bytesFetched += bytesThisTry.Value;
    }

    bool isWhole = first + destination.Length - lengthBefore > last;
    string outcome = isWhole ? $"fetched {bytesFetched} bytes for a range of {last - first + 1}" : "gave up";
    Console.WriteLine(outcome);
    return isWhole;
}

// One try: the bytes it received, whether it completed or was cut, or null when the answer was not 206.
async Task<long?> FetchOnceAsync(long from, long last, MemoryStream destination)
{
    var request = new CurlRequest(HttpMethod.Get, "https://media.s3.us-east-1.amazonaws.com/big.bin")
    {
        Network = routeToTheServer,
        Tls = trustTheServerCertificate,
        Authentication = new CurlAuthenticationOptions
        {
            UserName = "AKIAIOSFODNN7EXAMPLE",
            Password = secret,
            AwsSigV4 = "aws:amz:us-east-1:s3",
        },
        Headers = [new("Range", $"bytes={from}-{last}")],
    };
    long bytesReceived = 0;
    int status = 0;
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        status = response.StatusCode;
        await using Stream body = response.Body;
        if (status != PartialContent)
        {
            Console.WriteLine($"bytes={from}-{last}: {status}, stopped");
            return null;
        }

        byte[] buffer = new byte[65_536];
        int bytesRead;
        while ((bytesRead = await body.ReadAsync(buffer)) > 0)
        {
            destination.Write(buffer, 0, bytesRead);
            bytesReceived += bytesRead;
        }

        Console.WriteLine($"bytes={from}-{last}: {status}, {bytesReceived} bytes, complete");
    }
    catch (CurlException failure)
    {
        // A cut connection: the bytes that arrived before it are kept, and the next try starts after them.
        cutConnections++;
        Console.WriteLine($"bytes={from}-{last}: {status}, {bytesReceived} bytes, then CurlException {(int)failure.Code} {failure.Code}");
    }

    return bytesReceived;
}

string YesOrNo(bool answer) => answer ? "yes" : "no";
