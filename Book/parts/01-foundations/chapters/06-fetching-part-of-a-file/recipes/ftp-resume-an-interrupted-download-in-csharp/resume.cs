// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Resumes a partial FTP download with Curl.Api: REST with the length already on disk, the rest appended,
// and the joined file compared with the server's. The recorded exchange shows the REST the server saw.
// Run: dotnet run resume.cs [-- fresh|restart|offset|wrong|checked]
//   (no argument) a partial copy of 65,536 bytes is resumed
//   fresh         no local file at all
//   restart       the same partial copy, fetched again without REST
//   offset        REST 100000, whatever is on disk
//   wrong         a partial copy of 65,536 zeros
//   checked       the resume without IgnoreContentLength
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

const string LocalFileName = "update.iso";
const int CutOffLength = 65_536;
const int ExplicitOffset = 100_000;

string scenario = args.Length > 0 ? args[0] : "resume";

// The image: 200,000 bytes that repeat from run to run.
byte[] image = new byte[200_000];
new Random(7).NextBytes(image);

var serverOptions = new SurlServerOptions
{
    ListenUrls = { "ftp://127.0.0.1:0" },
    AllowAnonymous = true,
    RecordExchanges = true,
};
serverOptions.Files["update.iso"] = image;
await using SurlServer server = await SurlServer.StartAsync(serverOptions);

PreparePartialCopy(scenario, image);

long lengthOnDisk = File.Exists(LocalFileName) ? new FileInfo(LocalFileName).Length : 0;
long restartOffset = ChooseRestartOffset(scenario, lengthOnDisk);
try
{
    long bytesReceived = await DownloadAsync(server, scenario, restartOffset, lengthOnDisk);
    Console.WriteLine($"{scenario}: from {restartOffset}: {bytesReceived} bytes");
}
catch (CurlException failure)
{
    Console.WriteLine($"{scenario}: from {restartOffset}: {failure.Code}");
}

// The test's check: the local file against the server's, and the commands the server received.
await WaitForEveryExchangeToEndAsync(server);
byte[] localCopy = File.ReadAllBytes(LocalFileName);
byte[] expectedCopy = scenario == "offset" ? image[ExplicitOffset..] : image;
bool isIdentical = localCopy.AsSpan().SequenceEqual(expectedCopy);
Console.WriteLine($"{LocalFileName}: {localCopy.Length} bytes, {DescribeComparison(isIdentical, scenario)}");

string[] linesReceived = Encoding.ASCII.GetString(server.Exchanges[0].Received).Split("\r\n");
IEnumerable<string> transferCommands = linesReceived
    .Where(line => line.StartsWith("REST ") || line.StartsWith("RETR "));
Console.WriteLine($"server received: {string.Join(", ", transferCommands)}");

string[] linesSent = Encoding.ASCII.GetString(server.Exchanges[0].Sent).Split("\r\n");
string restartReply = linesSent.FirstOrDefault(line => line.StartsWith("350")) ?? "no 350";
Console.WriteLine($"server answered: {restartReply}");
return isIdentical ? 0 : 1;

// What a download cut off at 65,536 bytes leaves on disk, or what this run starts from instead.
static void PreparePartialCopy(string scenario, byte[] image)
{
    File.Delete(LocalFileName);

    bool startsWithoutPartialCopy = scenario is "fresh" or "offset";
    if (startsWithoutPartialCopy)
    {
        return;
    }

    byte[] partialCopy = scenario == "wrong" ? new byte[CutOffLength] : image[..CutOffLength];
    File.WriteAllBytes(LocalFileName, partialCopy);
}

// REST asks the server to start after that many bytes. The offset is the length on disk, or 100000 for
// "offset", and "restart" sends none and so starts at byte 0.
static long ChooseRestartOffset(string scenario, long lengthOnDisk) => scenario switch
{
    "offset" => ExplicitOffset,
    "restart" => 0,
    _ => lengthOnDisk,
};

// Resuming appends; a fetch from the start replaces what was there. Answers the bytes the server sent.
static async Task<long> DownloadAsync(SurlServer server, string scenario, long restartOffset, long lengthOnDisk)
{
    bool shouldSendRestart = restartOffset > 0;
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}update.iso")
    {
        Ftp = shouldSendRestart ? new CurlFtpOptions { PreQuote = [$"REST {restartOffset}"] } : null,
        // IgnoreContentLength stops the client checking the bytes against SIZE, which is the whole file's.
        Http = new CurlHttpOptions { IgnoreContentLength = scenario != "checked" },
    };
    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;

    bool shouldStartOver = scenario == "restart" || !File.Exists(LocalFileName);
    FileMode writeMode = shouldStartOver ? FileMode.Create : FileMode.Append;
    await using (var localFile = new FileStream(LocalFileName, writeMode))
    {
        await body.CopyToAsync(localFile);
    }

    long lengthAfterDownload = new FileInfo(LocalFileName).Length;
    return shouldStartOver ? lengthAfterDownload : lengthAfterDownload - lengthOnDisk;
}

static string DescribeComparison(bool isIdentical, string scenario)
{
    if (!isIdentical)
    {
        return "DIFFERENT from the server's";
    }

    if (scenario == "offset")
    {
        return "identical to the last 100000 bytes of the server's";
    }

    return "identical to the server's";
}

// The server records an exchange a moment after the client has gone, so wait (at most 10 s) until
// every exchange it started has ended before reading the record.
static async Task WaitForEveryExchangeToEndAsync(SurlServer server)
{
    var startedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeStarted };
    var endedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded };
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        bool hasEveryExchangeEnded = server.FindEvents(endedQuery).Count >= server.FindEvents(startedQuery).Count;
        if (hasEveryExchangeEnded)
        {
            return;
        }

        await Task.Delay(100);
    }
}
