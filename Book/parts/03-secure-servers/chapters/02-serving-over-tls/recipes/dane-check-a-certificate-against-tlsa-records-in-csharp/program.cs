// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Fetches from an HTTPS server with the extension option dane (curl --dane) naming a DNS server that
// holds an unsigned TLSA record, and reports what Curl.Api does with the certificate it trusts.
// Run: dotnet run program.cs [-- <scenario>]
//   dane          trust server.pem and name the DNS server as the DANE resolver (the default)
//   without-dane  trust server.pem, no dane option
//   insecure      turn off certificate verification, with dane
//   no-resolver   dane names the HTTPS port, where nothing answers DNS
//   by-address    reach the server by its address, dane naming a resolver that is not there
//   record        ask the DNS server for the TLSA record itself
//   by-name       seed a zone that writes the record as TLSA, not TYPE52
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Tls;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "dane";

var httpsOptions = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
};
httpsOptions.Files["hello.txt"] = Encoding.ASCII.GetBytes("hello from surl\n");
await using SurlServer httpsServer = await SurlServer.StartAsync(httpsOptions);
await using SurlServer dnsServer = await SurlServer.StartAsync(new SurlServerOptions { ListenUrls = { "dns://127.0.0.1:0" } });

try
{
    await dnsServer.Zones.AddZoneAsync("example.test", ZoneText(scenario == "by-name"));
}
catch (SurlSeedRefusedException refused)
{
    Console.WriteLine($"seed refused: {refused.Store} {refused.Refusal}");
    return 1;
}

int httpsPort = httpsServer.BoundUrl.Port;
int dnsPort = dnsServer.BoundUrl.Port;

if (scenario == "record")
{
    // The same question curl asks the resolver, put to it as a dns:// request.
    await using CurlClient dnsClient = CurlClient.Create();
    var question = new CurlRequest(HttpMethod.Get, $"{dnsServer.BoundUrl}_{httpsPort}._tcp.www.example.test?type=TYPE52");
    CurlResponse answer = await dnsClient.SendAsync(question, CancellationToken.None);
    await using Stream answerBody = answer.Body;
    Console.Write(await new StreamReader(answerBody).ReadToEndAsync());
    return 0;
}

// --cacert server.pem and --resolve are client options; dane is the extension option, named as
// curl --extended-help names it. -k is VerifyPeer = false.
string resolver = scenario switch
{
    "no-resolver" => $"127.0.0.1:{httpsPort}",
    "by-address" => $"127.0.0.1:{httpsPort}",
    _ => $"127.0.0.1:{dnsPort}",
};
bool isByAddress = scenario == "by-address";
var tlsPeer = new CurlTlsPeerOptions
{
    CertificateAuthorityFile = "server.pem",
    VerifyPeer = scenario != "insecure",
};
var clientOptions = new CurlClientOptions
{
    Tls = new CurlTlsOptions { Origin = tlsPeer },
    Network = new CurlNetworkOptions { Resolve = [$"www.example.test:{httpsPort}:127.0.0.1"] },
};
string url = isByAddress
    ? $"https://127.0.0.1:{httpsPort}/hello.txt"
    : $"https://www.example.test:{httpsPort}/hello.txt";
List<KeyValuePair<string, string?>> extensionOptions = scenario == "without-dane" ? [] : [new("dane", resolver)];
var request = new CurlRequest(HttpMethod.Get, url) { ExtensionOptions = [.. extensionOptions] };

try
{
    await using CurlClient client = CurlClient.Create(clientOptions);
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    Console.Write(await new StreamReader(body).ReadToEndAsync());
    return 0;
}
catch (CurlException refusal)
{
    Console.WriteLine($"{refusal.Code}: {refusal.Message}");
    return 1;
}

// The TLSA record for _<port>._tcp.www.example.test: usage 3, selector 1, matching type 1, a digest
// of zeros. The wildcard owner answers for whatever port the HTTPS server was given.
static string ZoneText(bool shouldWriteTlsaByName)
{
    string tlsaRecord = shouldWriteTlsaByName
        ? "*._tcp.www IN TLSA 3 1 1 0000000000000000000000000000000000000000000000000000000000000000"
        : @"*._tcp.www IN TYPE52 \# 35 0301010000000000000000000000000000000000000000000000000000000000000000";
    return $"""
        $ORIGIN example.test.
        $TTL 3600
        @    IN SOA ns1.example.test. admin.example.test. 1 7200 3600 1209600 300
        @    IN NS  ns1.example.test.
        ns1  IN A   127.0.0.1
        www  IN A   127.0.0.1
        {tlsaRecord}
        """;
}
