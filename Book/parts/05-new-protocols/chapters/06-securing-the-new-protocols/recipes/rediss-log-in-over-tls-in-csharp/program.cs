// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run program.cs -- rediss alice s3cret`. Package versions are the
// book's pins in Book/build/packages.yml; build/pin.py rewrites these lines, and lint checks they match.
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

// The scheme to listen on, rediss (TLS) or redis (plain); the user name and password to log in with,
// or "none" for no login; "plaintext" or "anonymous" to loosen the server; "untrusted" to leave the certificate untrusted.
string scheme = args[0];
string user = args[1];
string password = args[2];
bool allowsPlaintextLogin = args.Contains("plaintext");
bool isCertificateUntrusted = args.Contains("untrusted");
bool allowsAnonymous = args.Contains("anonymous");

// The server, in-process: one account. AllowPlaintextAuthentication is --allow-plaintext-auth
// and AllowAnonymous is --allow-anonymous.
var options = new SurlServerOptions
{
    ListenUrls = { $"{scheme}://127.0.0.1:0" },
    Accounts = { new SurlAccount("alice", "s3cret") },
    AllowPlaintextAuthentication = allowsPlaintextLogin,
    AllowAnonymous = allowsAnonymous,
};
if (scheme == "rediss")
{
    options.CertificateFile = "server.pem";
    options.KeyFile = "server.key";
}

await using SurlServer server = await SurlServer.StartAsync(options);

// Seeding the key needs no login: the server holds it for the test.
await server.Keys.SetAsync("greeting", "hello", null, 0);

// The client: a login, and for rediss the certificate to trust (curl -u and --cacert).
CurlAuthenticationOptions? login = user == "none"
    ? null
    : new CurlAuthenticationOptions { UserName = user, Password = password };
var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}GET/greeting")
{
    Authentication = login,
};
var originTrust = new CurlTlsPeerOptions { CertificateAuthorityFile = isCertificateUntrusted ? null : "server.pem" };
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = new CurlTlsOptions { Origin = originTrust } });
try
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string reply = await new StreamReader(body).ReadToEndAsync();
    Console.Write($"read: {reply}");
}
catch (CurlException refused)
{
    Console.WriteLine($"refused: curl code {(int)refused.Code} {refused.Code}: {refused.Message}");
    return (int)refused.Code;
}

return 0;
