// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of a pipeline step against a full disk: the uploader writes tonight's export over FTP, and the
// next step reads it over HTTP from the same server. /archive is out of space; elsewhere a file has
// 100,000 bytes of room.
// Run: dotnet run program.cs [-- <case>]
//   (none)      upload the export to /archive (the default)
//   incoming    upload it to /incoming, which has room
//   big         upload a 300,000-byte export to /incoming
//   last-night  upload nothing; the next step reads last night's export
//   http-put    upload the export to /archive with an HTTP PUT instead
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;

string scenario = args.Length > 0 ? args[0] : "archive";

// One server, one store: FTP for the uploader, HTTP for the next step. Its log is kept to read at the end.
var log = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "ftp://127.0.0.1:0", "http://127.0.0.1:0" },
    AllowAnonymous = true,
    AllowUploads = true,
    MaxFileSize = 100_000,
    Faults = { SurlFault.OutOfSpace() with { Path = "/archive" } },
    Log = log,
    LogLevel = LogLevel.Verbose,
};
byte[] lastNightsExport = "id,total\n1,1180\n2,940\n"u8.ToArray();
options.Files["archive/2026-11-19.csv"] = lastNightsExport;
options.Files["incoming/README.txt"] = "drop exports here\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
Uri ftpUrl = server.BoundUrls[0];
Uri httpUrl = server.BoundUrls[1];

byte[] export = "id,total\n1,1200\n2,950\n"u8.ToArray();
if (scenario == "big")
{
    export = new byte[300_000];
    new Random(7).NextBytes(export);
}

string exportPath = scenario switch
{
    "big" => "incoming/big.csv",
    "incoming" => "incoming/2026-11-20.csv",
    "last-night" => "archive/2026-11-19.csv",
    _ => "archive/2026-11-20.csv",
};
await using CurlClient client = CurlClient.Create();

// A failed upload makes the test exit 1: its report.
int exitCode = 0;
if (scenario != "last-night")
{
    exitCode = await UploadTheExportAsync();
}

await ReadThePathAsTheNextStepAsync();
await PrintWhatTheStoreHoldsAsync();
PrintDeletedPartialUploads();
return exitCode;

// The uploader: a PUT with a body on an ftp:// URL is STOR (on http://, an HTTP PUT).
async Task<int> UploadTheExportAsync()
{
    bool isHttpPut = scenario == "http-put";
    Uri listener = isHttpPut ? httpUrl : ftpUrl;
    try
    {
        var request = new CurlRequest(HttpMethod.Put, $"{listener}{exportPath}") { Body = export };
        CurlResponse stored = await client.SendAsync(request, CancellationToken.None);
        await stored.Body.DisposeAsync();
        string outcome = isHttpPut ? stored.StatusCode.ToString() : "stored";
        Console.WriteLine($"upload /{exportPath}: {outcome}");
        bool isRefused = stored.StatusCode >= 400;
        return isRefused ? 1 : 0;
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"upload /{exportPath}: {failure.Code} ({failure.Message})");
        return 1;
    }
}

// The next step: read the same path over HTTP.
async Task ReadThePathAsTheNextStepAsync()
{
    CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, $"{httpUrl}{exportPath}"), CancellationToken.None);
    var body = new MemoryStream();
    await using (Stream stream = response.Body)
    {
        await stream.CopyToAsync(body);
    }

    byte[] expectedExport = scenario == "last-night" ? lastNightsExport : export;
    bool isTheExport = response.StatusCode == 200 && body.ToArray().AsSpan().SequenceEqual(expectedExport);
    string received = isTheExport ? "the export byte for byte" : $"{body.Length} bytes";
    Console.WriteLine($"next step: {response.StatusCode}, {received}");
}

// The test's check: nothing half-written in the server's store.
async Task PrintWhatTheStoreHoldsAsync()
{
    try
    {
        SurlFileContents kept = await server.Files.ReadAsync("/" + exportPath);
        Console.WriteLine($"store: {kept.Bytes.Length} bytes at /{exportPath}");
    }
    catch (SurlNotFoundException)
    {
        Console.WriteLine($"store: nothing at /{exportPath}");
    }
}

// And what the server logged.
void PrintDeletedPartialUploads()
{
    int deletedCount = log.ToString()
        .Split('\n')
        .Count(line => line.Contains("the partial upload was deleted"));
    Console.WriteLine($"log: {deletedCount} partial uploads deleted");
}
