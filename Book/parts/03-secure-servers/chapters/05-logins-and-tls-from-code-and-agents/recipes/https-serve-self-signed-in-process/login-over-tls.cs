// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves a file over HTTPS behind a login with Surl.Api and fetches it with Curl.Api, in one process:
// first with a throwaway certificate the client cannot verify, then with one the program makes and trusts.
// Run: dotnet run login-over-tls.cs
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

var aliceLogin = new CurlAuthenticationOptions { UserName = "alice", Password = "secret" };
var wrongPasswordLogin = new CurlAuthenticationOptions { UserName = "alice", Password = "wrong" };
var skipVerification = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { VerifyPeer = false, VerifyHost = false },
};

await using CurlClient client = CurlClient.Create();

await TryToStartWithoutCertificateAsync();
await FetchFromSelfSignedServerAsync();
await FetchFromServerWithOwnCertificateAsync();
return 0;

// An https listen URL needs a certificate; with none, the server refuses to start.
static async Task TryToStartWithoutCertificateAsync()
{
    try
    {
        await SurlServer.StartAsync(new SurlServerOptions { ListenUrls = { "https://127.0.0.1:0" } });
    }
    catch (SurlServerStartException refused)
    {
        Console.WriteLine($"no certificate: {refused.Lines[0]}");
    }
}

// 1. A throwaway certificate and one account.
async Task FetchFromSelfSignedServerAsync()
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "https://127.0.0.1:0" },
        SelfSigned = true,
        Accounts = { new SurlAccount("alice", "secret") },
    };
    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();

    await using SurlServer server = await SurlServer.StartAsync(options);
    string helloUrl = $"{server.BoundUrl}hello.txt";
    Console.WriteLine($"self-signed: {server.BoundUrl}");
    await FetchAsync("verified, alice", helloUrl, aliceLogin, tls: null);
    await FetchAsync("unverified, no login", helloUrl, login: null, skipVerification);
    await FetchAsync("unverified, wrong password", helloUrl, wrongPasswordLogin, skipVerification);
    await FetchAsync("unverified, alice", helloUrl, aliceLogin, skipVerification);
}

// 2. A certificate the program makes, given to the server as files and to the client as trusted.
async Task FetchFromServerWithOwnCertificateAsync()
{
    DirectoryInfo certificateFolder = Directory.CreateTempSubdirectory();
    string certificateFile = Path.Combine(certificateFolder.FullName, "server.pem");
    string keyFile = Path.Combine(certificateFolder.FullName, "server.key");
    string certificatePem = MakeCertificate(certificateFile, keyFile);

    var options = new SurlServerOptions
    {
        ListenUrls = { "https://127.0.0.1:0" },
        CertificateFile = certificateFile,
        KeyFile = keyFile,
        Accounts = { new SurlAccount("alice", "secret") },
    };
    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();

    await using (SurlServer server = await SurlServer.StartAsync(options))
    {
        string helloUrl = $"{server.BoundUrl}hello.txt";
        Console.WriteLine($"own certificate: {server.BoundUrl}");
        var trustOwnCertificate = new CurlTlsOptions
        {
            Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = Encoding.ASCII.GetBytes(certificatePem) },
        };
        await FetchAsync("trusted, alice", helloUrl, aliceLogin, trustOwnCertificate);
    }

    certificateFolder.Delete(recursive: true);
}

// One GET; prints the status and the body, or the curl error code the client threw.
async Task FetchAsync(string label, string url, CurlAuthenticationOptions? login, CurlTlsOptions? tls)
{
    var request = new CurlRequest(HttpMethod.Get, url);
    if (login is not null)
    {
        request = request with { Authentication = login };
    }

    if (tls is not null)
    {
        request = request with { Tls = tls };
    }

    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        var bodyReader = new StreamReader(body);
        string bodyText = await bodyReader.ReadToEndAsync();
        Console.WriteLine($"{label}: {response.StatusCode} {bodyText}".TrimEnd());
    }
    catch (CurlException failure)
    {
        int curlErrorNumber = (int)failure.Code;
        Console.WriteLine($"{label}: CurlException {curlErrorNumber} {failure.Code}");
    }
}

// A certificate for 127.0.0.1, signed by its own key, valid for 30 days; writes both as PEM.
static string MakeCertificate(string certificateFile, string keyFile)
{
    using RSA key = RSA.Create(2048);
    var request = new CertificateRequest("CN=127.0.0.1", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    var alternativeNames = new SubjectAlternativeNameBuilder();
    alternativeNames.AddIpAddress(IPAddress.Loopback);
    request.CertificateExtensions.Add(alternativeNames.Build());

    // Five minutes back, so a clock a little behind the machine's still sees the certificate as valid.
    DateTimeOffset validFrom = DateTimeOffset.UtcNow.AddMinutes(-5);
    DateTimeOffset validUntil = DateTimeOffset.UtcNow.AddDays(30);
    using X509Certificate2 certificate = request.CreateSelfSigned(validFrom, validUntil);

    string certificatePem = certificate.ExportCertificatePem() + "\n";
    File.WriteAllText(certificateFile, certificatePem);
    File.WriteAllText(keyFile, key.ExportPkcs8PrivateKeyPem() + "\n");
    return certificatePem;
}
