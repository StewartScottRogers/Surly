// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Runs an app that uploads a nightly export over FTP against an in-process Surl.Api server and checks, with the
// server's own Files.ReadAsync, that what arrived is byte for byte the expected file. The app is the ExportAsync method.
// Run: dotnet run program.cs -- <case>
//   matches        the app uploads the right export, the check passes
//   over-http      the same file, fetched over HTTP from the same server
//   broken-app     the app uploads the export without its last row, and still finishes
//   mismatch       the same app, then the check: it fails
//   missing        the check of a file the app never uploaded
//   uploads-off    a server that takes no uploads: the app
//   login-needed   a server with no anonymous login: the app
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Protocols;
using Surl.Api;

const string CompleteExport = "id,region,total\n1,north,42\n2,south,17\n";
const string ExportWithoutLastRow = "id,region,total\n1,north,42\n";

string scenario = args[0];
byte[] expectedExport = Encoding.UTF8.GetBytes(CompleteExport);

// The stand-in: one store, written over FTP and served over HTTP, in memory. Each listen URL needs a port of its own.
var options = new SurlServerOptions
{
    ListenUrls = { "ftp://127.0.0.1:0", "http://127.0.0.1:0" },
    AllowAnonymous = scenario != "login-needed",
    AllowUploads = scenario != "uploads-off",
};
await using SurlServer server = await SurlServer.StartAsync(options);
string ftpUrl = server.BoundUrls[0].ToString();
string httpUrl = server.BoundUrls[1].ToString();

try
{
    return await RunScenarioAsync();
}
catch (CurlException failure)
{
    Console.WriteLine($"refused: curl code {(int)failure.Code} {failure.Code}");
    return (int)failure.Code;
}

async Task<int> RunScenarioAsync()
{
    switch (scenario)
    {
        case "matches":
            await ExportAsync(shouldLeaveOutLastRow: false);
            return await CheckAsync("/exports/nightly.csv");
        case "over-http":
            await ExportAsync(shouldLeaveOutLastRow: false);
            await FetchOverHttpAsync();
            return 0;
        case "broken-app":
            await ExportAsync(shouldLeaveOutLastRow: true);
            Console.WriteLine("app finished");
            return 0;
        case "mismatch":
            await ExportAsync(shouldLeaveOutLastRow: true);
            return await CheckAsync("/exports/nightly.csv");
        case "missing":
            await ExportAsync(shouldLeaveOutLastRow: false);
            return await CheckAsync("/exports/nightly-2.csv");
        default:
            await ExportAsync(shouldLeaveOutLastRow: false);
            Console.WriteLine("app finished");
            return 0;
    }
}

// The app: writes tonight's export and uploads it to exports/nightly.csv, making the folder if need be, as
// curl --ftp-create-dirs does. Told to leave out the last row, it does, as a bug would.
async Task ExportAsync(bool shouldLeaveOutLastRow)
{
    string export = shouldLeaveOutLastRow ? ExportWithoutLastRow : CompleteExport;
    var upload = new CurlRequest(HttpMethod.Put, ftpUrl + "exports/nightly.csv")
    {
        Body = CurlContent.FromBytes(Encoding.UTF8.GetBytes(export)),
        Ftp = new CurlFtpOptions { CreateMissingDirectories = FtpCreateMissingDirectories.Create },
    };

    await using CurlClient client = CurlClient.Create();
    await client.SendAsync(upload, CancellationToken.None);
}

// The same file as another client of the server sees it, over HTTP.
async Task FetchOverHttpAsync()
{
    var fetch = new CurlRequest(HttpMethod.Get, httpUrl + "exports/nightly.csv");

    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(fetch, CancellationToken.None);
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();
    Console.Write($"{response.StatusCode}\n{text}");
}

// The check: reads the file from the server's store, with no client and no login, and compares it byte for byte.
async Task<int> CheckAsync(string path)
{
    SurlFileContents arrived;
    try
    {
        arrived = await server.Files.ReadAsync(path);
    }
    catch (SurlNotFoundException)
    {
        Console.WriteLine($"nothing arrived at {path}");
        return 1;
    }

    bool isExpectedExport = arrived.Bytes.Span.SequenceEqual(expectedExport);
    if (isExpectedExport)
    {
        Console.WriteLine("matches expected");
        return 0;
    }

    Console.WriteLine($"differs from expected: expected {expectedExport.Length} bytes, arrived {arrived.ByteCount}");
    return 1;
}
