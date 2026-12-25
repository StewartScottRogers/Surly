// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that asserts a client used the right listener: one in-process server listens on two HTTP
// URLs and an FTP one, the client fetches a report, and the test reads the ListenUrl of its exchange.
// Run: dotnet run assert-listener.cs [-- app | other | host | ftp | no-anonymous]
//   app (default)  the client uses the app listener: the assertion holds
//   other          the client is configured with the other HTTP listener
//   host           the client connects to the other listener with a Host naming the app listener
//   ftp            the client fetches over the FTP listener
//   no-anonymous   the same FTP fetch on a server without AllowAnonymous
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;

string scenario = args.Length > 0 ? args[0] : "app";

// One server, three listeners on free ports, one report. The log is kept at the default level.
var log = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0", "http://127.0.0.1:0", "ftp://127.0.0.1:0" },
    AllowAnonymous = scenario != "no-anonymous",
    RecordExchanges = true,
    Log = TextWriter.Synchronized(log),
    LogLevel = LogLevel.Info,
};
options.Files["report.csv"] = "id,total\n1,40\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
Uri appListenerUrl = server.BoundUrls[0];
Uri otherListenerUrl = server.BoundUrls[1];
Uri ftpListenerUrl = server.BoundUrls[2];
Console.WriteLine($"app listener: {appListenerUrl}");

// The client under test.
CurlRequest request = scenario switch
{
    "other" => new CurlRequest(HttpMethod.Get, $"{otherListenerUrl}report.csv"),
    "host" => new CurlRequest(HttpMethod.Get, $"{otherListenerUrl}report.csv") { Headers = [new("Host", appListenerUrl.Authority)] },
    "ftp" or "no-anonymous" => new CurlRequest(HttpMethod.Get, $"{ftpListenerUrl}report.csv"),
    _ => new CurlRequest(HttpMethod.Get, $"{appListenerUrl}report.csv"),
};
try
{
    await FetchAsync(request);
}
catch (CurlException refused)
{
    Console.WriteLine($"client: CurlException {refused.Code}");
    return 1;
}

// Wait, at most 10 s, for the client's exchange to end; the record is then whole.
var exchangeEnded = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded };
SurlExchangeRecord exchange = await server.WaitForExchangeAsync(exchangeEnded, TimeSpan.FromSeconds(10));
Console.WriteLine($"exchange {exchange.ExchangeId}: {exchange.ListenUrl}, scheme {exchange.Scheme}, Host {HostHeaderOf(exchange)}");

PrintLogLinesForExchanges();
int appListenerExchangeCount = server.FindExchanges(new SurlEventQuery { ListenUrl = appListenerUrl }).Count();
Console.WriteLine($"exchanges through the app listener: {appListenerExchangeCount}");

// The assertion: the client's exchange came through the app listener.
bool didComeThroughAppListener = exchange.ListenUrl == appListenerUrl;
if (didComeThroughAppListener)
{
    Console.WriteLine("PASS: the fetch came through the app listener");
    return 0;
}

Console.WriteLine($"FAIL: the fetch came through {exchange.ListenUrl}, not the app listener");
return 1;

async Task FetchAsync(CurlRequest request)
{
    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
}

string HostHeaderOf(SurlExchangeRecord exchange)
{
    const string HostPrefix = "Host: ";
    string head = Encoding.ASCII.GetString(exchange.Received);
    string? hostLine = head
        .Split("\r\n")
        .FirstOrDefault(line => line.StartsWith(HostPrefix, StringComparison.Ordinal));
    if (hostLine is null)
    {
        return "(none)";
    }

    return hostLine[HostPrefix.Length..];
}

// The log's line for each exchange names the scheme, the listener and the client.
void PrintLogLinesForExchanges()
{
    IEnumerable<string> openedLines = log.ToString()
        .Split('\n')
        .Where(line => line.Contains(" opened: ", StringComparison.Ordinal));
    foreach (string line in openedLines)
    {
        Console.WriteLine($"log: {line.TrimEnd('\r')}");
    }
}
