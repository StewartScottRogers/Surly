// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves a sensor's configuration over CoAP inside DTLS with Surl.Api, and reads it with Curl.Api.
// Run: dotnet run serve-over-dtls.cs -- <case>
//   coaps        coaps with the certificate, no account (the default)
//   untrusted    the same, the certificate not trusted
//   plain-port   plain coap sent to the coaps port
//   account      an account: read over plain coap      password   the same, with a user name and password
//   account-dtls an account: read over coaps            anonymous  an account and AllowAnonymous, plain coap
//   psk          an account and no certificate, coaps   nothing    coaps with no certificate and no account
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "coaps";
bool isPlainCoap = scenario is "account" or "password" or "anonymous";
bool servesCertificate = scenario is not ("psk" or "nothing" or "anonymous" or "account" or "password");
bool hasAccount = scenario is "account" or "password" or "account-dtls" or "anonymous" or "psk";

// The server: one resource, on a free UDP port.
var options = new SurlServerOptions
{
    ListenUrls = { isPlainCoap ? "coap://127.0.0.1:0" : "coaps://127.0.0.1:0" },
    AllowAnonymous = scenario == "anonymous",
};
options.Files["sensor.json"] = "{\"interval\":60}\n"u8.ToArray();
if (servesCertificate)
{
    options.CertificateFile = "server.pem";
    options.KeyFile = "server.key";
}

if (hasAccount)
{
    options.Accounts.Add(new SurlAccount("alice", "secret"));
}

SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refused)
{
    Console.WriteLine($"start refused: {refused.ExitCode} ({(int)refused.ExitCode})");
    Console.WriteLine(refused.Message);
    return (int)refused.ExitCode;
}

await using SurlServer runningServer = server;

// The client: trusts server.pem as its own authority, and gives up after 10 seconds.
ReadOnlyMemory<byte>? certificateAuthority = File.ReadAllBytes("server.pem");
CurlTlsOptions? tls = scenario == "untrusted"
    ? null
    : new CurlTlsOptions { Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = certificateAuthority } };
CurlAuthenticationOptions? login = scenario == "password"
    ? new CurlAuthenticationOptions { UserName = "alice", Password = "secret" }
    : null;
await using CurlClient client = CurlClient.Create(new CurlClientOptions
{
    Tls = tls,
    Authentication = login,
    Timeout = TimeSpan.FromSeconds(10),
});

string sensorUrl = $"{server.BoundUrl}sensor.json";
if (scenario == "plain-port")
{
    sensorUrl = sensorUrl.Replace("coaps://", "coap://");
}

try
{
    CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, sensorUrl), CancellationToken.None);
    await using Stream body = response.Body;
    // CoAP has no HTTP status: the response code is the first header line, and StatusCode is 0 for a success (2.xx) and the code as class times 100 plus detail for an error (4.01 is 401).
    string responseCode = response.Headers.First().Key;
    Console.WriteLine($"{responseCode} (StatusCode {response.StatusCode})");
    string payload = await new StreamReader(body).ReadToEndAsync();
    Console.Write(payload);
    return 0;
}
catch (CurlException refused)
{
    Console.WriteLine($"refused: {refused.Code} ({(int)refused.Code})");
    return (int)refused.Code;
}
