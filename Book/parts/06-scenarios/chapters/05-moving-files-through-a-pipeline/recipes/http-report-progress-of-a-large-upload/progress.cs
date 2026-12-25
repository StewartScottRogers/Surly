// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Uploads 16 MiB with Curl.Api, records every progress report, and checks the reports climb to the
// size the server stored.
// Run: dotnet run progress.cs -- <case>
//   upload   to a server that takes uploads (the default)
//   refused  to a server that does not (no AllowUploads)
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Security.Cryptography;
using Curl.Api;
using Surl.Api;

string caseName = args.Length > 0 ? args[0] : "upload";
bool doesServerTakeUploads = caseName == "upload";

// The server: anyone may log in, and uploads are taken only in the upload case. Both loosen surl's defaults.
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    AllowAnonymous = true,
    AllowUploads = doesServerTakeUploads,
};
options.Files["warm-up.txt"] = "ready\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();

// The first request in a process sets the engine up, which takes a few seconds: get it out of the way.
await WarmUpTheEngineAsync(client, server);

byte[] uploadedBytes = MakeSixteenMebibytesOfData();
var progressLog = new ProgressLog();
CurlResponse putResponse = await UploadWithProgressAsync(client, server, uploadedBytes, progressLog);
Console.WriteLine($"PUT: {putResponse.StatusCode} {putResponse.ReasonPhrase}");

PrintWhatTheReportsSay(progressLog.All);

if (doesServerTakeUploads)
{
    await PrintWhatTheServerStoredAsync(server, uploadedBytes);
}

bool wasUploadAccepted = putResponse.StatusCode is 201 or 204;
return wasUploadAccepted ? 0 : 1;

static async Task WarmUpTheEngineAsync(CurlClient client, SurlServer server)
{
    var warmUpRequest = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}warm-up.txt");
    CurlResponse warmUpResponse = await client.SendAsync(warmUpRequest, CancellationToken.None);
    await using (warmUpResponse.Body) { }
}

static byte[] MakeSixteenMebibytesOfData()
{
    byte[] data = new byte[16 * 1024 * 1024];
    new Random(1).NextBytes(data);
    return data;
}

// The body comes from a stream; Progress is told about the transfer as it goes.
static async Task<CurlResponse> UploadWithProgressAsync(
    CurlClient client, SurlServer server, byte[] uploadedBytes, ProgressLog progressLog)
{
    var putRequest = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}upload.bin")
    {
        Body = CurlContent.FromStream(new MemoryStream(uploadedBytes), uploadedBytes.Length),
        Progress = progressLog,
    };
    CurlResponse putResponse = await client.SendAsync(putRequest, CancellationToken.None);
    await using (putResponse.Body) { }
    return putResponse;
}

static void PrintWhatTheReportsSay(List<CurlTransferProgress> reports)
{
    CurlTransferProgress lastReport = reports[^1];
    bool neverGoesBack = reports
        .Zip(reports.Skip(1))
        .All(pair => pair.Second.UploadNow >= pair.First.UploadNow);
    string reportCount = reports.Count >= 10 ? "10 or more" : reports.Count.ToString();
    IEnumerable<CurlTransferPhase> phasesSeen = reports
        .Select(report => report.Phase)
        .Distinct();

    Console.WriteLine($"reports: {reportCount}, never going back: {YesOrNo(neverGoesBack)}");
    Console.WriteLine($"last report: {lastReport.UploadNow} of {lastReport.UploadTotal} bytes");
    Console.WriteLine($"phases seen: {string.Join(", ", phasesSeen)}");
}

static async Task PrintWhatTheServerStoredAsync(SurlServer server, byte[] uploadedBytes)
{
    SurlFileContents storedFile = await server.Files.ReadAsync("/upload.bin");
    byte[] storedHash = SHA256.HashData(storedFile.Bytes.Span);
    byte[] uploadedHash = SHA256.HashData(uploadedBytes);
    bool isSameHash = storedHash.SequenceEqual(uploadedHash);
    Console.WriteLine($"server stored: {storedFile.ByteCount} bytes, same SHA-256: {YesOrNo(isSameHash)}");
}

static string YesOrNo(bool answer) => answer ? "yes" : "no";

// Keeps every report, in the order the engine made them. Report runs on the engine's own thread.
sealed class ProgressLog : IProgress<CurlTransferProgress>
{
    private readonly List<CurlTransferProgress> reports = new();

    public List<CurlTransferProgress> All
    {
        get
        {
            lock (reports)
            {
                return reports.ToList();
            }
        }
    }

    public void Report(CurlTransferProgress value)
    {
        lock (reports)
        {
            reports.Add(value);
        }
    }
}
