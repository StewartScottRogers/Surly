// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Asks an in-process FTP server for a file's size and modification time without downloading it, and
// decides from them whether a local copy is out of date.
// Run: dotnet run check-file.cs [-- sync|missing|refused]
//   (no argument) the size and time of report.csv, and the commands the server received
//   sync          a first run that downloads the file and a second that finds the copy current
//   missing       ask about a file that is not there
//   refused       ask a server that accepts no anonymous login
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Diagnostics;
using System.Globalization;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "ask";

DirectoryInfo servedFolder = CreateServedFolderWithReport();
string localCopyPath = Path.Combine(Path.GetTempPath(), $"{servedFolder.Name}.csv");

try
{
    await RunScenarioAsync(scenario, servedFolder.FullName, localCopyPath);
    return 0;
}
finally
{
    servedFolder.Delete(true);
    File.Delete(localCopyPath);
}

// The served folder: one file, dated 2 January 2024, 15:04:05 Coordinated Universal Time (UTC).
static DirectoryInfo CreateServedFolderWithReport()
{
    DirectoryInfo servedFolder = Directory.CreateTempSubdirectory("ftp-dates-");
    string reportPath = Path.Combine(servedFolder.FullName, "report.csv");
    File.WriteAllText(reportPath, "id,total\n1,10\n");
    File.SetLastWriteTimeUtc(reportPath, new DateTime(2024, 1, 2, 15, 4, 5, DateTimeKind.Utc));
    return servedFolder;
}

static async Task RunScenarioAsync(string scenario, string servedFolderPath, string localCopyPath)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "ftp://127.0.0.1:0" },
        DataDirectory = servedFolderPath,
        AllowAnonymous = scenario != "refused",
        RecordExchanges = true,
    };
    await using SurlServer server = await SurlServer.StartAsync(options);
    // FetchFileTime is curl -R: every request asks for the remote file's time.
    await using CurlClient client = CurlClient.Create(new CurlClientOptions { FetchFileTime = true });
    var remoteFolder = new RemoteFolder(server, client);

    try
    {
        switch (scenario)
        {
            case "ask":
                await ReportSizeTimeAndCommandsAsync(remoteFolder, server);
                break;
            case "sync":
                await SyncTwiceAsync(remoteFolder, localCopyPath);
                break;
            case "missing":
                await remoteFolder.AskSizeAndTimeAsync("missing.csv");
                break;
            case "refused":
                await remoteFolder.AskSizeAndTimeAsync("report.csv");
                break;
        }
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{scenario}: CurlException {(int)failure.Code} {failure.Code}");
    }
}

static async Task ReportSizeTimeAndCommandsAsync(RemoteFolder remoteFolder, SurlServer server)
{
    RemoteFileFacts report = await remoteFolder.AskSizeAndTimeAsync("report.csv");
    Console.WriteLine($"size: {report.Size}");
    Console.WriteLine($"modified: {report.LastModified:yyyy-MM-ddTHH:mm:ssZ}");

    string receivedText = await ReadReceivedOnceSizeArrivesAsync(server);
    IEnumerable<string> commandNames = receivedText
        .Split("\r\n")
        .Select(line => line.Split(' ')[0])
        .Where(name => name is "MDTM" or "SIZE" or "RETR" or "EPSV" or "PASV");
    Console.WriteLine("commands: " + string.Join(" ", commandNames));
}

// What the server received. The record can trail the client by a moment, so read it again until it
// holds the SIZE that was answered, for up to 10 s.
static async Task<string> ReadReceivedOnceSizeArrivesAsync(SurlServer server)
{
    string receivedText = Encoding.ASCII.GetString(server.Exchanges[0].Received);
    var waited = Stopwatch.StartNew();
    while (!receivedText.Contains("SIZE ") && waited.Elapsed.TotalSeconds < 10)
    {
        await Task.Delay(100);
        receivedText = Encoding.ASCII.GetString(server.Exchanges[0].Received);
    }

    return receivedText;
}

static async Task SyncTwiceAsync(RemoteFolder remoteFolder, string localCopyPath)
{
    for (int run = 1; run <= 2; run++)
    {
        RemoteFileFacts report = await remoteFolder.AskSizeAndTimeAsync("report.csv");
        bool isCopyCurrent = IsLocalCopyCurrent(localCopyPath, report);
        Console.WriteLine($"run {run}: {(isCopyCurrent ? "up to date" : "download")}");
        if (isCopyCurrent)
        {
            continue;
        }

        await remoteFolder.DownloadAsync("report.csv", localCopyPath);
        // The copy takes the server's time, as curl -R gives it.
        File.SetLastWriteTimeUtc(localCopyPath, report.LastModified.UtcDateTime);
    }
}

static bool IsLocalCopyCurrent(string localCopyPath, RemoteFileFacts remote)
{
    var localCopy = new FileInfo(localCopyPath);
    return localCopy.Exists
        && localCopy.Length == remote.Size
        && localCopy.LastWriteTimeUtc == remote.LastModified.UtcDateTime;
}

record RemoteFileFacts(long Size, DateTimeOffset LastModified);

sealed class RemoteFolder(SurlServer server, CurlClient client)
{
    // The size and time of one remote file: a HEAD request, which sends MDTM and SIZE.
    public async Task<RemoteFileFacts> AskSizeAndTimeAsync(string fileName)
    {
        var request = new CurlRequest(HttpMethod.Head, $"{server.BoundUrl}{fileName}");
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        await body.CopyToAsync(Stream.Null);

        // SIZE arrives as Content-Length and MDTM as Last-Modified, as curl -I prints them.
        long size = long.Parse(ReadHeader(response, "Content-Length"), CultureInfo.InvariantCulture);
        DateTimeOffset lastModified = DateTimeOffset.ParseExact(ReadHeader(response, "Last-Modified"), "r", CultureInfo.InvariantCulture);
        return new RemoteFileFacts(size, lastModified);
    }

    public async Task DownloadAsync(string fileName, string localPath)
    {
        var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{fileName}");
        CurlResponse download = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = download.Body;
        await using FileStream localFile = File.Create(localPath);
        await body.CopyToAsync(localFile);
    }

    private static string ReadHeader(CurlResponse response, string headerName) =>
        response.Headers.Single(header => header.Key == headerName).Value;
}
