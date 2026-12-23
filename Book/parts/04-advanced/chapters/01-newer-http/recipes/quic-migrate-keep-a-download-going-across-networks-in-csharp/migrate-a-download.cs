// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Downloads hello.txt from a Surl.Api server over HTTP/3 with Curl.Api's quic-migrate extension option,
// and reports the version, the body and what the server saw. The option only acts when a send or
// receive fails with a lost local path, which this program cannot cause, so it shows the option
// accepted and a held path carrying the download as before.
// Run: dotnet run migrate-a-download.cs [-- off | tcp | refused | misspelt]
//   (no argument) quic-migrate with HttpVersion.Http3Only
//   off           the same request without the option
//   tcp           quic-migrate with no version option, so the request goes over TCP
//   refused       quic-migrate with Http3Only against a server that has no HTTP/3 listener
//   misspelt      the option named quic-migrat, which Curl.Api refuses as unknown
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Codes;
using Curl.Api.Errors;
using Curl.Api.Options.Http;
using Curl.Api.Options.Tls;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "";
bool isRefusedScenario = scenario == "refused";

var serverOptions = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    RecordExchanges = true,
};
if (!isRefusedScenario)
{
    serverOptions.AdditionalArguments.Add("--http3");
}
serverOptions.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(serverOptions);

ReadOnlyMemory<byte>? certificateAuthority = File.ReadAllBytes("server.pem");
var tlsOptions = new CurlTlsOptions { Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = certificateAuthority } };
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = tlsOptions });

if (!isRefusedScenario)
{
    await WarmUpAsync();
}

try
{
    await DownloadAndReportAsync();
}
catch (CurlException failure) when (isRefusedScenario && failure.Code is CurlCode.CouldntConnect or CurlCode.SendError)
{
    // Which of the two comes first varies between runs: the operating system refusing the UDP port at once
    // gives CouldntConnect, a handshake that times out gives SendError. Both are a failure before the handshake.
    Console.WriteLine($"failed before the handshake, CurlException {(int)failure.Code}");
}
catch (CurlException failure)
{
    Console.WriteLine($"CurlException {(int)failure.Code} {failure.Code}");
}

return 0;

// The first request in a process pays a one-time set-up, and the first over QUIC is slow too. Pay both
// on a client of its own, so the request that counts opens its own connection and the server records it.
async Task WarmUpAsync()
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

async Task DownloadAndReportAsync()
{
    int exchangesBefore = server.Exchanges.Count;
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt")
    {
        Http = new CurlHttpOptions { HttpVersion = scenario == "tcp" ? HttpVersion.None : HttpVersion.Http3Only },
        ExtensionOptions = ExtensionOptionsFor(scenario),
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    using var bodyText = new StreamReader(body);
    string downloaded = await bodyText.ReadToEndAsync();

    Console.WriteLine($"HTTP/{response.Version} {response.StatusCode}, {downloaded.Length} bytes: {downloaded.TrimEnd()}");
    bool didAnswerOverHttp3 = response.Version.Major == 3;
    Console.WriteLine($"the server saw {(await DidServerSeeQuicAsync(exchangesBefore, didAnswerOverHttp3) ? "QUIC" : "TCP")}");
}

// A flag takes no value: null.
KeyValuePair<string, string?>[] ExtensionOptionsFor(string whichScenario) => whichScenario switch
{
    "off" => [],
    "misspelt" => [new("quic-migrat", null)],
    _ => [new("quic-migrate", null)],
};

// A QUIC exchange records its bytes per QUIC stream; a TCP one has no stream IDs. The record can
// trail the answer by a moment, so after an HTTP/3 answer look again for up to 10 s.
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
