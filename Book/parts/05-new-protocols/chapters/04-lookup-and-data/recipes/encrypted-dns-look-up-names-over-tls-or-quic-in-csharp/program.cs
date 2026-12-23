// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test zone served over DNS over TLS and DNS over QUIC by an in-process surl; Curl.Api resolves the
// names of the URLs it fetches through that server with the extension option dns-over-tls.
// Run: dotnet run program.cs [-- case]
//   (no argument)  fetch http://api.example.test through the DNS over TLS server, trusting its certificate
//   insecure       the same, with certificate verification off
//   untrusted      the same, with no trust given
//   not-in-zone    fetch old-api.example.test, a name the zone does not hold
//   quic           name dns-over-quic, with the same trust
//   both           name both dns-over-tls and dns-over-quic
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "trusted";

// DNS over TLS (TCP) and DNS over QUIC (UDP), each on a free port of its own, and the service on a third.
var options = new SurlServerOptions
{
    ListenUrls = { "dns://127.0.0.1:0", "http://127.0.0.1:0" },
    SelfSigned = true,
    AdditionalArguments = { "--dns-transport", "tls,quic" },
};
options.Files["status.txt"] = "orders api: up\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

await server.Zones.AddZoneAsync("example.test", """
    $ORIGIN example.test.
    $TTL 300
    @   IN SOA ns1.example.test. hostmaster.example.test. 1 3600 600 86400 300
    @   IN NS  ns1.example.test.
    api IN A   127.0.0.1
    """);
int dnsPort = server.BoundUrls[0].Port;   // the DNS over TLS listener; [1] is DNS over QUIC
int httpPort = server.BoundUrls[2].Port;

// The extension option takes the server as host:port; it verifies the server's certificate with the
// request's own trust, which for an extension is a certificate file, as --cacert is.
string certificateFile = Path.Combine(Path.GetTempPath(), $"encrypted-dns-{Guid.NewGuid():N}.pem");
await File.WriteAllTextAsync(certificateFile, server.SelfSignedCertificatePem!);

string resolver = $"127.0.0.1:{dnsPort}";
KeyValuePair<string, string?>[] extensionOptions = scenario == "both"
    ? [new("dns-over-tls", resolver), new("dns-over-quic", resolver)]
    : scenario == "quic"
        ? [new("dns-over-quic", $"127.0.0.1:{server.BoundUrls[1].Port}")]
        : [new("dns-over-tls", resolver)];

CurlTlsPeerOptions peer = scenario switch
{
    "insecure" => new CurlTlsPeerOptions { VerifyPeer = false },
    "untrusted" => new CurlTlsPeerOptions(),
    _ => new CurlTlsPeerOptions { CertificateAuthorityFile = certificateFile },
};

string name = scenario == "not-in-zone" ? "old-api.example.test" : "api.example.test";
var request = new CurlRequest(HttpMethod.Get, $"http://{name}:{httpPort}/status.txt")
{
    ExtensionOptions = extensionOptions,
    Tls = new CurlTlsOptions { Origin = peer },
};

try
{
    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    Console.Write($"{response.StatusCode} {await new StreamReader(body).ReadToEndAsync()}");
    return 0;
}
catch (CurlException failed)
{
    Console.WriteLine($"{name}: curl error {(int)failed.Code}");
    return 1;
}
finally
{
    File.Delete(certificateFile);
}
