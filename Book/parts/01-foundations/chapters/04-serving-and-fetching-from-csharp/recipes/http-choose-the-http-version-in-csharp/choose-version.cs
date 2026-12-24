// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Asks a Surl.Api server for one file in each HTTP version a test may care about, and prints the
// version asked for, the version the response came in, and the request line the server received.
// Run: dotnet run choose-version.cs [-- upgrade]
//   (no argument) HTTP/1.0, HTTP/1.1 and HTTP/2 with prior knowledge
//   upgrade       HTTP/2 without prior knowledge: an HTTP/1.1 request offering to upgrade
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Curl.Api.Options.Http;
using Surl.Api;

bool isUpgradeCase = args is ["upgrade"];
HttpVersion[] versions = isUpgradeCase
    ? [HttpVersion.Http2]
    : [HttpVersion.Http10, HttpVersion.Http11, HttpVersion.Http2PriorKnowledge];

var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

foreach (HttpVersion version in versions)
{
    // One client per version, so each request has a connection of its own.
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt")
    {
        Http = new CurlHttpOptions { HttpVersion = version },
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using (Stream body = response.Body)
    {
        await body.CopyToAsync(Stream.Null);
    }

    string[] requestHead = await ReadNewestRequestHeadAsync(server);
    string requestLine = requestHead[0];
    string? upgradeHeader = requestHead.FirstOrDefault(
        line => line.StartsWith("Upgrade:", StringComparison.OrdinalIgnoreCase));

    string connectionNote = AsksToCloseConnection(response) ? ", Connection: close" : "";
    string upgradeNote = upgradeHeader is null ? "" : $" ({upgradeHeader})";
    Console.WriteLine($"{version}: answered in {response.Version}, {response.StatusCode}{connectionNote}");
    Console.WriteLine($"  server received: {requestLine}{upgradeNote}");
}

return 0;

// What the server received, as lines: the newest exchange holds the request line and any Upgrade header.
// The record can trail the client by a moment, so read it again until it holds a whole head, for up to 10 s.
static async Task<string[]> ReadNewestRequestHeadAsync(SurlServer server)
{
    string received = Encoding.ASCII.GetString(server.Exchanges[^1].Received);
    Stopwatch waited = Stopwatch.StartNew();
    while (!received.Contains("\r\n\r\n") && waited.Elapsed.TotalSeconds < 10)
    {
        await Task.Delay(100);
        received = Encoding.ASCII.GetString(server.Exchanges[^1].Received);
    }

    return received.Split("\r\n");
}

static bool AsksToCloseConnection(CurlResponse response)
{
    return response.Headers.Any(header =>
        header.Key.Equals("Connection", StringComparison.OrdinalIgnoreCase)
        && header.Value == "close");
}
