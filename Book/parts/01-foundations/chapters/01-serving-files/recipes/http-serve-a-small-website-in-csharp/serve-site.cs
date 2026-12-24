// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves a small site from memory with Surl.Api and checks each file's Content-Type with Curl.Api.
// Run: dotnet run serve-site.cs [-- path ...]   (default: every file of the site)
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Surl.Api;

// The site: each path with its bytes and the Content-Type a browser expects for it.
byte[] pngSignature = [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A];
SiteFile[] site =
[
    new("index.html", Encoding.UTF8.GetBytes("<!doctype html><link rel=stylesheet href=css/site.css><img src=img/logo.png>\n"), "text/html"),
    new("css/site.css", Encoding.UTF8.GetBytes("body { margin: 0; }\n"), "text/css"),
    new("js/app.js", Encoding.UTF8.GetBytes("console.log('loaded');\n"), "text/javascript"),
    new("img/logo.png", pngSignature, "image/png"),
    new("img/icon.svg", Encoding.UTF8.GetBytes("<svg xmlns='http://www.w3.org/2000/svg'/>\n"), "image/svg+xml"),
    new("data/menu.json", Encoding.UTF8.GetBytes("{\"items\": []}\n"), "application/json"),
    new("downloads/notes.xyz", Encoding.UTF8.GetBytes("an extension surl does not know\n"), "application/octet-stream"),
];

await using SurlServer server = await SurlServer.StartAsync(CreateServerOptions(site));
await using CurlClient client = CurlClient.Create();

// Fetch each path as a browser would and compare what came back with what was expected.
IEnumerable<string> paths = args.Length > 0 ? args : site.Select(file => file.Path);
int wrongFileCount = 0;
foreach (string path in paths)
{
    SiteFile? expectedFile = site.FirstOrDefault(file => file.Path == path);
    bool isAsExpected = await FetchAndCheckAsync(client, server.BoundUrl, path, expectedFile);
    if (!isAsExpected)
    {
        wrongFileCount++;
    }
}

return wrongFileCount == 0 ? 0 : 1;

static SurlServerOptions CreateServerOptions(SiteFile[] site)
{
    var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
    foreach (SiteFile file in site)
    {
        options.Files[file.Path] = file.Bytes;
    }

    return options;
}

static async Task<bool> FetchAndCheckAsync(CurlClient client, Uri serverUrl, string path, SiteFile? expectedFile)
{
    CurlResponse response = await client.SendAsync(
        new CurlRequest(HttpMethod.Get, $"{serverUrl}{path}"), CancellationToken.None);
    byte[] body = await ReadBodyAsync(response);
    string contentType = FindContentType(response);

    bool isAsExpected = expectedFile is not null
        && response.StatusCode == 200
        && contentType == expectedFile.ExpectedContentType
        && body.SequenceEqual(expectedFile.Bytes);
    string verdict = isAsExpected ? "ok" : "WRONG";
    Console.WriteLine($"/{path} {response.StatusCode} {contentType} {body.Length} bytes {verdict}");
    return isAsExpected;
}

static async Task<byte[]> ReadBodyAsync(CurlResponse response)
{
    var body = new MemoryStream();
    await using Stream stream = response.Body;
    await stream.CopyToAsync(body);
    return body.ToArray();
}

// Headers is every header as received, in order; header names are case-insensitive.
static string FindContentType(CurlResponse response)
{
    string? contentType = response.Headers
        .Where(header => header.Key.Equals("Content-Type", StringComparison.OrdinalIgnoreCase))
        .Select(header => header.Value)
        .FirstOrDefault();
    return contentType ?? "(none)";
}

record SiteFile(string Path, byte[] Bytes, string ExpectedContentType);
