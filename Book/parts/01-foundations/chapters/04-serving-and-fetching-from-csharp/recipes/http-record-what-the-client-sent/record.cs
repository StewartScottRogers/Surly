// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Records what a Curl.Api client sent to an in-process Surl.Api server, and what it was answered.
// Run: dotnet run record.cs [-- agent|requests|off]
//   (no argument) one request, then the request head it sent and the server's status line
//   agent         the same with a User-Agent set on the client
//   requests      two requests on one client, then how many exchanges were recorded
//   off           recording left off, then what reading Exchanges does
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Surl.Api;

string mode = args.Length > 0 ? args[0] : "head";
bool isRecording = mode != "off";

var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
options.RecordExchanges = isRecording;
await using SurlServer server = await SurlServer.StartAsync(options);

string? userAgent = mode == "agent" ? "my-test/1.0" : null;
int requestCount = mode == "requests" ? 2 : 1;
await SendRequestsAsync(server.BoundUrl, userAgent, requestCount);

if (!isRecording)
{
    return ShowExchangesThrowsWhenNotRecording(server);
}

await WaitForEveryExchangeToEndAsync(server);

if (mode == "requests")
{
    PrintExchangeCounts(server);
    return 0;
}

PrintFirstExchange(server);
return 0;

static async Task SendRequestsAsync(Uri serverUrl, string? userAgent, int requestCount)
{
    var clientOptions = new CurlClientOptions { UserAgent = userAgent };
    await using CurlClient client = CurlClient.Create(clientOptions);
    for (int requestNumber = 0; requestNumber < requestCount; requestNumber++)
    {
        CurlRequest request = new(HttpMethod.Get, $"{serverUrl}hello.txt")
        {
            Headers = [new("X-Trace", "42")],
        };
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        await body.CopyToAsync(Stream.Null);
    }
}

static int ShowExchangesThrowsWhenNotRecording(SurlServer server)
{
    try
    {
        _ = server.Exchanges;
    }
    catch (InvalidOperationException)
    {
        Console.WriteLine("recording is off: Exchanges throws InvalidOperationException");
        return 0;
    }

    return 1;
}

static void PrintExchangeCounts(SurlServer server)
{
    IReadOnlyList<SurlExchangeRecord> exchanges = server.Exchanges;
    Console.WriteLine($"exchanges recorded: {exchanges.Count}");
    foreach (SurlExchangeRecord exchange in exchanges)
    {
        string received = Encoding.ASCII.GetString(exchange.Received);
        int getRequestCount = received
            .Split("\r\n")
            .Count(line => line.StartsWith("GET ", StringComparison.Ordinal));
        Console.WriteLine($"exchange {exchange.ExchangeId}: {getRequestCount} requests");
    }
}

// The first exchange: the bytes the server received, then the first line of what it sent.
static void PrintFirstExchange(SurlServer server)
{
    SurlExchangeRecord exchange = server.Exchanges[0];
    Console.WriteLine($"exchange {exchange.ExchangeId} on {exchange.Scheme}, truncated: {exchange.IsTruncated}");

    string received = Encoding.ASCII.GetString(exchange.Received);
    int endOfHead = received.IndexOf("\r\n\r\n", StringComparison.Ordinal);
    string requestHead = received[..endOfHead];
    foreach (string line in requestHead.Split("\r\n"))
    {
        Console.WriteLine($"> {line}");
    }

    string sent = Encoding.ASCII.GetString(exchange.Sent);
    int endOfStatusLine = sent.IndexOf("\r\n", StringComparison.Ordinal);
    Console.WriteLine($"< {sent[..endOfStatusLine]}");
}

// The server records an exchange a moment after the client has gone, so wait (at most 10 s) until
// every exchange it started has ended before reading the record.
static async Task WaitForEveryExchangeToEndAsync(SurlServer server)
{
    var startedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeStarted };
    var endedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded };
    Stopwatch waited = Stopwatch.StartNew();
    while (HasExchangeStillOpen() && waited.Elapsed.TotalSeconds < 10)
    {
        await Task.Delay(100);
    }

    bool HasExchangeStillOpen() => server.FindEvents(endedQuery).Count < server.FindEvents(startedQuery).Count;
}
