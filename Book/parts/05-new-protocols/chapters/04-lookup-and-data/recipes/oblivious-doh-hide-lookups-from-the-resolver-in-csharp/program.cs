// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Fetches a URL with Curl.Api, resolving its host name over Oblivious DoH through a proxy and a target.
// Run: dotnet run program.cs -- <service port> <proxy port> <target port> <https target port> <dead port> <scenario>
//   (scenario) lookup          the proxy and the target, both over HTTP
//   log                        the same, then the lines the proxy and the target logged
//   two-names                  two names, one request each, one client
//   not-in-zone                a name the zone does not hold
//   proxy-down                 a proxy nobody answers at
//   target-down                a target nobody answers at
//   https-target               an HTTPS target, trusting its certificate file
//   https-target-untrusted     the same, with no trust given
//   https-target-insecure      the same, with certificate verification off
//   proxy-without-target       --odoh-proxy alone
//   target-without-proxy       --odoh-target alone
//   two-resolvers              --odoh-proxy and --odoh-target beside the DohUrl network option (--doh-url)
#:package Surly.Curl.Api@0.4.0-preview.22

using Curl.Api;
using Curl.Api.Errors;

string servicePort = args[0];
string proxyUrl = $"http://127.0.0.1:{args[1]}/proxy";
string targetUrl = $"http://127.0.0.1:{args[2]}/dns-query";
string httpsTargetUrl = $"https://127.0.0.1:{args[3]}/dns-query";
string deadAddress = $"http://127.0.0.1:{args[4]}";
string scenario = args[5];

// The two options are extension options: they have no property on CurlRequest, so each is named as
// `curl --extended-help` names it, without the leading dashes.
KeyValuePair<string, string?>[] pair = [new("odoh-proxy", proxyUrl), new("odoh-target", targetUrl)];

CurlTlsOptions tls = new();
CurlNetworkOptions? network = null;
string name = "api.example.test";
KeyValuePair<string, string?>[] options = pair;
switch (scenario)
{
    case "lookup" or "log" or "two-names":
        break;
    case "not-in-zone":
        name = "old-api.example.test";
        break;
    case "proxy-down":
        options = [new("odoh-proxy", $"{deadAddress}/proxy"), new("odoh-target", targetUrl)];
        break;
    case "target-down":
        options = [new("odoh-proxy", proxyUrl), new("odoh-target", $"{deadAddress}/dns-query")];
        break;
    case "https-target":
        options = [new("odoh-proxy", proxyUrl), new("odoh-target", httpsTargetUrl)];
        tls = new CurlTlsOptions { Origin = new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem" } };
        break;
    case "https-target-untrusted":
        options = [new("odoh-proxy", proxyUrl), new("odoh-target", httpsTargetUrl)];
        break;
    case "https-target-insecure":
        options = [new("odoh-proxy", proxyUrl), new("odoh-target", httpsTargetUrl)];
        tls = new CurlTlsOptions { Origin = new CurlTlsPeerOptions { VerifyPeer = false } };
        break;
    case "proxy-without-target":
        options = [new("odoh-proxy", proxyUrl)];
        break;
    case "target-without-proxy":
        options = [new("odoh-target", targetUrl)];
        break;
    case "two-resolvers":
        network = new CurlNetworkOptions { DohUrl = httpsTargetUrl };
        break;
    default:
        Console.Error.WriteLine($"unknown scenario: {scenario}");
        return 2;
}

await using CurlClient client = CurlClient.Create();
string[] names = scenario == "two-names" ? ["api.example.test", "docs.example.test"] : [name];

try
{
    foreach (string host in names)
    {
        string file = host.StartsWith("docs") ? "docs.txt" : "status.txt";
        var request = new CurlRequest(HttpMethod.Get, $"http://{host}:{servicePort}/{file}")
        {
            ExtensionOptions = options,
            Tls = tls,
            Network = network,
        };
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        Console.Write($"{response.StatusCode} {await new StreamReader(body).ReadToEndAsync()}");
    }

    if (scenario == "log")
    {
        // Each stand-in appended a line to odoh.log saying what it saw; the last five are this request's.
        foreach (string line in (await File.ReadAllLinesAsync("odoh.log")).TakeLast(5))
        {
            Console.WriteLine(line);
        }
    }
    return 0;
}
catch (CurlException failed)
{
    Console.WriteLine($"{name}: curl error {(int)failed.Code}: {failed.Message}");
    return 1;
}
