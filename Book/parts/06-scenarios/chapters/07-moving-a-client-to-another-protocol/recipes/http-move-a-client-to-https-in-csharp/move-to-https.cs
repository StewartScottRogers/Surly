// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A client's move from HTTP to HTTPS, tested in process: one server with both listeners, a client
// allowed only HTTPS, the server's record of what came in, then the server again with HTTPS alone.
// Run: dotnet run move-to-https.cs [-- <step>]
//   moved           during the move: the moved client fetches over https (the default)
//   unmoved         during the move: a client not yet moved fetches over http
//   guard           during the move: a plain URL left in the moved client
//   untrusted       during the move: an https client that does not trust the test certificate
//   record          during the move: all three calls, then the scheme of every exchange recorded
//   after           after the move: the server again on its https address alone; the moved client
//   after-plain     after the move: a client still on the plain URL
//   after-record    after the move: both clients, then the scheme of every exchange recorded
//   no-certificate  an https listen URL with no certificate
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string step = args.Length > 0 ? args[0] : "moved";
bool isAfterTheMove = step.StartsWith("after");

if (step == "no-certificate" && await IsRefusedWithoutCertificateAsync())
{
    return 0;
}

// During the move: the same file over plain HTTP and HTTPS, every exchange recorded.
SurlServer server = await StartServerAsync(hasCertificate: true, "http://127.0.0.1:0", "https://127.0.0.1:0");
string plainUrl = $"{server.BoundUrls[0]}hello.txt";
string secureUrl = $"{server.BoundUrls[1]}hello.txt";

// The moved client: HTTPS only (curl --proto =https), trusting the test certificate (--cacert).
await using CurlClient movedClient = CurlClient.Create(new CurlClientOptions
{
    Network = new CurlNetworkOptions { Protocols = "https" },
    Tls = new CurlTlsOptions { Origin = new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem" } },
});
// A client not yet moved: any scheme, no trust settings.
await using CurlClient unmovedClient = CurlClient.Create();

if (isAfterTheMove)
{
    // After the move: the same server started again with its HTTPS listen URL alone, port included.
    await server.StopAsync();
    string httpsListenUrl = server.BoundUrls[1].ToString();
    server = await StartServerAsync(hasCertificate: true, httpsListenUrl);
    IEnumerable<string> schemes = server.BoundUrls.Select(url => url.Scheme);
    Console.WriteLine($"listening: {string.Join(" ", schemes)}");
}

switch (step)
{
    case "moved" or "after":
        await FetchAndReportAsync("moved client, https", movedClient, secureUrl);
        break;
    case "unmoved":
        await FetchAndReportAsync("unmoved client, http", unmovedClient, plainUrl);
        break;
    case "guard":
        await FetchAndReportAsync("moved client, http", movedClient, plainUrl);
        break;
    case "untrusted":
        await FetchWithoutTrustingTheCertificateAsync();
        break;
    case "after-plain":
        await FetchAndReportAsync("unmoved client, http", unmovedClient, plainUrl);
        break;
    case "record":
        await FetchAndReportAsync("moved client, https", movedClient, secureUrl);
        await FetchAndReportAsync("unmoved client, http", unmovedClient, plainUrl);
        await FetchAndReportAsync("moved client, http", movedClient, plainUrl);
        ReportRecordedSchemes();
        break;
    case "after-record":
        await FetchAndReportAsync("moved client, https", movedClient, secureUrl);
        await FetchAndReportAsync("unmoved client, http", unmovedClient, plainUrl);
        ReportRecordedSchemes();
        break;
}

await server.StopAsync();
return 0;

// An https listen URL with no certificate: surl refuses to start.
static async Task<bool> IsRefusedWithoutCertificateAsync()
{
    try
    {
        await StartServerAsync(hasCertificate: false, "https://127.0.0.1:0");
        return false;
    }
    catch (SurlServerStartException refused)
    {
        Console.WriteLine($"SurlServerStartException {(int)refused.ExitCode} {refused.ExitCode}");
        return true;
    }
}

async Task FetchWithoutTrustingTheCertificateAsync()
{
    var httpsOnly = new CurlClientOptions { Network = new CurlNetworkOptions { Protocols = "https" } };
    await using CurlClient untrustingClient = CurlClient.Create(httpsOnly);
    await FetchAndReportAsync("client without the CA certificate, https", untrustingClient, secureUrl);
}

void ReportRecordedSchemes()
{
    IEnumerable<string> schemes = server.Exchanges.Select(exchange => exchange.Scheme);
    Console.WriteLine($"exchanges: {string.Join(" ", schemes)}");
}

static async Task<SurlServer> StartServerAsync(bool hasCertificate, params string[] listenUrls)
{
    var options = new SurlServerOptions { RecordExchanges = true };
    if (hasCertificate)
    {
        options.CertificateFile = "server.pem";
        options.KeyFile = "server.key";
    }

    foreach (string url in listenUrls)
    {
        options.ListenUrls.Add(url);
    }

    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
    return await SurlServer.StartAsync(options);
}

static async Task FetchAndReportAsync(string clientDescription, CurlClient client, string url)
{
    try
    {
        CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, url), CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        Console.WriteLine($"{clientDescription}: {response.StatusCode} {text.TrimEnd()}");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{clientDescription}: CurlException {(int)failure.Code} {failure.Code}");
    }
}
