// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that proves a client went through its proxy: one SurlServer is the origin and the proxy,
// and every request the origin received is checked for the proxy's Via header.
// Run: dotnet run program.cs -- <scenario>
//   proxied  the client fetches hello.txt and prices.json through the proxy
//   bypass   it fetches hello.txt through the proxy, then once more without it
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Surl.Api;

string scenario = args[0];

// The origin is the listen URL; --proxy adds the proxy listener. RecordExchanges keeps what each received.
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    RecordExchanges = true,
};
options.AdditionalArguments.Add("--proxy");
options.AdditionalArguments.Add("http://127.0.0.1:0");
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
options.Files["prices.json"] = "{\"widget\": 3}\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
Uri origin = server.BoundUrls[0];
Uri proxy = server.BoundUrls[1];

// The client under test, set to use the proxy (curl -x), and the same client without it.
var proxyOptions = new CurlProxyOptions { Proxy = proxy.ToString() };
await using CurlClient clientThroughProxy = CurlClient.Create(new CurlClientOptions { Proxy = proxyOptions });
await using CurlClient directClient = CurlClient.Create();

if (scenario == "proxied")
{
    await FetchAsync(clientThroughProxy, "hello.txt");
    await FetchAsync(clientThroughProxy, "prices.json");
}
else
{
    await FetchAsync(clientThroughProxy, "hello.txt");
    await FetchAsync(directClient, "hello.txt");
}

int requestsForwardedByProxy = RequestHeadsReceivedBy(proxy)
    .Count(head => head.StartsWith($"GET {origin}"));
List<string> headsAtOrigin = RequestHeadsReceivedBy(origin).ToList();
int headsViaProxy = headsAtOrigin.Count(head => head.Contains("\r\nVia: 1.1 surl"));
int headsDirect = headsAtOrigin.Count - headsViaProxy;

Console.WriteLine($"proxy received {requestsForwardedByProxy} requests for the origin");
Console.WriteLine($"origin: {headsViaProxy} via the proxy, {headsDirect} direct");

bool didEveryRequestUseProxy = headsDirect == 0;
return didEveryRequestUseProxy ? 0 : 1;

async Task FetchAsync(CurlClient client, string path)
{
    var request = new CurlRequest(HttpMethod.Get, $"{origin}{path}");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    byte[] buffer = new byte[64];
    int bodyLength = await body.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false);
    string via = ViaHeaderOf(response);
    Console.WriteLine($"{path}: {response.StatusCode}, {bodyLength} bytes, Via: {via}");
}

string ViaHeaderOf(CurlResponse response)
{
    return response.Headers
        .FirstOrDefault(header => header.Key.Equals("Via", StringComparison.OrdinalIgnoreCase))
        .Value ?? "none";
}

// The test: every request head a listener received. One connection can carry several requests,
// so the heads are split at the blank line that ends each (GET has no body).
IEnumerable<string> RequestHeadsReceivedBy(Uri listener)
{
    return server.Exchanges
        .Where(exchange => exchange.ListenUrl == listener)
        .Select(exchange => Encoding.ASCII.GetString(exchange.Received))
        .SelectMany(text => text.Split("\r\n\r\n", StringSplitOptions.RemoveEmptyEntries));
}
