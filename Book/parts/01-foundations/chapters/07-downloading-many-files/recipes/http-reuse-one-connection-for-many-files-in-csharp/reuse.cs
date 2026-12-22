// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Fetches three files one after another from a Surl.Api server that records its exchanges, and
// counts the connections: Curl.Api's NumConnects per request, and the exchanges the server saw.
// Run: dotnet run reuse.cs [-- <case>]
//   shared      one CurlClient for all three requests (the default)
//   fresh       a new CurlClient for each request
//   close       one client, each request sending Connection: close
//   http1.0     one client, each request over HTTP/1.0
//   pause       one client, 2 s between requests
//   idle        one client, 2 s between requests, against a server with a 1 s idle timeout
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Curl.Api.Options.Http;
using Surl.Api;

string mode = args.Length > 0 ? args[0] : "shared";
bool shouldUseFreshClients = mode == "fresh";
bool shouldPauseBetweenRequests = mode is "pause" or "idle";

// The server: three small files in memory, every exchange recorded. For HTTP an exchange is one connection.
var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
if (mode == "idle")
{
    options.IdleTimeout = TimeSpan.FromSeconds(1);
}

string[] names = ["a.txt", "b.txt", "c.txt"];
foreach (string name in names)
{
    options.Files[name] = Encoding.UTF8.GetBytes($"file {name[0]}\n");
}

await using SurlServer server = await SurlServer.StartAsync(options);

// The first Curl.Api request in a process pays a one-time set-up; pay it on a client of its own.
await using (CurlClient warmUpClient = CurlClient.Create())
{
    var warmUpRequest = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}a.txt");
    CurlResponse first = await warmUpClient.SendAsync(warmUpRequest, CancellationToken.None);
    await first.Body.DisposeAsync();
}

int exchangesBefore = server.Exchanges.Count;

// The client: one, shared by every request, unless the case makes a fresh one each time.
CurlClient client = CurlClient.Create();
foreach (string name in names)
{
    bool isFirstRequest = name == names[0];
    if (shouldUseFreshClients && !isFirstRequest)
    {
        await client.DisposeAsync();
        client = CurlClient.Create();
    }

    await FetchAndReportAsync(client, name);

    bool isLastRequest = name == names[^1];
    if (shouldPauseBetweenRequests && !isLastRequest)
    {
        await Task.Delay(TimeSpan.FromSeconds(2));
    }
}

await client.DisposeAsync();
await WaitForExchangesToEndAsync();
Console.WriteLine($"exchanges the server saw: {server.Exchanges.Count - exchangesBefore}");
return 0;

async Task FetchAndReportAsync(CurlClient client, string name)
{
    CurlRequest request = RequestFor(name);
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using (Stream body = response.Body)
    {
        await body.CopyToAsync(Stream.Null);
    }

    // NumConnects: 1 when this request opened a connection, 0 when it reused one.
    Console.WriteLine($"{name}: {response.StatusCode}, NumConnects {response.Info.NumConnects}");
}

CurlRequest RequestFor(string name)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{name}");
    return mode switch
    {
        "close" => request with { Headers = [new("Connection", "close")] },
        "http1.0" => request with { Http = new CurlHttpOptions { HttpVersion = HttpVersion.Http10 } },
        _ => request,
    };
}

// The server records an exchange a moment after the client has gone, so wait (at most 10 s) until
// every exchange it started has ended before reading the record.
async Task WaitForExchangesToEndAsync()
{
    var startedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeStarted };
    var endedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded };
    var waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        bool haveAllEnded = server.FindEvents(endedQuery).Count >= server.FindEvents(startedQuery).Count;
        if (haveAllEnded)
        {
            return;
        }

        await Task.Delay(100);
    }
}
