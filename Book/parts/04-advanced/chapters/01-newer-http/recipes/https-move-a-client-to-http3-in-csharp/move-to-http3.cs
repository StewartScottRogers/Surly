// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A CurlClient with an alt-svc file learns from a Surl.Api server's Alt-Svc header that it
// serves HTTP/3, and its next request uses it; the server's record shows which went over QUIC.
// Run: dotnet run move-to-http3.cs [-- none | http1.1]
//   (no argument) the second request asks for HttpVersion.Http3
//   none          the second request has no version option (HttpVersion.None)
//   http1.1       the second request asks for HttpVersion.Http11
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Options.Http;
using Curl.Api.Options.Tls;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "";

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

ReadOnlyMemory<byte>? certificateAuthority = File.ReadAllBytes("server.pem");
var tlsOptions = new CurlTlsOptions { Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = certificateAuthority } };
await WarmUpCurlApiAsync();

// The client trusts server.pem and keeps its alt-svc cache in alt-svc.txt, open to every version.
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = tlsOptions });
File.Delete("alt-svc.txt");
client.AltSvc.Use(Path.GetFullPath("alt-svc.txt"), AltSvcControl.H1 | AltSvcControl.H2 | AltSvcControl.H3);

// First request: nothing known yet, so TCP; the answer's Alt-Svc lands in the file.
await FetchAndReportAsync("first", HttpVersion.None);
await PrintSavedAltSvcEntriesAsync();

// Second request: the entry is read before it connects. HappyEyeballsTimeout holds TCP back 4 s
// while QUIC finishes its handshake.
await FetchAndReportAsync("second", SecondRequestVersion());
return 0;

// The first Curl.Api request in a process pays a one-time set-up, and so does the first over QUIC;
// pay both on a client of its own, so the requests that count neither wait nor find a connection.
async Task WarmUpCurlApiAsync()
{
    await using CurlClient warmUpClient = CurlClient.Create(new CurlClientOptions { Tls = tlsOptions });
    foreach (HttpVersion version in new[] { HttpVersion.None, HttpVersion.Http3Only })
    {
        var warmUpRequest = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt")
        {
            Http = new CurlHttpOptions { HttpVersion = version },
        };
        CurlResponse warmUpResponse = await warmUpClient.SendAsync(warmUpRequest, CancellationToken.None);
        await warmUpResponse.Body.DisposeAsync();
    }
}

HttpVersion SecondRequestVersion() => scenario switch
{
    "none" => HttpVersion.None,
    "http1.1" => HttpVersion.Http11,
    _ => HttpVersion.Http3,
};

async Task PrintSavedAltSvcEntriesAsync()
{
    foreach (CurlAltSvcEntry entry in await client.AltSvc.GetEntriesAsync(CancellationToken.None))
    {
        string whichPort = entry.DestinationPort == entry.SourcePort ? "the same port" : "another port";
        Console.WriteLine($"saved: {entry.SourceAlpn} {entry.SourceHost} to {entry.DestinationAlpn} {entry.DestinationHost} on {whichPort}");
    }
}

async Task FetchAndReportAsync(string whichRequest, HttpVersion version)
{
    int exchangesBefore = server.Exchanges.Count;
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt")
    {
        Http = new CurlHttpOptions { HttpVersion = version },
        Network = new CurlNetworkOptions { HappyEyeballsTimeout = TimeSpan.FromSeconds(4) },
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);

    IEnumerable<string> altSvcValues = response.Headers
        .Where(header => header.Key.Equals("alt-svc", StringComparison.OrdinalIgnoreCase))
        .Select(header => header.Value);
    Console.WriteLine($"{whichRequest}: HTTP/{response.Version} {response.StatusCode}, Alt-Svc [{string.Join("; ", altSvcValues)}]");

    bool didAnswerOverHttp3 = response.Version.Major == 3;
    bool didServerSeeQuic = await DidServerSeeQuicAsync(exchangesBefore, didAnswerOverHttp3);
    Console.WriteLine($"{whichRequest}: the server saw {(didServerSeeQuic ? "QUIC" : "TCP")}");
}

// A QUIC exchange records its bytes per QUIC stream; a TCP one has no stream IDs. The record can
// trail the answer by a moment, so after an HTTP/3 answer look again until it is there, for up to 10 s.
async Task<bool> DidServerSeeQuicAsync(int exchangesBefore, bool didAnswerOverHttp3)
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (didAnswerOverHttp3 && !HasNewQuicExchange(exchangesBefore) && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
    }

    return HasNewQuicExchange(exchangesBefore);
}

bool HasNewQuicExchange(int exchangesBefore) => server.Exchanges
    .Skip(exchangesBefore)
    .Any(exchange => exchange.Chunks.Any(chunk => chunk.StreamId is not null));
