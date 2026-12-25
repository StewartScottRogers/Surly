// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run program.cs -- signalrs alice s3cret`. Package versions are the
// book's pins in Book/build/packages.yml; build/pin.py rewrites these lines, and lint checks they match.
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

// The scheme to listen on, signalrs (TLS) or signalr (plain); the user name and password to log in
// with, or "none" for no login; "plaintext" or "anonymous" to loosen the server; "untrusted" to leave the certificate untrusted.
string scheme = args[0];
string user = args[1];
string password = args[2];
bool allowsPlaintextLogin = args.Contains("plaintext");
bool allowsAnonymous = args.Contains("anonymous");
bool isCertificateUntrusted = args.Contains("untrusted");

// The server, in-process: one account. AllowPlaintextAuthentication is
// --allow-plaintext-auth, AllowAnonymous is --allow-anonymous; both are off unless asked for.
var options = new SurlServerOptions
{
    ListenUrls = { $"{scheme}://127.0.0.1:0" },
    Accounts = { new SurlAccount("alice", "s3cret") },
    AllowPlaintextAuthentication = allowsPlaintextLogin,
    AllowAnonymous = allowsAnonymous,
};
if (scheme == "signalrs")
{
    options.CertificateFile = "server.pem";
    options.KeyFile = "server.key";
}

await using SurlServer server = await SurlServer.StartAsync(options);

// The Body is one hub invocation, sent as curl -d sends it: Curl.Api negotiates with the login,
// opens the hub's WebSocket and answers the completion's result.
CurlAuthenticationOptions? login = user == "none"
    ? null
    : new CurlAuthenticationOptions { UserName = user, Password = password };
var echoInvocation = new CurlRequest(HttpMethod.Post, server.BoundUrl.ToString())
{
    Authentication = login,
    Body = """{"type":1,"target":"Echo","arguments":["hi"]}"""u8.ToArray(),
};
var originTrust = new CurlTlsPeerOptions { CertificateAuthorityFile = isCertificateUntrusted ? null : "server.pem" };
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = new CurlTlsOptions { Origin = originTrust } });
using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
try
{
    CurlResponse response = await client.SendAsync(echoInvocation, timeout.Token);
    await using Stream body = response.Body;
    string echoed = await new StreamReader(body).ReadToEndAsync();
    Console.Write($"Echo: {echoed}");
}
catch (CurlException refused)
{
    Console.WriteLine($"refused: curl code {(int)refused.Code} {refused.Code}: {refused.Message}");
    return (int)refused.Code;
}

return 0;
