// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// One CurlClient with its user agent and timeouts set once, and a test that reads, from what
// Surl.Api recorded, the User-Agent each request arrived with.
// Run: dotnet run client-defaults.cs [-- override|bare|timeout]
//   (no argument) three requests through the configured client
//   override      the second request sets its own user agent
//   bare          the same three requests through a client with no options
//   timeout       a request to a path the server holds for 5 seconds
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string mode = args.Length > 0 ? args[0] : "defaults";

var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
options.Files["slow.txt"] = "late\n"u8.ToArray();
options.Faults.Add(SurlFault.Delay(TimeSpan.FromSeconds(5)) with { Stage = FaultStage.Command, Path = "/slow.txt" });
await using SurlServer server = await SurlServer.StartAsync(options);

// The defaults, set once: every request this client makes carries them.
var defaults = new CurlClientOptions
{
    UserAgent = "report-tests/1.0",
    Timeout = TimeSpan.FromSeconds(2),
    ConnectTimeout = TimeSpan.FromSeconds(5),
};
await using CurlClient client = mode == "bare" ? CurlClient.Create() : CurlClient.Create(defaults);

if (mode == "timeout")
{
    await ShowTimeoutAsync(client, server.BoundUrl);
    return 0;
}

for (int requestNumber = 1; requestNumber <= 3; requestNumber++)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt");
    bool shouldOverrideUserAgent = mode == "override" && requestNumber == 2;
    if (shouldOverrideUserAgent)
    {
        // One request may set its own; the client's default is untouched for the next.
        request = request with { Http = new CurlHttpOptions { UserAgent = "one-off/2.0" } };
    }

    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
}

// The test: the User-Agent line of each request head the server received, in order.
string received = await ReadThreeRequestHeadsAsync(server);
bool hasEveryRequestCarriedDefault = true;
int requestCount = 0;
foreach (string requestHead in received.Split("\r\n\r\n", StringSplitOptions.RemoveEmptyEntries))
{
    requestCount++;
    string? userAgentLine = requestHead
        .Split("\r\n")
        .FirstOrDefault(line => line.StartsWith("User-Agent:", StringComparison.OrdinalIgnoreCase));
    Console.WriteLine($"request {requestCount}: {userAgentLine ?? "(no User-Agent)"}");

    if (userAgentLine != "User-Agent: report-tests/1.0")
    {
        hasEveryRequestCarriedDefault = false;
    }
}

Console.WriteLine(hasEveryRequestCarriedDefault ? "every request carried the default" : "not every request carried the default");
return hasEveryRequestCarriedDefault ? 0 : 1;

static async Task ShowTimeoutAsync(CurlClient client, Uri serverUrl)
{
    Stopwatch clock = Stopwatch.StartNew();
    try
    {
        var request = new CurlRequest(HttpMethod.Get, $"{serverUrl}slow.txt");
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        await body.CopyToAsync(Stream.Null);
        Console.WriteLine($"answered: {response.StatusCode}");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"failed: {failure.Code}");
    }

    bool hasGivenUpEarly = clock.Elapsed < TimeSpan.FromSeconds(5);
    Console.WriteLine($"gave up before the server answered: {(hasGivenUpEarly ? "yes" : "no")}");
}

// Every exchange's received bytes, as one string. The record can trail the client by a moment,
// so read it again until it holds all three heads, for up to 10 s.
static async Task<string> ReadThreeRequestHeadsAsync(SurlServer server)
{
    string received = ReadEverythingReceived(server);
    Stopwatch waited = Stopwatch.StartNew();
    while (CountRequestHeads(received) < 3 && waited.Elapsed.TotalSeconds < 10)
    {
        await Task.Delay(100);
        received = ReadEverythingReceived(server);
    }

    return received;
}

static string ReadEverythingReceived(SurlServer server)
{
    IEnumerable<string> receivedPerExchange = server.Exchanges
        .Select(exchange => Encoding.ASCII.GetString(exchange.Received));
    return string.Concat(receivedPerExchange);
}

static int CountRequestHeads(string received) => received.Split("\r\n\r\n").Length - 1;
