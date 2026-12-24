// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A server that requires a client certificate, and a client that presents one (or not).
// Run: dotnet run program.cs -- <authority> <client>
//   authority  ca.pem (the test authority), none (ask for no certificate), or another file
//   client     p12 (client.p12), pem (client.pem and client.key), stranger (stranger.p12), or none
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Tls;
using Surl.Api;

const string HandshakeFailed = "TLS handshake failed";

string authority = args[0];
string presentedCertificate = args[1];

// The server: its own certificate and key (--cert, --key), and CaCertificateFile (--cacert),
// the authority a client certificate must come from. The log goes to a StringWriter.
bool shouldAskForClientCertificate = authority != "none";
var log = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    CaCertificateFile = shouldAskForClientCertificate ? authority : null,
    Log = TextWriter.Synchronized(log),
};
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();

SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refusal)
{
    Console.WriteLine($"server refused to start: {(int)refusal.ExitCode} {refusal.ExitCode}");
    Console.WriteLine(refusal.Lines[0]);
    return (int)refusal.ExitCode;
}

await using SurlServer _ = server;

CurlTlsPeerOptions tls = ClientTlsFor(presentedCertificate);
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = new CurlTlsOptions { Origin = tls }, Timeout = TimeSpan.FromSeconds(10) });
try
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    Console.WriteLine((int)response.StatusCode);
    Console.Write(await new StreamReader(body).ReadToEndAsync());
    return 0;
}
catch (CurlException failure)
{
    Console.WriteLine($"client failed: {failure.Code}");
}

await WaitForLogLineAsync(log, HandshakeFailed);
IEnumerable<string> handshakeFailures = log.ToString()
    .Split('\n')
    .Where(line => line.Contains(HandshakeFailed));
foreach (string line in handshakeFailures)
{
    Console.WriteLine("server: " + WithoutLogPrefix(line));
}

return 1;

// The client trusts server.pem (curl --cacert) and presents the chosen certificate (curl --cert).
static CurlTlsPeerOptions ClientTlsFor(string presentedCertificate)
{
    return presentedCertificate switch
    {
        "p12" => new CurlTlsPeerOptions
        {
            CertificateAuthorityFile = "server.pem",
            Certificate = "client.p12",
            CertificateType = "P12",
            KeyPassword = "s3cret",
        },
        "stranger" => new CurlTlsPeerOptions
        {
            CertificateAuthorityFile = "server.pem",
            Certificate = "stranger.p12",
            CertificateType = "P12",
            KeyPassword = "s3cret",
        },
        "pem" => new CurlTlsPeerOptions
        {
            CertificateAuthorityFile = "server.pem",
            Certificate = "client.pem",
            Key = "client.key",
        },
        _ => new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem" },
    };
}

// The server writes its log on its own thread, so the line may come a little after the failure.
static async Task WaitForLogLineAsync(StringWriter log, string text)
{
    for (int attempt = 0; attempt < 50; attempt++)
    {
        if (log.ToString().Contains(text))
        {
            return;
        }

        await Task.Delay(100);
    }
}

static string WithoutLogPrefix(string logLine)
{
    int messageStart = logLine.IndexOf("* ") + 2;
    return logLine[messageStart..].TrimEnd('\r');
}
