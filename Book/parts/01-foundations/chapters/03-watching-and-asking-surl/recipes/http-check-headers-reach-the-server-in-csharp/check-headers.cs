// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that the headers a client adds to every request reach the server exactly once each,
// read from the request Surl.Api recorded.
// Run: dotnet run check-headers.cs [-- twice|empty|empty-on-purpose|no-accept]
//   (no argument) two requests, each with the API key and the trace ID once
//   twice         the caller adds the trace ID again, so it arrives twice
//   empty         the API key is given an empty value in Headers, which removes it
//   empty-on-purpose  the API key is named in EmptyHeaders, so it is sent with no value
//   no-accept     the request also removes the Accept header the client adds of its own
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "once";

var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

await using (CurlClient client = CurlClient.Create())
{
    for (int requestNumber = 1; requestNumber <= 2; requestNumber++)
    {
        CurlRequest request = BuildRequest(scenario, $"{server.BoundUrl}hello.txt", requestNumber);
        await SendAndDrainAsync(client, request);
    }
}

// The test: split what the server received into request heads and count each header in each.
await WaitForEveryExchangeToEndAsync(server);
bool didEveryHeaderArriveOnce = true;
foreach (string requestHead in ReadReceivedRequestHeads(server))
{
    bool didThisHeadPass = CountAndReportHeaders(requestHead);
    if (!didThisHeadPass)
    {
        didEveryHeaderArriveOnce = false;
    }
}

Console.WriteLine(didEveryHeaderArriveOnce ? "each header arrived once" : "a header did not arrive exactly once");
return didEveryHeaderArriveOnce ? 0 : 1;

// The client under test: every request gets the API key and a trace ID.
static CurlRequest BuildRequest(string scenario, string url, int requestNumber)
{
    bool shouldSendKeyEmpty = scenario == "empty-on-purpose";
    bool shouldRemoveAccept = scenario == "no-accept";

    List<KeyValuePair<string, string>> headers = [];
    if (!shouldSendKeyEmpty)
    {
        string apiKey = scenario == "empty" ? "" : "k123";
        headers.Add(new("X-Api-Key", apiKey));
    }

    headers.Add(new("X-Trace-Id", $"7f3a9c-{requestNumber}"));
    if (scenario == "twice")
    {
        headers.Add(new("X-Trace-Id", "from-the-caller"));
    }

    return new CurlRequest(HttpMethod.Get, url)
    {
        Headers = headers,
        EmptyHeaders = shouldSendKeyEmpty ? ["X-Api-Key"] : [],
        RemovedHeaders = shouldRemoveAccept ? ["Accept"] : [],
    };
}

// The body is drained so the kept-alive connection is free for the next request.
static async Task SendAndDrainAsync(CurlClient client, CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
}

// These requests have no body, so what lies between two blank lines is exactly one request head.
static string[] ReadReceivedRequestHeads(SurlServer server)
{
    IEnumerable<string> receivedTexts = server.Exchanges
        .Select(exchange => Encoding.ASCII.GetString(exchange.Received));
    string allReceived = string.Concat(receivedTexts);
    return allReceived.Split("\r\n\r\n", StringSplitOptions.RemoveEmptyEntries);
}

// Prints the request line and each header's count; true when the API key and trace ID arrived once.
// Accept is counted for the reader but may be absent, since a request can remove it.
static bool CountAndReportHeaders(string requestHead)
{
    string[] headLines = requestHead.Split("\r\n");
    Console.WriteLine(headLines[0]);

    bool didEachArriveOnce = true;
    foreach (string headerName in new[] { "X-Api-Key", "X-Trace-Id", "Accept" })
    {
        string[] matchingLines = FindHeaderLines(headLines, headerName);
        Console.WriteLine($"  {headerName}: {matchingLines.Length} [{string.Join(" | ", matchingLines)}]");

        bool mustArriveOnce = headerName != "Accept";
        if (mustArriveOnce && matchingLines.Length != 1)
        {
            didEachArriveOnce = false;
        }
    }

    return didEachArriveOnce;
}

static string[] FindHeaderLines(string[] headLines, string headerName) =>
    headLines
        .Skip(1)
        .Where(headLine => headLine.StartsWith(headerName + ":", StringComparison.OrdinalIgnoreCase))
        .ToArray();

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
