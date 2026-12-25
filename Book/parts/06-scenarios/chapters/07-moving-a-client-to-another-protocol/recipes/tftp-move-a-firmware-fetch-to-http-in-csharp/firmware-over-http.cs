// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves a firmware image over TFTP and HTTP from one in-memory store, fetches it both ways with
// Curl.Api and compares the bytes.
// Run: dotnet run firmware-over-http.cs [-- case]
//   same      fetch a 1300-byte image over both and compare (the default)
//   exact     the same with an image of exactly 1024 bytes, two full blocks
//   blksize   fetch over TFTP with a block size of 1024
//   missing   ask both for an image that is not there
//   write     send a file over TFTP and over HTTP
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Security.Cryptography;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "same";
bool isExactlyTwoBlocks = scenario == "exact";
int imageSize = isExactlyTwoBlocks ? 1024 : 1300;

// One store, two listeners: the same bytes are served at the same path over both protocols.
byte[] image = RandomNumberGenerator.GetBytes(imageSize);
var options = new SurlServerOptions { ListenUrls = { "tftp://127.0.0.1:0", "http://127.0.0.1:0" } };
options.Files["firmware.bin"] = image;
await using SurlServer server = await SurlServer.StartAsync(options);
string tftpRoot = server.BoundUrls[0].ToString();
string httpRoot = server.BoundUrls[1].ToString();

await using CurlClient client = CurlClient.Create();

switch (scenario)
{
    case "missing":
        await AskBothForAMissingImageAsync();
        return 0;
    case "write":
        await SendAFileToBothAsync();
        return 0;
}

byte[] overTftp = await FetchBytesAsync(BuildTftpFetch());
byte[] overHttp = await FetchBytesAsync(new CurlRequest(HttpMethod.Get, httpRoot + "firmware.bin"));
Console.WriteLine($"tftp: {overTftp.Length} bytes");
Console.WriteLine($"http: {overHttp.Length} bytes");

bool areCopiesIdentical = overTftp.AsSpan().SequenceEqual(overHttp);
bool isTftpCopyTheImage = overTftp.AsSpan().SequenceEqual(image);
Console.WriteLine(areCopiesIdentical && isTftpCopyTheImage ? "identical" : "different");
return 0;

CurlRequest BuildTftpFetch()
{
    string imageUrl = tftpRoot + "firmware.bin";
    if (scenario != "blksize")
    {
        return new CurlRequest(HttpMethod.Get, imageUrl);
    }

    return new CurlRequest(HttpMethod.Get, imageUrl) { Tftp = new CurlTftpOptions { BlockSize = 1024 } };
}

// The whole body, as bytes. TFTP has no status line, so StatusCode is 0 there and the bytes are the answer.
async Task<byte[]> FetchBytesAsync(CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    using var received = new MemoryStream();
    await body.CopyToAsync(received);
    return received.ToArray();
}

async Task AskBothForAMissingImageAsync()
{
    await ReportTftpRefusalAsync(new CurlRequest(HttpMethod.Get, tftpRoot + "nope.bin"));
    await ReportHttpStatusAsync(new CurlRequest(HttpMethod.Get, httpRoot + "nope.bin"));
}

// Uploads are off unless surl is started with --allow-uploads. A body to a tftp:// URL is a TFTP write,
// which the server refuses; an HTTP client with no login is told so.
async Task SendAFileToBothAsync()
{
    await ReportTftpRefusalAsync(new CurlRequest(HttpMethod.Put, tftpRoot + "up.bin") { Body = new byte[] { 1, 2, 3 } });
    await ReportHttpStatusAsync(new CurlRequest(HttpMethod.Put, httpRoot + "up.bin") { Body = new byte[] { 1, 2, 3 } });
}

async Task ReportTftpRefusalAsync(CurlRequest request)
{
    try
    {
        await FetchBytesAsync(request);
    }
    catch (CurlException refusal)
    {
        Console.WriteLine($"tftp: {refusal.Code} ({(int)refusal.Code})");
    }
}

async Task ReportHttpStatusAsync(CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await response.Body.DisposeAsync();
    Console.WriteLine($"http: {response.StatusCode} {response.ReasonPhrase}");
}
