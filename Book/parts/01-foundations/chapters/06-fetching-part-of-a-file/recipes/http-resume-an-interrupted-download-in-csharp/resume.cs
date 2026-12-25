// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Resumes a partial download from the length of the file it left, and checks the joined file.
// Run: dotnet run resume.cs -- [mode [file]]
//   mode   resume (the default): a Range request from the end of the file
//          if-range: the same, with If-Range set to the Last-Modified date of a HEAD request
//          if-range-old: the same, with If-Range set to an old date, as if the file had changed since
//   file   the partial file (dl/records.txt by default); the program writes it back in full
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Surl.Api;

string mode = args.Length > 0 ? args[0] : "resume";
string partialFilePath = args.Length > 1 ? args[1] : "dl/records.txt";

// The original: 300 bytes, thirty lines of ten, served from memory on a free port.
IEnumerable<string> records = Enumerable
    .Range(0, 30)
    .Select(i => $"record {i:00}\n");
byte[] original = Encoding.ASCII.GetBytes(string.Concat(records));
var serverOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
serverOptions.Files["records.txt"] = original;
await using SurlServer server = await SurlServer.StartAsync(serverOptions);
await using CurlClient client = CurlClient.Create();
string fileUrl = $"{server.BoundUrl}records.txt";

// The offset is the length of what is already on disk.
long lengthOnDisk = File.Exists(partialFilePath) ? new FileInfo(partialFilePath).Length : 0;
Console.WriteLine($"partial: {lengthOnDisk} bytes");

List<KeyValuePair<string, string>> headers = await BuildResumeHeadersAsync(client, fileUrl, mode, lengthOnDisk);
DownloadAnswer download = await DownloadAsync(client, fileUrl, headers);
await SaveAndReportAsync(partialFilePath, download, lengthOnDisk);

// The check: the file on disk against what the server holds.
byte[] joined = await File.ReadAllBytesAsync(partialFilePath);
bool isIdentical = joined.AsSpan().SequenceEqual(original);
Console.WriteLine($"file: {joined.Length} bytes, identical to the original: {(isIdentical ? "yes" : "no")}");
return isIdentical ? 0 : 1;

static async Task<List<KeyValuePair<string, string>>> BuildResumeHeadersAsync(
    CurlClient client, string fileUrl, string mode, long lengthOnDisk)
{
    var headers = new List<KeyValuePair<string, string>>();
    if (lengthOnDisk > 0)
    {
        headers.Add(new("Range", $"bytes={lengthOnDisk}-"));
    }

    if (mode == "if-range")
    {
        // The date a first download would have saved: the file's Last-Modified.
        CurlResponse head = await client.SendAsync(new CurlRequest(HttpMethod.Head, fileUrl), CancellationToken.None);
        string lastModified = head.Headers
            .First(header => header.Key.Equals("Last-Modified", StringComparison.OrdinalIgnoreCase))
            .Value;
        headers.Add(new("If-Range", lastModified));
    }

    if (mode == "if-range-old")
    {
        headers.Add(new("If-Range", "Wed, 01 Jan 2020 00:00:00 GMT"));
    }

    return headers;
}

static async Task<DownloadAnswer> DownloadAsync(CurlClient client, string fileUrl, List<KeyValuePair<string, string>> headers)
{
    var request = new CurlRequest(HttpMethod.Get, fileUrl) { Headers = headers };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    string? contentRange = response.Headers
        .FirstOrDefault(header => header.Key.Equals("Content-Range", StringComparison.OrdinalIgnoreCase))
        .Value;

    await using Stream body = response.Body;
    using var buffer = new MemoryStream();
    await body.CopyToAsync(buffer);
    return new DownloadAnswer(response.StatusCode, response.ReasonPhrase, contentRange, buffer.ToArray());
}

static async Task SaveAndReportAsync(string partialFilePath, DownloadAnswer download, long lengthOnDisk)
{
    bool isTheMissingPart = download.StatusCode == 206
        && download.ContentRange is not null
        && download.ContentRange.StartsWith($"bytes {lengthOnDisk}-", StringComparison.Ordinal);
    if (isTheMissingPart)
    {
        await using (var partialFile = new FileStream(partialFilePath, FileMode.Append))
        {
            await partialFile.WriteAsync(download.Body);
        }

        Console.WriteLine($"{download.StatusCode} {download.ReasonPhrase} {download.ContentRange}");
        Console.WriteLine($"appended {download.Body.Length} bytes");
        return;
    }

    if (download.StatusCode == 416)
    {
        // Content-Range: bytes */<length> says the file is as long as what is on disk: nothing is missing.
        bool isAlreadyComplete = download.ContentRange == $"bytes */{lengthOnDisk}";
        Console.WriteLine($"{download.StatusCode} {download.ReasonPhrase} {download.ContentRange}");
        Console.WriteLine(isAlreadyComplete ? "already complete" : "longer than the original");
        return;
    }

    // 200: the whole file, because there was no Range or the server would not honour it. Start over.
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(partialFilePath))!);
    await File.WriteAllBytesAsync(partialFilePath, download.Body);
    Console.WriteLine($"{download.StatusCode} {download.ReasonPhrase}");
    Console.WriteLine($"rewrote {download.Body.Length} bytes");
}

record DownloadAnswer(int StatusCode, string ReasonPhrase, string? ContentRange, byte[] Body);
