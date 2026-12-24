// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# test of a client that reaches its proxy over TLS: Surl.Api runs an https proxy with its own
// certificate and an https origin with another, and Curl.Api fetches through the proxy with separate
// trust settings for each.
// Run: dotnet run https-proxy.cs -- <case>
//   fetch           an http:// origin through the https proxy, trusting the proxy (the default)
//   untrusted       the same, trusting nothing
//   origin-trust    the same, with the proxy's certificate given as the origin's authority
//   seen            the proxy's log line for the forwarded request
//   both            an https:// origin through the proxy, trusting each with its own certificate
//   swapped         the same, with the two certificates swapped
//   origin-unchecked  the origin's check skipped, the proxy trusted by nobody
//   proxy-unchecked   the proxy's check skipped, the origin trusted
//   no-certificate  starting an https proxy with no certificate
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;

string scenario = args.Length > 0 ? args[0] : "fetch";

if (scenario == "no-certificate")
{
    await StartProxyWithoutCertificateAsync();
    return 0;
}

// The proxy's server: an https proxy listener with the proxy's certificate, logging at verbose, and a
// plain http origin beside it (Surl.Api needs one listen URL that is not a proxy).
var proxyLog = new StringWriter();
var proxyOptions = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    AdditionalArguments = { "--proxy", "https://127.0.0.1:0" },
    CertificateFile = "proxy.pem",
    KeyFile = "proxy.key",
    Log = TextWriter.Synchronized(proxyLog),
    LogLevel = LogLevel.Verbose,
};
proxyOptions.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer proxyServer = await SurlServer.StartAsync(proxyOptions);
Uri plainOriginUrl = proxyServer.BoundUrls[0];
Uri proxyUrl = proxyServer.BoundUrls[1];

// The https origin, with a certificate of its own.
var originOptions = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    CertificateFile = "origin.pem",
    KeyFile = "origin.key",
};
originOptions.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer originServer = await SurlServer.StartAsync(originOptions);
Uri secureOriginUrl = originServer.BoundUrl;

// The client: CurlTlsOptions.Proxy checks the proxy, CurlTlsOptions.Origin the origin.
var trustsProxyCertificate = new CurlTlsPeerOptions { CertificateAuthorityFile = "proxy.pem" };
var trustsOriginCertificate = new CurlTlsPeerOptions { CertificateAuthorityFile = "origin.pem" };
var skipsCheck = new CurlTlsPeerOptions { VerifyPeer = false, VerifyHost = false };
var trustsNothing = new CurlTlsPeerOptions();
(CurlTlsPeerOptions proxyTrust, CurlTlsPeerOptions originTrust, Uri originUrl) = scenario switch
{
    "untrusted" => (trustsNothing, trustsNothing, plainOriginUrl),
    "origin-trust" => (trustsNothing, trustsProxyCertificate, plainOriginUrl),
    "both" => (trustsProxyCertificate, trustsOriginCertificate, secureOriginUrl),
    "swapped" => (trustsOriginCertificate, trustsProxyCertificate, secureOriginUrl),
    "origin-unchecked" => (trustsNothing, skipsCheck, secureOriginUrl),
    "proxy-unchecked" => (skipsCheck, trustsOriginCertificate, secureOriginUrl),
    _ => (trustsProxyCertificate, trustsNothing, plainOriginUrl),
};
await using CurlClient client = CurlClient.Create(new CurlClientOptions
{
    Proxy = new CurlProxyOptions { Proxy = proxyUrl.ToString() },
    Tls = new CurlTlsOptions { Proxy = proxyTrust, Origin = originTrust },
    Timeout = TimeSpan.FromSeconds(20),
});
Console.WriteLine(await FetchAsync($"{originUrl}hello.txt"));

if (scenario == "seen")
{
    await proxyServer.StopAsync();
    string forwardedLine = proxyLog
        .ToString()
        .Split('\n')
        .First(line => line.Contains("Forwarded GET"));
    Console.WriteLine(forwardedLine.TrimEnd());
}

return 0;

static async Task StartProxyWithoutCertificateAsync()
{
    try
    {
        await using SurlServer unexpectedlyStarted = await SurlServer.StartAsync(new SurlServerOptions
        {
            ListenUrls = { "http://127.0.0.1:0" },
            AdditionalArguments = { "--proxy", "https://127.0.0.1:0" },
        });
        Console.WriteLine("started");
    }
    catch (SurlServerStartException refusal)
    {
        Console.WriteLine($"SurlServerStartException {refusal.ExitCode}: {refusal.Message}");
    }
}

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
        return $"CurlException {(int)failure.Code} {failure.Code}";
    }
}
