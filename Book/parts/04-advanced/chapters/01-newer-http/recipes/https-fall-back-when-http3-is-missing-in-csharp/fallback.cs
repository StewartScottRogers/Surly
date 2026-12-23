// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Asks for HTTP/3 with Curl.Api from a Surl.Api server that has no HTTP/3, and shows the request
// that may fall back to TCP succeed and the one that insists on HTTP/3 fail.
// Run: dotnet run fallback.cs [-- only | swallowed | swallowed-only | h3]
//   (no argument)  HttpVersion.Http3 against nothing on UDP
//   only           HttpVersion.Http3Only against nothing on UDP
//   swallowed      HttpVersion.Http3 against a TFTP listener on the same port number
//   swallowed-only HttpVersion.Http3Only against it, with a 2 s connect timeout
//   h3             HttpVersion.Http3 against a server with --http3
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Http;
using Curl.Api.Options.Tls;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "";
bool shouldServeHttp3 = scenario == "h3";
bool shouldSwallowQuic = scenario.StartsWith("swallowed");
bool shouldInsistOnHttp3 = scenario.EndsWith("only");

// The HTTPS server: the certificate and key from setup; --http3 only for h3.
var httpsOptions = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
};
if (shouldServeHttp3)
{
    httpsOptions.AdditionalArguments.Add("--http3");
}

httpsOptions.Files["hello.txt"] = "hello from surl\n"u8.ToArray();

SurlServer? tftpServer = null;
SurlServer httpsServer;
if (shouldSwallowQuic)
{
    (httpsServer, tftpServer) = await StartHttpsAndTftpOnOnePortNumberAsync();
}
else
{
    httpsServer = await SurlServer.StartAsync(httpsOptions);
}

// The client trusts server.pem.
ReadOnlyMemory<byte>? certificateAuthority = File.ReadAllBytes("server.pem");
var tlsOptions = new CurlTlsOptions { Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = certificateAuthority } };
await WarmUpCurlApiAsync();
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = tlsOptions });

int exitCode = await AskForHttp3Async();

if (tftpServer is not null)
{
    await ReportWhatTheTftpListenerTookAsync(tftpServer);
    await tftpServer.DisposeAsync();
}

await httpsServer.DisposeAsync();

return exitCode;

// With swallowed, a TFTP server on UDP and the HTTPS server on TCP share one port number: QUIC
// packets then reach a listener that does not speak QUIC. Free ports come in sequence, and Windows
// reserves blocks of a hundred for one protocol only, so the program picks a number at random below
// the free-port range and, if either side is refused, another, up to ten times.
async Task<(SurlServer Https, SurlServer? Tftp)> StartHttpsAndTftpOnOnePortNumberAsync()
{
    for (int attempt = 1; ; attempt++)
    {
        int port = Random.Shared.Next(20000, 40000);
        var tftpOptions = new SurlServerOptions { ListenUrls = { $"tftp://127.0.0.1:{port}" }, RecordExchanges = true };
        tftpOptions.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
        httpsOptions.ListenUrls.Clear();
        httpsOptions.ListenUrls.Add($"https://127.0.0.1:{port}");

        SurlServer? startedTftp = null;
        try
        {
            startedTftp = await SurlServer.StartAsync(tftpOptions);
            SurlServer startedHttps = await SurlServer.StartAsync(httpsOptions);
            return (startedHttps, startedTftp);
        }
        catch (SurlServerStartException) when (attempt < 10)
        {
            if (startedTftp is not null)
            {
                await startedTftp.DisposeAsync();
            }
        }
    }
}

// The first Curl.Api request in a process pays a one-time set-up, and so does the first over QUIC;
// pay them on a client of its own, so the request that counts neither waits nor finds a connection.
async Task WarmUpCurlApiAsync()
{
    HttpVersion[] warmUpVersions = shouldServeHttp3 ? [HttpVersion.None, HttpVersion.Http3Only] : [HttpVersion.None];
    await using CurlClient warmUpClient = CurlClient.Create(new CurlClientOptions { Tls = tlsOptions });
    foreach (HttpVersion version in warmUpVersions)
    {
        var warmUpRequest = new CurlRequest(HttpMethod.Get, $"{httpsServer.BoundUrl}hello.txt")
        {
            Http = new CurlHttpOptions { HttpVersion = version },
        };
        CurlResponse warmUpResponse = await warmUpClient.SendAsync(warmUpRequest, CancellationToken.None);
        await warmUpResponse.Body.DisposeAsync();
    }
}

// Http3 may fall back to TCP; Http3Only may not. HappyEyeballsTimeout gives QUIC 4 s before TCP
// joins the race (h3); ConnectTimeout bounds a QUIC handshake that never finishes (swallowed-only).
async Task<int> AskForHttp3Async()
{
    var request = new CurlRequest(HttpMethod.Get, $"{httpsServer.BoundUrl}hello.txt")
    {
        Http = new CurlHttpOptions { HttpVersion = shouldInsistOnHttp3 ? HttpVersion.Http3Only : HttpVersion.Http3 },
        Network = NetworkOptionsFor(scenario),
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        Console.WriteLine($"HTTP/{response.Version} {response.StatusCode}");
        Console.Write(await new StreamReader(body).ReadToEndAsync());
        return 0;
    }
    catch (CurlException failure)
    {
        // The code is curl's exit code; the message's wording is the platform's.
        Console.WriteLine($"CurlException: {failure.Code} ({(int)failure.Code})");
        return (int)failure.Code;
    }
}

CurlNetworkOptions? NetworkOptionsFor(string chosenScenario) => chosenScenario switch
{
    "h3" => new CurlNetworkOptions { HappyEyeballsTimeout = TimeSpan.FromSeconds(4) },
    "swallowed-only" => new CurlNetworkOptions { ConnectTimeout = TimeSpan.FromSeconds(2) },
    _ => null,
};

// UDP has no answer to wait for: the listener records a packet a moment after it lands, so look
// again until it has, for up to 10 s.
async Task ReportWhatTheTftpListenerTookAsync(SurlServer listener)
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (listener.Exchanges.Count == 0 && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
    }

    bool didTakeAnyPackets = listener.Exchanges.Count > 0;
    Console.WriteLine($"QUIC packets the TFTP listener took as exchanges: {(didTakeAnyPackets ? "some" : "none")}");
}
