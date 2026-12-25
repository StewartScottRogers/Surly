// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# test of a client that reaches an HTTPS origin through a proxy: Surl.Api runs a TLS origin and
// a proxy in one server that records and logs what it sees, and Curl.Api fetches through a CONNECT tunnel.
// Run: dotnet run tunnel.cs -- <case>
//   fetch        fetch hello.txt through the http proxy (the default)
//   seen         what the proxy recorded and logged of that fetch
//   untrusted    the same fetch without trusting the origin's certificate
//   https-proxy  through the https proxy, trusting both certificates
//   proxy-only   through the https proxy, trusting only the origin's certificate
//   refused      through a proxy whose fault rule answers CONNECT with 503
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;

string scenario = args.Length > 0 ? args[0] : "fetch";

// One server: the TLS origin on the listen URL, with the certificate and key openssl wrote, and an
// http and an https proxy listener beside it. It records every exchange and logs at verbose.
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    AdditionalArguments = { "--proxy", "http://127.0.0.1:0", "--proxy", "https://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    RecordExchanges = true,
    Log = TextWriter.Synchronized(serverLog),
    LogLevel = LogLevel.Verbose,
};
if (scenario == "refused")
{
    options.AdditionalArguments.Add("--fault");
    options.AdditionalArguments.Add("error;scheme=http-proxy;command=CONNECT;reply=503");
}

options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
Uri originUrl = server.BoundUrls[0];
Uri httpProxyUrl = server.BoundUrls[1];
Uri httpsProxyUrl = server.BoundUrls[2];

// The client under test: the proxy for every request, and separate TLS trust for origin and proxy.
bool isThroughHttpsProxy = scenario is "https-proxy" or "proxy-only";
bool shouldTrustOrigin = scenario != "untrusted";
bool shouldTrustProxy = scenario == "https-proxy";
Uri chosenProxyUrl = isThroughHttpsProxy ? httpsProxyUrl : httpProxyUrl;
await using CurlClient client = CurlClient.Create(new CurlClientOptions
{
    Proxy = new CurlProxyOptions { Proxy = chosenProxyUrl.ToString() },
    Tls = new CurlTlsOptions
    {
        Origin = TrustFor(shouldTrustOrigin),
        Proxy = TrustFor(shouldTrustProxy),
    },
});

bool hasFetched = await FetchAndShowAsync($"{originUrl}hello.txt");
bool shouldShowRecord = hasFetched && scenario == "seen";
if (shouldShowRecord)
{
    await WaitForBothRequestHeadsAsync();
    ShowWhatCrossedTheProxy();
}

return 0;

static CurlTlsPeerOptions TrustFor(bool shouldTrustServerCertificate)
{
    if (shouldTrustServerCertificate)
    {
        return new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem" };
    }

    return new CurlTlsPeerOptions();
}

async Task<bool> FetchAndShowAsync(string url)
{
    try
    {
        CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, url), CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        Console.WriteLine($"{response.StatusCode}, {text.TrimEnd()}");
        return true;
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"CurlException {(int)failure.Code} {failure.Code}: {failure.Message}");
        return false;
    }
}

// The record can trail the answer by a moment: look again until the proxy and the origin each
// hold a whole request head, for up to 10 s.
async Task WaitForBothRequestHeadsAsync()
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (!HaveBothRecordedARequestHead() && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
    }
}

bool HaveBothRecordedARequestHead()
{
    return HasRecordedARequestHead(httpProxyUrl) && HasRecordedARequestHead(originUrl);
}

bool HasRecordedARequestHead(Uri listenUrl)
{
    return server.Exchanges
        .Where(exchange => exchange.ListenUrl == listenUrl)
        .Any(exchange => Encoding.Latin1.GetString(exchange.Received).Contains("\r\n\r\n"));
}

// What crossed the proxy: the CONNECT head in clear, then only TLS records.
void ShowWhatCrossedTheProxy()
{
    SurlExchangeRecord proxyExchange = server.Exchanges.Single(exchange => exchange.ListenUrl == httpProxyUrl);
    string receivedByProxy = Encoding.Latin1.GetString(proxyExchange.Received);
    Console.WriteLine($"the proxy received: {receivedByProxy.Split("\r\n")[0]}");
    bool isRequestVisibleToProxy = receivedByProxy.Contains("GET /hello.txt");
    Console.WriteLine($"GET /hello.txt in the proxy's bytes: {(isRequestVisibleToProxy ? "yes" : "no")}");

    SurlExchangeRecord originExchange = server.Exchanges.Single(exchange => exchange.ListenUrl == originUrl);
    string originRequestLine = Encoding.Latin1.GetString(originExchange.Received).Split("\r\n")[0];
    Console.WriteLine($"the origin received over {originExchange.Scheme}: {originRequestLine}");

    // The proxy's lines of the log: those of its exchange number, #N.
    string[] proxyLogLines = serverLog
        .ToString()
        .Split('\n')
        .Where(line => line.StartsWith($"#{proxyExchange.ExchangeId} "))
        .ToArray();
    Console.WriteLine(proxyLogLines.First(line => line.Contains("< CONNECT ")).TrimEnd());
    Console.WriteLine(proxyLogLines.First(line => line.Contains("Tunnelling to ")).TrimEnd());
}
