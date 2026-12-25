// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test stands in for a NATS service: Surl.Api is the NATS server, a NATS session of the test's own answers
// prices.get, the app's request goes through Curl.Api, and the test checks what the app asked and what the
// server recorded.
// Run: dotnet run program.cs -- <scenario>
//   solution   the stand-in answers price=9.99
//   none       no stand-in is subscribed
//   silent     the stand-in receives the request and never answers
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "solution";
bool isSilentStandIn = scenario == "silent";

var serverOptions = new SurlServerOptions
{
    ListenUrls = { "nats://127.0.0.1:0" },
    AllowAnonymous = true,
    RecordExchanges = true,
};
await using SurlServer server = await SurlServer.StartAsync(serverOptions);
Uri natsUrl = server.BoundUrls[0];
TimeSpan appTimeout = TimeSpan.FromSeconds(isSilentStandIn ? 3 : 10);
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Timeout = appTimeout });

// A first Curl.Api request sets the engine up, which takes seconds; make it before any timed one.
var warmUpRequest = new CurlRequest(HttpMethod.Post, $"{natsUrl}warm.up") { Body = "x"u8.ToArray() };
await client.SendAsync(warmUpRequest, CancellationToken.None);

if (scenario == "none")
{
    Console.WriteLine($"app: {await AskForPriceAsync()}");
    return 0;
}

// The stand-in: a NATS client over a TcpClient. It subscribes to prices.get and sends PING; the server's PONG
// says the SUB is in place, so the app's request starts only after that.
using var standInLimit = new CancellationTokenSource(TimeSpan.FromSeconds(20));
using var standInConnection = new TcpClient();
await standInConnection.ConnectAsync(natsUrl.Host, natsUrl.Port, standInLimit.Token);
NetworkStream standInStream = standInConnection.GetStream();
var standInReader = new StreamReader(standInStream, Encoding.ASCII);
await SendFromStandInAsync("CONNECT {\"verbose\":false}\r\nSUB prices.get 1\r\nPING\r\n");
await ReadUntilPongAsync();

Task<string> app = AskForPriceAsync();

// The request arrives as MSG <subject> <sid> <reply subject> <bytes>, then the payload.
string? requestLine = await ReadUntilRequestArrivesAsync();
string replySubject = requestLine!.Split(' ')[3];
string whatTheAppAsked = (await standInReader.ReadLineAsync(standInLimit.Token))!;
if (isSilentStandIn)
{
    Console.WriteLine($"the stand-in received: {whatTheAppAsked}");
    Console.WriteLine($"app: {await app}");
    return 0;
}

await SendFromStandInAsync($"PUB {replySubject} 10\r\nprice=9.99\r\n");
Console.WriteLine($"app got: {await app}");
Console.WriteLine($"the app asked: {whatTheAppAsked}");
Console.WriteLine($"reply subject: {replySubject}");

// The server's record: every byte each client sent, kept as it arrives. Look for both PUB lines, at most 5 s.
string appRequestLine = $"PUB prices.get {replySubject} 6\r\n";
string standInReplyLine = $"PUB {replySubject} 10\r\n";
await WaitForServerRecordOfBothAsync(appRequestLine, standInReplyLine);
Console.WriteLine($"server record, the app's request: {CountExchangesHolding(appRequestLine)}");
Console.WriteLine($"server record, the stand-in's reply: {CountExchangesHolding(standInReplyLine)}");
return 0;

Task SendFromStandInAsync(string text)
{
    byte[] bytes = Encoding.ASCII.GetBytes(text);
    return standInStream.WriteAsync(bytes, standInLimit.Token).AsTask();
}

async Task ReadUntilPongAsync()
{
    string? line;
    do
    {
        line = await standInReader.ReadLineAsync(standInLimit.Token);
    }
    while (line is not "PONG");
}

async Task<string?> ReadUntilRequestArrivesAsync()
{
    string? line = await standInReader.ReadLineAsync(standInLimit.Token);
    while (line is not null && !line.StartsWith("MSG prices.get ", StringComparison.Ordinal))
    {
        line = await standInReader.ReadLineAsync(standInLimit.Token);
    }

    return line;
}

async Task WaitForServerRecordOfBothAsync(string firstLine, string secondLine)
{
    Stopwatch waited = Stopwatch.StartNew();
    while (IsMissingFromServerRecord(firstLine, secondLine) && waited.Elapsed.TotalSeconds < 5)
    {
        await Task.Delay(100);
    }
}

bool IsMissingFromServerRecord(string firstLine, string secondLine)
{
    return CountExchangesHolding(firstLine) == 0 || CountExchangesHolding(secondLine) == 0;
}

int CountExchangesHolding(string text)
{
    return server.Exchanges
        .Select(exchange => Encoding.ASCII.GetString(exchange.Received))
        .Count(received => received.Contains(text, StringComparison.Ordinal));
}

// The app: a POST to nats://host:port/prices.get?request publishes the body with a reply subject of its own and
// answers with the first reply.
async Task<string> AskForPriceAsync()
{
    var priceRequest = new CurlRequest(HttpMethod.Post, $"{natsUrl}prices.get?request") { Body = "sku=A1"u8.ToArray() };
    try
    {
        CurlResponse response = await client.SendAsync(priceRequest, CancellationToken.None);
        await using Stream body = response.Body;
        return await new StreamReader(body).ReadToEndAsync();
    }
    catch (CurlException failed)
    {
        return $"CurlException {(int)failed.Code} {failed.Code}: {failed.Message}";
    }
}
