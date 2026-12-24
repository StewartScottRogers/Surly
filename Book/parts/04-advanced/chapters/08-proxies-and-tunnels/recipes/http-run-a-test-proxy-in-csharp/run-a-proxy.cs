// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# test of a client behind an HTTP proxy: Surl.Api runs an origin and a proxy in one server,
// Curl.Api fetches through the proxy, and the recorded exchanges show the request passing through.
// Run: dotnet run run-a-proxy.cs [-- outside|tunnel-outside|allowed|every-origin]
//   (no argument) fetch hello.txt from the origin through the proxy
//   outside        ask the proxy for an origin outside loopback, 192.0.2.1
//   tunnel-outside the same through a CONNECT tunnel
//   allowed        the same from a proxy started with --proxy-allow-origin 192.0.2.1
//   every-origin   start a proxy with --proxy-allow-origin * and print its log
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;

string scenario = args.Length > 0 ? args[0] : "fetch";

// One server: the origin on the first listen URL, a proxy on the second.
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    AdditionalArguments = { "--proxy", "http://127.0.0.1:0" },
    RecordExchanges = true,
    Log = serverLog,
    LogLevel = LogLevel.Info,
};
string[] allowOriginArguments = scenario switch
{
    "allowed" => ["--proxy-allow-origin", "192.0.2.1", "--head-timeout", "2"],
    "every-origin" => ["--proxy-allow-origin", "*"],
    _ => [],
};
foreach (string argument in allowOriginArguments)
{
    options.AdditionalArguments.Add(argument);
}

options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
Uri originUrl = server.BoundUrls[0];
Uri proxyUrl = server.BoundUrls[1];

if (scenario == "every-origin")
{
    Console.Write(serverLog.ToString());
    return 0;
}

// The client under test, with the proxy set for every request, as curl -x sets it.
bool shouldTunnel = scenario == "tunnel-outside";
await using CurlClient client = CurlClient.Create(new CurlClientOptions
{
    Proxy = new CurlProxyOptions { Proxy = proxyUrl.ToString(), HttpProxyTunnel = shouldTunnel },
});
string targetUrl = scenario == "fetch" ? $"{originUrl}hello.txt" : "http://192.0.2.1/hello.txt";

bool hasFetched = await FetchAndShowAsync(targetUrl);
if (!hasFetched)
{
    return 1;
}

await WaitForWholeRequestHeadsAsync();

// What each listener received: the request line, and the Via header if any.
foreach (SurlExchangeRecord exchange in server.Exchanges)
{
    Console.WriteLine(DescribeWhatTheListenerReceived(exchange));
}

return 0;

async Task<bool> FetchAndShowAsync(string url)
{
    try
    {
        CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, url), CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        string via = response.Headers.FirstOrDefault(header => header.Key == "Via").Value ?? "none";
        Console.WriteLine($"{response.StatusCode} {response.ReasonPhrase}, Via: {via}");
        if (response.StatusCode == 200)
        {
            Console.Write(text);
        }

        return true;
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"CurlException {(int)failure.Code} {failure.Code}: {failure.Message}");
        return false;
    }
}

// The record can trail the answer by a moment: look again until every exchange holds a whole
// request head, for up to 10 s.
async Task WaitForWholeRequestHeadsAsync()
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (DateTime.UtcNow < deadline)
    {
        bool isEveryHeadWhole = server.Exchanges.All(exchange => Encoding.ASCII.GetString(exchange.Received).Contains("\r\n\r\n"));
        if (isEveryHeadWhole)
        {
            return;
        }

        await Task.Delay(100);
    }
}

string DescribeWhatTheListenerReceived(SurlExchangeRecord exchange)
{
    string[] headLines = Encoding.ASCII.GetString(exchange.Received).Split("\r\n");
    IEnumerable<string> shownLines = headLines
        .Where(line => line.StartsWith("Via:") || line.StartsWith("Proxy-Connection:"))
        .Prepend(headLines[0]);
    string listenerName = exchange.ListenUrl == proxyUrl ? "proxy" : "origin";
    return $"{listenerName} received: {string.Join(" | ", shownLines)}";
}
