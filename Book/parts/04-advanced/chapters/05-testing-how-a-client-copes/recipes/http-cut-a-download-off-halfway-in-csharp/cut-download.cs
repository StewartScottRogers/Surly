// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# test of a downloader that must resume, not restart, when a transfer is cut off: Surl.Api serves
// a large file and drops every connection after 4,000,000 bytes, and Curl.Api downloads it to a file.
// Run: dotnet run cut-download.cs -- <case>
//   resume   download, get cut off, resume with a Range request (the default)
//   restart  download three times from the start, as a client that does not resume would
//   short    a short file through the same rule
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Security.Cryptography;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "resume";

// big.txt: 5,000,000 random hexadecimal digits and a line end, too long for one connection.
string randomDigits = Convert.ToHexString(RandomNumberGenerator.GetBytes(2_500_000));
byte[] bigFile = Encoding.ASCII.GetBytes(randomDigits + "\n");

// The server drops every connection once it has sent 4,000,000 bytes on it, the head included.
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    Faults = { SurlFault.DropConnection() with { AfterBytes = 4_000_000 } },
    RecordExchanges = true,
};
options.Files["big.txt"] = bigFile;
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

var clientOptions = new CurlClientOptions { Timeout = TimeSpan.FromSeconds(30) };
await using CurlClient client = CurlClient.Create(clientOptions);
string downloadPath = Path.Combine("dl", "big.txt");
Directory.CreateDirectory("dl");
File.Delete(downloadPath);

if (scenario == "short")
{
    await FetchTheShortFileAsync();
    return 0;
}

if (scenario == "restart")
{
    await DownloadThreeTimesFromTheStartAsync();
    return 0;
}

int cutConnectionCount = await DownloadResumingUntilWholeAsync();

bool isWholeFile = File.ReadAllBytes(downloadPath).AsSpan().SequenceEqual(bigFile);
Console.WriteLine($"whole file: {(isWholeFile ? "yes" : "no")}");

// The server's own account: one fault_applied event, a drop, for each cut connection.
List<FaultAppliedEvent> drops = server
    .FindEvents(new SurlEventQuery { Kind = SurlEventKind.FaultApplied })
    .OfType<FaultAppliedEvent>()
    .ToList();
bool areAllDrops = drops.All(drop => drop.Kind == FaultKind.Drop);
Console.WriteLine($"fault events: {drops.Count} for {cutConnectionCount} cut connections, all Drop: {areAllDrops}");
return 0;

async Task FetchTheShortFileAsync()
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();
    Console.WriteLine($"{response.StatusCode}, {text.TrimEnd()}");
}

async Task DownloadThreeTimesFromTheStartAsync()
{
    int cutCount = 0;
    for (int attempt = 0; attempt < 3; attempt++)
    {
        bool isComplete = await FetchAsync(shouldResume: false);
        if (!isComplete)
        {
            cutCount++;
        }
    }

    Console.WriteLine($"restarted 3 times: {cutCount} cut off");
}

// A downloader that resumes until the file is whole: each cut connection is followed by a Range request
// for the bytes after what is on disk. Five resumes are far more than a 5 MB file cut at 4 MB needs.
async Task<int> DownloadResumingUntilWholeAsync()
{
    bool isComplete = await FetchAsync(shouldResume: false);
    if (isComplete)
    {
        return 0;
    }

    int cutCount = 1;
    Console.WriteLine($"partial file: {new FileInfo(downloadPath).Length} bytes");
    for (int resume = 0; resume < 5; resume++)
    {
        isComplete = await FetchAsync(shouldResume: true);
        if (isComplete)
        {
            break;
        }

        cutCount++;
    }

    return cutCount;
}

// One try: ask for the bytes after what the file already holds, append what comes, and say how it ended.
async Task<bool> FetchAsync(bool shouldResume)
{
    long bytesOnDisk = 0;
    if (shouldResume && File.Exists(downloadPath))
    {
        bytesOnDisk = new FileInfo(downloadPath).Length;
    }

    bool isResuming = bytesOnDisk > 0;
    string attemptLabel = isResuming ? "resumed" : "from the start";
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}big.txt")
    {
        Headers = isResuming ? [new("Range", $"bytes={bytesOnDisk}-")] : [],
    };

    long bytesReceived = 0;
    int statusCode = 0;
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        statusCode = response.StatusCode;
        await using Stream body = response.Body;
        FileMode fileMode = isResuming ? FileMode.Append : FileMode.Create;
        await using FileStream file = new(downloadPath, fileMode);

        byte[] buffer = new byte[65536];
        int bytesRead;
        while ((bytesRead = await body.ReadAsync(buffer)) > 0)
        {
            await file.WriteAsync(buffer.AsMemory(0, bytesRead));
            bytesReceived += bytesRead;
        }

        Console.WriteLine($"{attemptLabel}: {statusCode}, {bytesReceived} bytes, complete");
        return true;
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{attemptLabel}: {statusCode}, {bytesReceived} bytes, then CurlException {(int)failure.Code} {failure.Code}");
        return false;
    }
}
