// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Downloads the head of a 64 MiB file with Curl.Api, stops once it has the first MiB, and shows the
// transfer stopped. Run: dotnet run program.cs [-- <case>]
//   cancel    cancel the body's token once 1 MiB has arrived (the default)
//   dispose   dispose the body stream instead, with no token
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Diagnostics;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

const int OneMebibyte = 1024 * 1024;
const int FileSize = 64 * OneMebibyte;
const int BytesWanted = OneMebibyte;

string caseName = args.Length > 0 ? args[0] : "cancel";

var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
options.Files["big.bin"] = new byte[FileSize];
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
// Timeout bounds every transfer, its body included, so nothing here can hang past 30 s.
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Timeout = TimeSpan.FromSeconds(30) });

// The first request in a process sets the engine up, which takes a few seconds: get it out of the way.
var warmUpRequest = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt");
CurlResponse warmUp = await client.SendAsync(warmUpRequest, CancellationToken.None);
await using (warmUp.Body) { }

// The download: the token given to SendAsync also aborts the body while it streams.
using var stopDownload = new CancellationTokenSource();
var downloadRequest = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}big.bin");
CurlResponse response = await client.SendAsync(downloadRequest, stopDownload.Token);
string contentLength = response.Headers.First(header => header.Key == "Content-Length").Value;
Console.WriteLine($"big.bin: {response.StatusCode} {response.ReasonPhrase}, Content-Length {contentLength}");

Stream body = response.Body;
byte[] buffer = new byte[64 * 1024];
long bytesRead = await ReadUntilEnoughAsync(body, buffer);
bool hasReadAboutOneMebibyte = bytesRead >= BytesWanted && bytesRead < 2 * BytesWanted;
string amountRead = hasReadAboutOneMebibyte ? "1 MiB" : $"{bytesRead} bytes";
Console.WriteLine($"read before stopping: {amountRead}");

Stopwatch stopClock = Stopwatch.StartNew();
if (caseName == "cancel")
{
    stopDownload.Cancel();
    await ReadOnAfterCancelAsync(body, buffer);
    await body.DisposeAsync();
}
else
{
    await body.DisposeAsync();
    Console.WriteLine("body disposed");
}

// 20 s is well inside the client's 30 s Timeout, so a "yes" is the stop, not the timeout.
bool hasStoppedWithinTwentySeconds = stopClock.Elapsed.TotalSeconds < 20;
Console.WriteLine($"stopped within 20 s: {(hasStoppedWithinTwentySeconds ? "yes" : "no")}");

ExchangeEndedEvent? endedExchange = await WaitForExchangeToEndAsync(server);
Console.WriteLine($"server's exchange ended, sent: {DescribeAmountSent(endedExchange)}");

// The same client goes on: the next request is answered at once.
var nextRequest = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt");
CurlResponse next = await client.SendAsync(nextRequest, CancellationToken.None);
await using (Stream nextBody = next.Body)
{
    var reader = new StreamReader(nextBody);
    string text = (await reader.ReadToEndAsync()).TrimEnd();
    bool hasOpenedNewConnection = next.Info.NumConnects == 1;
    Console.WriteLine($"next: {next.StatusCode} {text}, new connection: {(hasOpenedNewConnection ? "yes" : "no")}");
}

return 0;

static async Task<long> ReadUntilEnoughAsync(Stream body, byte[] buffer)
{
    long bytesRead = 0;
    while (bytesRead < BytesWanted)
    {
        int bytesThisRead = await body.ReadAsync(buffer);
        if (bytesThisRead == 0)
        {
            break;
        }

        bytesRead += bytesThisRead;
    }

    return bytesRead;
}

static async Task ReadOnAfterCancelAsync(Stream body, byte[] buffer)
{
    try
    {
        while (await body.ReadAsync(buffer) > 0) { }
        Console.WriteLine("the body ran to its end");
    }
    catch (OperationCanceledException cancelled)
    {
        Console.WriteLine($"next read: {cancelled.GetType().Name}");
    }
}

// The server's side: the connection that carried big.bin ends, having sent a small part of the file.
// The event comes once the server has seen the connection close: wait for it, 5 s at most.
static async Task<ExchangeEndedEvent?> WaitForExchangeToEndAsync(SurlServer server)
{
    var endedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded };
    for (int attempt = 0; attempt < 50; attempt++)
    {
        ExchangeEndedEvent? ended = server.FindEvents(endedQuery)
            .OfType<ExchangeEndedEvent>()
            .FirstOrDefault();
        if (ended is not null)
        {
            return ended;
        }

        await Task.Delay(100);
    }

    return null;
}

static string DescribeAmountSent(ExchangeEndedEvent? ended)
{
    if (ended is null)
    {
        return "not ended";
    }

    bool sentUnderSixteenMebibytes = ended.SentByteCount < 16 * OneMebibyte;
    if (sentUnderSixteenMebibytes)
    {
        return "under 16 MiB of 64 MiB";
    }

    return $"{ended.SentByteCount} bytes";
}
