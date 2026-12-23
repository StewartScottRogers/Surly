// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Fetches a file as byte ranges at once with one CurlClient, joins them in order and compares
// the result with the original, then reads from the server's record the ranges it received.
// Run: dotnet run segments.cs [-- <segments> [slow | past-the-end]]
//   <segments>     how many ranges to fetch at once (default 4)
//   slow           the server holds every request 1 s, so the ranges are all in flight together
//   past-the-end   ask for one range that starts after the last byte instead
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Security.Cryptography;
using System.Text;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

int segmentCount = args.Length > 0 ? int.Parse(args[0]) : 4;
string mode = args.Length > 1 ? args[1] : "";

// The server: 1,000,000 bytes that are the same on every run, every exchange recorded.
byte[] original = new byte[1_000_000];
new Random(2026).NextBytes(original);
var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
options.Files["big.bin"] = original;
if (mode == "slow")
{
    options.Faults.Add(SurlFault.Delay(TimeSpan.FromSeconds(1)) with { Stage = FaultStage.Command });
}

await using SurlServer server = await SurlServer.StartAsync(options);
string fileUrl = $"{server.BoundUrl}big.bin";
await using CurlClient client = CurlClient.Create();

if (mode == "past-the-end")
{
    await ShowTheRefusalOfARangePastTheEndAsync();
    return 0;
}

// The size, from a HEAD request; this also pays the first request's one-time set-up.
CurlResponse head = await client.SendAsync(new CurlRequest(HttpMethod.Head, fileUrl), CancellationToken.None);
await head.Body.DisposeAsync();
long fileSize = long.Parse(Header(head, "Content-Length"));
long segmentLength = (fileSize + segmentCount - 1) / segmentCount;

// One request per range, all started together; each copies its bytes to its place in the result.
byte[] joined = new byte[fileSize];
string[] segmentReports = await Task.WhenAll(Enumerable.Range(0, segmentCount).Select(FetchSegmentAsync));
foreach (string report in segmentReports)
{
    Console.WriteLine(report);
}

bool isIdentical = SHA256.HashData(joined).SequenceEqual(SHA256.HashData(original));
string verdict = isIdentical ? "identical" : "differs";
Console.WriteLine($"joined: {joined.Length} bytes, {verdict}");

List<List<string>> rangeLinesPerConnection = await WaitForTheRangesTheServerReceivedAsync();
IEnumerable<string> receivedRangeLines = rangeLinesPerConnection
    .SelectMany(rangeLines => rangeLines)
    .OrderBy(FirstByteOf);
foreach (string rangeLine in receivedRangeLines)
{
    Console.WriteLine($"server received {rangeLine}");
}

Console.WriteLine($"connections that carried a range: {rangeLinesPerConnection.Count}");
return isIdentical ? 0 : 1;

async Task ShowTheRefusalOfARangePastTheEndAsync()
{
    var request = new CurlRequest(HttpMethod.Get, fileUrl) { Headers = [new("Range", "bytes=2000000-2999999")] };
    CurlResponse refused = await client.SendAsync(request, CancellationToken.None);
    await refused.Body.DisposeAsync();
    Console.WriteLine($"{refused.StatusCode} {refused.ReasonPhrase}, Content-Range {Header(refused, "Content-Range")}");
}

async Task<string> FetchSegmentAsync(int index)
{
    long firstByte = index * segmentLength;
    long lastByte = Math.Min(firstByte + segmentLength, fileSize) - 1;
    var request = new CurlRequest(HttpMethod.Get, fileUrl) { Headers = [new("Range", $"bytes={firstByte}-{lastByte}")] };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);

    await using Stream body = response.Body;
    var segmentBytes = new MemoryStream();
    await body.CopyToAsync(segmentBytes);
    segmentBytes.ToArray().CopyTo(joined, firstByte);
    return $"{response.StatusCode} {Header(response, "Content-Range")}, {segmentBytes.Length} bytes";
}

// The server's side: the Range header of every request it received, and how many connections carried them.
// The record can trail the answers by a moment: look again until every range is there, for up to 10 s.
async Task<List<List<string>>> WaitForTheRangesTheServerReceivedAsync()
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    List<List<string>> rangeLinesPerConnection = RangeLinesPerConnection();
    while (rangeLinesPerConnection.Sum(rangeLines => rangeLines.Count) < segmentCount && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        rangeLinesPerConnection = RangeLinesPerConnection();
    }

    return rangeLinesPerConnection;
}

// For HTTP an exchange is one connection; only those that carried a Range header count.
List<List<string>> RangeLinesPerConnection() => server.Exchanges
    .Select(exchange => RangeLinesIn(exchange.Received))
    .Where(rangeLines => rangeLines.Count > 0)
    .ToList();

static List<string> RangeLinesIn(byte[] received) => Encoding.ASCII.GetString(received)
    .Split("\r\n")
    .Where(line => line.StartsWith("Range: "))
    .ToList();

// "Range: bytes=" is 13 characters; the first byte runs from there to the hyphen.
static long FirstByteOf(string rangeLine) => long.Parse(rangeLine[13..rangeLine.IndexOf('-')]);

static string Header(CurlResponse response, string name) => response.Headers
    .First(header => header.Key.Equals(name, StringComparison.OrdinalIgnoreCase))
    .Value;
