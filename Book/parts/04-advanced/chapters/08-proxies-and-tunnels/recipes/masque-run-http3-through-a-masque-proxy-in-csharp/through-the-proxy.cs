// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# job fetches over HTTP/3 through a MASQUE proxy with Curl.Api and its `masque` extension option.
// A Surl.Api server answers over HTTP/3; masque-proxy.py plays the proxy and relays the QUIC datagrams.
// Run: dotnet run through-the-proxy.cs -- <case>
//   fetch             fetch hello.txt from surl.test, a name only the proxy resolves (the default)
//   no-proxy-option   the same request without the extension option
//   refused           a name the proxy cannot resolve
//   wrong-path        a template path the proxy does not serve
//   no-listener       a proxy address nobody listens at
//   no-variable       a template that names no variable
//   ftp-template      a template whose scheme is not http or https
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Http;
using Curl.Api.Options.Tls;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "fetch";

// The server: HTTPS with the certificate and key from setup, and --http3, which has no property.
var serverOptions = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    RecordExchanges = true,
};
serverOptions.AdditionalArguments.Add("--http3");
serverOptions.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(serverOptions);
int serverPort = server.BoundUrl.Port;

int proxyPort = FindFreeTcpPort();
int deadPort = FindFreeTcpPort();
string host = scenario == "refused" ? "nowhere.test" : "surl.test";
string url = $"https://{host}:{serverPort}/hello.txt";
string template = scenario switch
{
    "wrong-path" => $"http://127.0.0.1:{proxyPort}/masque/{{target_host}}/{{target_port}}/",
    "no-listener" => $"http://127.0.0.1:{deadPort}/udp/{{target_host}}/{{target_port}}/",
    "no-variable" => $"http://127.0.0.1:{proxyPort}/udp/",
    "ftp-template" => $"ftp://127.0.0.1:{proxyPort}/udp/{{target_host}}/{{target_port}}/",
    _ => $"http://127.0.0.1:{proxyPort}/udp/{{target_host}}/{{target_port}}/",
};

using Process proxy = await StartProxyAsync(proxyPort);
try
{
    var tlsOptions = new CurlTlsOptions
    {
        Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = File.ReadAllBytes("server.pem") },
    };
    await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = tlsOptions });

    // The proxy is one extension option: its name as `curl --extended-help` gives it, and the template.
    var request = new CurlRequest(HttpMethod.Get, url)
    {
        Http = new CurlHttpOptions { HttpVersion = Curl.Api.Options.Http.HttpVersion.Http3Only },
        ExtensionOptions = scenario == "no-proxy-option" ? [] : [new("masque", template)],
    };

    Console.WriteLine(await FetchAsync(client, request));
    if (scenario == "fetch")
    {
        Console.WriteLine($"the proxy opened {await proxy.StandardOutput.ReadLineAsync()}");
        Console.WriteLine(await DidServerSeeQuicAsync() ? "the server saw QUIC" : "the server saw TCP");
    }
}
finally
{
    // Stop only the proxy this program started, by its own process handle.
    proxy.Kill(entireProcessTree: true);
}

return 0;

static async Task<string> FetchAsync(CurlClient client, CurlRequest request)
{
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        return $"HTTP/{response.Version} {(int)response.StatusCode}, {text.TrimEnd()}";
    }
    catch (CurlException failure)
    {
        return $"CurlException {(int)failure.Code} {failure.Code}: {failure.Message}";
    }
}

static int FindFreeTcpPort()
{
    using var probe = new TcpListener(IPAddress.Loopback, 0);
    probe.Start();
    return ((IPEndPoint)probe.LocalEndpoint).Port;
}

// Starts masque-proxy.py and waits for the line it prints once it listens. The proxy then prints
// one line for each tunnel it opens, which is what the fetch case reads.
static async Task<Process> StartProxyAsync(int proxyPort)
{
    var startInfo = new ProcessStartInfo("python3")
    {
        RedirectStandardOutput = true,
        UseShellExecute = false,
    };
    foreach (string argument in new[] { "masque-proxy.py", proxyPort.ToString(), "--host", "surl.test=127.0.0.1" })
    {
        startInfo.ArgumentList.Add(argument);
    }

    Process proxy = Process.Start(startInfo)!;
    string? firstLine = await proxy.StandardOutput.ReadLineAsync();
    if (firstLine is null || !firstLine.StartsWith("MASQUE proxy on "))
    {
        proxy.Kill(entireProcessTree: true);
        throw new InvalidOperationException("the proxy wrote no listening line");
    }

    return proxy;
}

// A QUIC exchange records its bytes per QUIC stream; a TCP one has no stream IDs. The record can
// trail the answer by a moment, so look again until it is there, for up to 10 s.
async Task<bool> DidServerSeeQuicAsync()
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (!HasQuicExchange() && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
    }

    return HasQuicExchange();
}

bool HasQuicExchange() => server.Exchanges.Any(exchange => exchange.Chunks.Any(chunk => chunk.StreamId is not null));
