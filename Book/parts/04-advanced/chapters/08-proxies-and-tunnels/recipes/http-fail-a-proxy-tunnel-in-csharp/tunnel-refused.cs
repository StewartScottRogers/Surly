// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# test of a client whose proxy refuses to open a tunnel: Surl.Api runs an origin and a proxy
// whose fault rule answers every CONNECT with 503, and Curl.Api fetches through it.
// Run: dotnet run tunnel-refused.cs -- <case>
//   refused   an https:// URL through the proxy, which needs a tunnel (the default)
//   forward   an http:// URL through the same proxy, forwarded without a tunnel
//   busy      an http:// URL the origin itself answers with 503
//   forced    the http:// URL again, with HttpProxyTunnel asking for a tunnel
//   seen      what the server logged and recorded of a refused tunnel
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;

string scenario = args.Length > 0 ? args[0] : "refused";

// One server: the origin over http and https with the certificate openssl wrote, and a proxy
// listener beside it. Two fault rules: CONNECT on the proxy is answered 503, and so is the origin's
// /busy.txt. The server records every exchange and logs at verbose.
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0", "https://127.0.0.1:0" },
    AdditionalArguments = { "--proxy", "http://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    Faults =
    {
        SurlFault.ProtocolError("503") with { Scheme = "http-proxy", Command = "CONNECT" },
        SurlFault.ProtocolError("503") with { Scheme = "http", Path = "/busy.txt" },
    },
    RecordExchanges = true,
    Log = TextWriter.Synchronized(serverLog),
    LogLevel = LogLevel.Verbose,
};
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
Uri plainOriginUrl = server.BoundUrls[0];
Uri secureOriginUrl = server.BoundUrls[1];
Uri proxyUrl = server.BoundUrls[2];

// The client under test: every request through the proxy, the origin's certificate trusted.
bool shouldForceTunnel = scenario == "forced";
await using CurlClient client = CurlClient.Create(new CurlClientOptions
{
    Proxy = new CurlProxyOptions { Proxy = proxyUrl.ToString(), HttpProxyTunnel = shouldForceTunnel },
    Tls = new CurlTlsOptions { Origin = new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem" } },
    Timeout = TimeSpan.FromSeconds(20),
});

string requestedUrl = scenario switch
{
    "refused" or "seen" => $"{secureOriginUrl}hello.txt",
    "busy" => $"{plainOriginUrl}busy.txt",
    _ => $"{plainOriginUrl}hello.txt",
};
Console.WriteLine(await FetchAsync(requestedUrl));

if (scenario == "seen")
{
    await server.StopAsync();
    ShowWhatTheServerSaw();
}

return 0;

async Task<string> FetchAsync(string url)
{
    try
    {
        CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, url), CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        return $"{response.StatusCode}, {text.TrimEnd()}";
    }
    catch (CurlException failure)
    {
        return $"CurlException {(int)failure.Code} {failure.Code}: {failure.Message}";
    }
}

// The proxy's line naming the rule, and how many exchanges reached the https origin.
void ShowWhatTheServerSaw()
{
    string faultRuleLine = serverLog
        .ToString()
        .Split('\n')
        .First(line => line.Contains("by fault rule"));
    Console.WriteLine(faultRuleLine.TrimEnd());

    int exchangesAtSecureOrigin = server.Exchanges.Count(exchange => exchange.ListenUrl == secureOriginUrl);
    Console.WriteLine($"exchanges at the https origin: {exchangesAtSecureOrigin}");
}
