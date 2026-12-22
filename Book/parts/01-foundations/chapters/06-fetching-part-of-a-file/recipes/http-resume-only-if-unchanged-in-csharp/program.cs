// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A download in two halves, with the served file replaced in between; the resume sends If-Range,
// so a changed file comes back whole instead of being spliced onto the first half.
// Run: dotnet run program.cs [-- <case>]
//   (none)       the file is replaced between the halves; the resume sends the ETag
//   unchanged    the file is left alone; the resume sends the ETag
//   no-if-range  the file is replaced; the resume sends Range alone
//   date         the server's clock stands still, so the replacement keeps the same Last-Modified;
//                the resume is tried with the date and with the ETag
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Text;
using Curl.Api;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "changed";
byte[] version1 = MakeVersion(1);
byte[] version2 = MakeVersion(2);

// The server, in process, with version 1 of the file. RecordExchanges keeps what each request carried.
var serverOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
if (scenario == "date")
{
    serverOptions.TimeProvider = new StoppedClock(DateTimeOffset.UtcNow);
}

serverOptions.Files["records.txt"] = version1;
await using SurlServer server = await SurlServer.StartAsync(serverOptions);
string fileUrl = $"{server.BoundUrl}records.txt";
await using CurlClient client = CurlClient.Create();

// The first half: bytes 0 to 99, standing in for a download that was interrupted. Keep its validators.
HttpAnswer firstHalf = await GetAsync(client, fileUrl, ("Range", "bytes=0-99"));
Console.WriteLine($"first half: {firstHalf.Status}, {firstHalf.Body.Length} bytes, ETag {(firstHalf.ETag is null ? "missing" : "kept")}");
byte[] localCopy = firstHalf.Body;

// The publisher replaces the file between the halves.
if (scenario != "unchanged")
{
    byte[] longerVersion2 = [.. version2, .. "version 2 line 10\n"u8];
    byte[] replacement = scenario == "date" ? longerVersion2 : version2;
    await server.Files.PutAsync("/records.txt", replacement);
}

if (scenario == "date")
{
    await CompareDateWithETagAsync(client, fileUrl, firstHalf);
    return 0;
}

// The second half: the rest, but only if the file is still the version the first half came from.
(string Name, string Value) range = ("Range", $"bytes={localCopy.Length}-");
(string Name, string Value) ifRange = ("If-Range", firstHalf.ETag!);
(string Name, string Value)[] resumeHeaders = scenario == "no-if-range" ? [range] : [range, ifRange];
HttpAnswer secondHalf = await GetAsync(client, fileUrl, resumeHeaders);
localCopy = secondHalf.Status switch
{
    206 => [.. localCopy, .. secondHalf.Body],   // the same version: append
    200 => secondHalf.Body,                      // a different version: the whole of it replaces the first half
    _ => throw new InvalidOperationException($"unexpected {secondHalf.Status}"),
};
Console.WriteLine($"second half: {secondHalf.Status}, {secondHalf.Body.Length} bytes");
Console.WriteLine($"result: {NameVersion(localCopy, version1, version2)}, {localCopy.Length} bytes");

// What the server received for the second half.
string everythingReceived = Encoding.ASCII.GetString(server.Exchanges[^1].Received.ToArray());
string lastRequest = everythingReceived[everythingReceived.LastIndexOf("GET ", StringComparison.Ordinal)..];
IEnumerable<string> conditionLines = lastRequest
    .Split("\r\n")
    .Where(line => line.StartsWith("Range:") || line.StartsWith("If-Range:"));
foreach (string line in conditionLines)
{
    string shownLine = line.StartsWith("If-Range:") ? "If-Range: <the ETag of the first half>" : line;
    Console.WriteLine($"server saw: {shownLine}");
}

return 0;

static byte[] MakeVersion(int version)
{
    IEnumerable<string> lines = Enumerable
        .Range(0, 10)
        .Select(i => $"version {version} line {i:00}\n");
    return Encoding.ASCII.GetBytes(string.Concat(lines));
}

// The same resume twice, once with the kept date and once with the kept ETag.
static async Task CompareDateWithETagAsync(CurlClient client, string fileUrl, HttpAnswer firstHalf)
{
    (string Name, string Value) range = ("Range", $"bytes={firstHalf.Body.Length}-");
    HttpAnswer byDate = await GetAsync(client, fileUrl, range, ("If-Range", firstHalf.LastModified!));
    HttpAnswer byETag = await GetAsync(client, fileUrl, range, ("If-Range", firstHalf.ETag!));
    bool isLastModifiedUnchanged = byDate.LastModified == firstHalf.LastModified;
    bool isETagUnchanged = byETag.ETag == firstHalf.ETag;
    Console.WriteLine($"Last-Modified unchanged: {isLastModifiedUnchanged}, ETag unchanged: {isETagUnchanged}");
    Console.WriteLine($"If-Range with the date: {byDate.Status}");
    Console.WriteLine($"If-Range with the ETag: {byETag.Status}");
}

static string NameVersion(byte[] localCopy, byte[] version1, byte[] version2)
{
    if (localCopy.SequenceEqual(version1))
    {
        return "version 1";
    }

    if (localCopy.SequenceEqual(version2))
    {
        return "version 2";
    }

    return "neither version";
}

static async Task<HttpAnswer> GetAsync(CurlClient client, string fileUrl, params (string Name, string Value)[] headers)
{
    var request = new CurlRequest(HttpMethod.Get, fileUrl)
    {
        Headers = [.. headers.Select(header => new KeyValuePair<string, string>(header.Name, header.Value))],
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    using var body = new MemoryStream();
    await using (Stream stream = response.Body)
    {
        await stream.CopyToAsync(body);
    }

    return new HttpAnswer(
        response.StatusCode,
        body.ToArray(),
        FindHeader(response, "ETag"),
        FindHeader(response, "Last-Modified"));
}

static string? FindHeader(CurlResponse response, string name)
{
    return response.Headers
        .Where(header => header.Key.Equals(name, StringComparison.OrdinalIgnoreCase))
        .Select(header => header.Value)
        .FirstOrDefault();
}

record HttpAnswer(int Status, byte[] Body, string? ETag, string? LastModified);

// A clock that does not move, so a rewrite gets the same Last-Modified as the file it replaces.
sealed class StoppedClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
