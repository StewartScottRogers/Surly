// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Reads one slice of a file with a Range header and checks what came back.
// Run: dotnet run read-slice.cs [-- first-last]   (the range defaults to 100-199)
// Exits 0 for the slice asked for, 2 when the range lies past the end, 1 for anything else.
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Surl.Api;

string requestedRange = args.Length > 0 ? args[0] : "100-199";

// The server: records.txt is 300 bytes, thirty lines of ten, so byte 100 starts "record 10".
IEnumerable<string> records = Enumerable
    .Range(0, 30)
    .Select(i => $"record {i:00}\n");
var serverOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
serverOptions.Files["records.txt"] = Encoding.ASCII.GetBytes(string.Concat(records));
await using SurlServer server = await SurlServer.StartAsync(serverOptions);

await using CurlClient client = CurlClient.Create();
var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}records.txt")
{
    Headers = [new("Range", $"bytes={requestedRange}")],
};
CurlResponse response = await client.SendAsync(request, CancellationToken.None);
string? contentRange = FindHeader(response, "Content-Range");
byte[] slice = await ReadBodyAsync(response);

Console.WriteLine($"{response.StatusCode} {response.ReasonPhrase}");
Console.WriteLine($"Content-Range: {contentRange ?? "(none)"}");
Console.WriteLine($"{slice.Length} bytes");

bool isTheSliceAskedFor = response.StatusCode == 206
    && contentRange is not null
    && contentRange.StartsWith($"bytes {requestedRange}/", StringComparison.Ordinal);
if (isTheSliceAskedFor)
{
    Console.Write(Encoding.ASCII.GetString(slice));
    return 0;
}

if (response.StatusCode == 416)
{
    // Content-Range: bytes */<length> is how the server says how long the file is.
    string fileLength = contentRange!.Split('/')[1];
    Console.WriteLine($"past the end: the file is {fileLength} bytes");
    return 2;
}

Console.WriteLine("not the slice asked for");
return 1;

static string? FindHeader(CurlResponse response, string name)
{
    return response.Headers
        .FirstOrDefault(header => header.Key.Equals(name, StringComparison.OrdinalIgnoreCase))
        .Value;
}

static async Task<byte[]> ReadBodyAsync(CurlResponse response)
{
    await using Stream body = response.Body;
    using var buffer = new MemoryStream();
    await body.CopyToAsync(buffer);
    return buffer.ToArray();
}
