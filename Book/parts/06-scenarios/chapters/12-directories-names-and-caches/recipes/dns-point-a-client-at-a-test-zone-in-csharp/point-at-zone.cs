// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test points its client at a test zone: an in-process surl serves the zone over DNS over HTTPS and
// the service the zone names; Curl.Api's DohUrl sends the client's lookups there.
// Run: dotnet run point-at-zone.cs [-- case]
//   (no argument)  call api.example.test, resolved from the test zone
//   not-in-zone    call old-api.example.test, a name the zone does not hold
//   no-doh         call api.example.test with the system's resolver
//   untrusted      call api.example.test without trusting the DNS server's certificate
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "call";

// DNS over HTTPS on one free port, the service on another; a throwaway certificate for the TLS.
var serverOptions = new SurlServerOptions
{
    ListenUrls = { "dns://127.0.0.1:0", "http://127.0.0.1:0" },
    SelfSigned = true,
    AdditionalArguments = { "--dns-transport", "https" },
};
serverOptions.Files["status.txt"] = "orders api: up\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(serverOptions);

// The test zone: the orders service, api, at the loopback address.
await server.Zones.AddZoneAsync("example.test", """
    $ORIGIN example.test.
    $TTL 300
    @   IN SOA ns1.example.test. hostmaster.example.test. 1 3600 600 86400 300
    @   IN NS  ns1.example.test.
    api IN A   127.0.0.1
    """);
string dohUrl = $"https://127.0.0.1:{server.BoundUrls[0].Port}/dns-query";
int httpPort = server.BoundUrls[1].Port;

// The client's settings for every request: lookups go to the test server, whose certificate it trusts.
bool shouldUseTestResolver = scenario != "no-doh";
bool shouldTrustCertificate = scenario != "untrusted";
var clientOptions = new CurlClientOptions
{
    Network = shouldUseTestResolver ? new CurlNetworkOptions { DohUrl = dohUrl } : null,
    Tls = shouldTrustCertificate ? TrustTheServerCertificate(server) : null,
    Timeout = TimeSpan.FromSeconds(10),
};
await using CurlClient client = CurlClient.Create(clientOptions);

// The call the code under test makes: by name, as its configuration says.
string serviceName = scenario == "not-in-zone" ? "old-api.example.test" : "api.example.test";
try
{
    var request = new CurlRequest(HttpMethod.Get, $"http://{serviceName}:{httpPort}/status.txt");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string statusPage = await new StreamReader(body).ReadToEndAsync();
    Console.Write($"{response.StatusCode} {statusPage}");
    return 0;
}
catch (CurlException failed)
{
    Console.WriteLine($"{serviceName}: curl error {(int)failed.Code} ({failed.Code})");
    return 1;
}

static CurlTlsOptions TrustTheServerCertificate(SurlServer server)
{
    byte[] certificate = Encoding.ASCII.GetBytes(server.SelfSignedCertificatePem!);
    return new CurlTlsOptions
    {
        Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = certificate },
    };
}
