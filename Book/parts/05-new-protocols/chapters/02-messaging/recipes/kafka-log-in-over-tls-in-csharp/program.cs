// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves Kafka with one account over TLS or without it, using Surl.Api, and logs in to it with Curl.Api.
// Run: dotnet run program.cs -- <case>
//   tls            kafkas, the right password, the certificate trusted
//   tls-wrong      kafkas, a wrong password
//   tls-no-login   kafkas, no login
//   tls-untrusted  kafkas, the right password, the certificate not trusted
//   plain          kafka, the right password
//   plain-wrong    kafka, a wrong password
//   scram-256      kafka offering SCRAM-SHA-256 only, a wrong password
//   only-plain     kafka told to offer PLAIN only, the right password
//   loosened       kafka with AllowPlaintextAuthentication, a wrong password
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Tls;
using Surl.Api;

string caseName = args[0];
bool isTls = caseName.StartsWith("tls");
bool shouldLogIn = caseName != "tls-no-login";
bool isWrongPassword = caseName is "tls-wrong" or "plain-wrong" or "scram-256" or "loosened";
bool shouldTrustCertificate = caseName != "tls-untrusted";

await using SurlServer server = await SurlServer.StartAsync(BrokerOptions());

// The record the account is to read: put there by the server itself, so only the consumer's login is on trial.
await server.Messages.PublishAsync("orders", Encoding.UTF8.GetBytes("first"));

CurlRequest consumeRequest = ConsumeRequest();
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = ClientTlsOptions() });
try
{
    CurlResponse response = await client.SendAsync(consumeRequest, CancellationToken.None);
    await using Stream body = response.Body;
    string consumedText = await new StreamReader(body).ReadToEndAsync();
    Console.WriteLine($"logged in, consumed: {consumedText.TrimEnd()}");
    return 0;
}
catch (CurlException failure)
{
    int curlCode = (int)failure.Code;
    Console.WriteLine($"refused: curl code {curlCode} {failure.Code}{RefusalDetail(failure)}");
    return curlCode;
}

// The broker: one account and no loosening option unless the case names it. Its certificate and key are the
// files openssl wrote. AuthenticationMethods is --auth: it replaces what the listener offers.
SurlServerOptions BrokerOptions()
{
    var serverOptions = new SurlServerOptions
    {
        ListenUrls = { isTls ? "kafkas://127.0.0.1:0" : "kafka://127.0.0.1:0" },
        Accounts = { new SurlAccount("alice", "s3cret") },
    };
    if (isTls)
    {
        serverOptions.CertificateFile = "server.pem";
        serverOptions.KeyFile = "server.key";
    }

    switch (caseName)
    {
        case "scram-256":
            serverOptions.AuthenticationMethods = ["SCRAM-SHA-256"];
            break;
        case "only-plain":
            serverOptions.AuthenticationMethods = ["PLAIN"];
            break;
        case "loosened":
            serverOptions.AllowPlaintextAuthentication = true;
            break;
    }

    return serverOptions;
}

// The client: -u is Authentication, --cacert is CertificateAuthorityFile.
CurlRequest ConsumeRequest()
{
    var anonymousRequest = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}orders");
    if (!shouldLogIn)
    {
        return anonymousRequest;
    }

    string password = isWrongPassword ? "wrong" : "s3cret";
    return anonymousRequest with
    {
        Authentication = new CurlAuthenticationOptions { UserName = "alice", Password = password },
    };
}

CurlTlsOptions ClientTlsOptions()
{
    string? trustedCertificateFile = shouldTrustCertificate ? "server.pem" : null;
    return new CurlTlsOptions { Origin = new CurlTlsPeerOptions { CertificateAuthorityFile = trustedCertificateFile } };
}

// The message of a login refusal is the broker's; a failed handshake's is the TLS library's, which differs by platform.
static string RefusalDetail(CurlException failure)
{
    bool isLoginRefused = (int)failure.Code == 67;
    if (!isLoginRefused)
    {
        return "";
    }

    return $": {failure.Message}";
}
