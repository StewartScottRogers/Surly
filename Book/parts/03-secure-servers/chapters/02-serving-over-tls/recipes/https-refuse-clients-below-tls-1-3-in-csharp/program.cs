// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run program.cs -- 1.3`. Package versions are the book's pins in
// Book/build/packages.yml; build/pin.py rewrites these lines, and lint checks they match.
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Tls;
using Surl.Api;

// "1.3" asks the server for TLS 1.3 only, "1.2" leaves surl's default, and "empty" asks for an
// impossible range: nothing below 1.3 and nothing above 1.2.
string lowestVersion = args[0];

SurlServerOptions options = CreateServerOptions(lowestVersion);
SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refusal)
{
    Console.WriteLine($"server refused to start: {refusal.Message}");
    return 2;
}

await using SurlServer _ = server;

// Two clients that trust the certificate: one that stops at TLS 1.2 (curl --tls-max 1.2),
// and one that wants TLS 1.3 or later (curl --tlsv1.3).
await FetchAsAsync(server, "TLS 1.2 client", SslVersion.Default, SslVersionMaximum.Tls12);
await FetchAsAsync(server, "TLS 1.3 client", SslVersion.Tls13, SslVersionMaximum.None);
return 0;

// The server, in-process, with the certificate and key that openssl wrote (--cert, --key).
// There is no property for the version range, so it goes in as surl's own option: --tlsv1.3.
static SurlServerOptions CreateServerOptions(string lowestVersion)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "https://127.0.0.1:0" },
        CertificateFile = "server.pem",
        KeyFile = "server.key",
    };
    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();

    bool shouldRefuseBelowTls13 = lowestVersion != "1.2";
    if (shouldRefuseBelowTls13)
    {
        options.AdditionalArguments.Add("--tlsv1.3");
    }

    bool shouldAskForAnEmptyRange = lowestVersion == "empty";
    if (shouldAskForAnEmptyRange)
    {
        options.AdditionalArguments.Add("--tls-max");
        options.AdditionalArguments.Add("1.2");
    }

    return options;
}

static async Task FetchAsAsync(SurlServer server, string clientName, SslVersion lowestAllowed, SslVersionMaximum highestAllowed)
{
    var tls = new CurlTlsPeerOptions
    {
        CertificateAuthorityFile = "server.pem",
        SslVersion = lowestAllowed,
        SslVersionMaximum = highestAllowed,
    };
    await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = new CurlTlsOptions { Origin = tls } });
    try
    {
        var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt");
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        Console.WriteLine($"{clientName}: {(int)response.StatusCode} {text.Trim()}");
    }
    catch (CurlException refusal)
    {
        Console.WriteLine($"{clientName}: refused, curl code {(int)refusal.Code} {refusal.Code}");
    }
}
