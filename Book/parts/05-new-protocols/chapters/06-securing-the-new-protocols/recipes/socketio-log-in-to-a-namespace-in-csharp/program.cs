// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run program.cs -- socketios alice s3cret`. Package versions are the
// book's pins in Book/build/packages.yml; build/pin.py rewrites these lines, and lint checks they match.
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using Curl.Api;
using Curl.Api.Errors;
using Surl.Protocol.Abstractions;
using Surl.Api;

// The scheme to listen on, socketios (TLS) or socketio (plain); the user name and password to log in
// with, or "none" for no login; "plaintext" to loosen the server; "untrusted" to leave the certificate
// untrusted; "token" to serve a token account (:tok123); "bearer" to send the password argument as a
// bearer token (--oauth2-bearer) instead of a user name and password.
string scheme = args[0];
string user = args[1];
string password = args[2];
bool allowsPlaintextLogin = args.Contains("plaintext");
bool isCertificateUntrusted = args.Contains("untrusted");
bool hasTokenAccount = args.Contains("token");
bool sendsBearerToken = args.Contains("bearer");

// The server, in-process: one account. AllowPlaintextAuthentication is --allow-plaintext-auth.
SurlAccount account = hasTokenAccount
    ? new SurlAccount("", "tok123")
    : new SurlAccount("alice", "s3cret");
var options = new SurlServerOptions
{
    ListenUrls = { $"{scheme}://127.0.0.1:0" },
    Accounts = { account },
    AllowPlaintextAuthentication = allowsPlaintextLogin,
    RecordExchanges = true,
};
if (scheme == "socketios")
{
    options.CertificateFile = "server.pem";
    options.KeyFile = "server.key";
}

await using SurlServer server = await SurlServer.StartAsync(options);

// The client: a login (curl -u, or --oauth2-bearer), the certificate to trust (--cacert) and one event to emit (-d). The
// call ends at the first event the server sends back; Timeout (curl -m 3) bounds it all the same.
var chatEvent = new CurlRequest(HttpMethod.Post, server.BoundUrl.ToString())
{
    Body = CurlContent.FromBytes("[\"chat\",\"hi\"]"u8.ToArray()),
    Authentication = LoginFor(user, password, sendsBearerToken),
};
var originTrust = new CurlTlsPeerOptions { CertificateAuthorityFile = isCertificateUntrusted ? null : "server.pem" };
await using CurlClient client = CurlClient.Create(new CurlClientOptions
{
    Tls = new CurlTlsOptions { Origin = originTrust },
    Timeout = TimeSpan.FromSeconds(3),
});
try
{
    CurlResponse response = await client.SendAsync(chatEvent, CancellationToken.None);
    await using Stream body = response.Body;
    string eventsSentBack = await new StreamReader(body).ReadToEndAsync();

    // The join was accepted and the event came back. Ask the server what it judged of the login.
    var loginJudgedQuery = new SurlEventQuery { Kind = SurlEventKind.LoginJudged, AfterSequence = 0 };
    LoginJudgedEvent judged = (LoginJudgedEvent)await server.WaitForEventAsync(loginJudgedQuery, TimeSpan.FromSeconds(10));
    Console.WriteLine($"joined: {eventsSentBack.TrimEnd()}; login accepted {judged.IsAccepted}");
    return 0;
}
catch (CurlException refused)
{
    Console.WriteLine($"refused: curl code {(int)refused.Code} {refused.Code}: {refused.Message}");
    return (int)refused.Code;
}

// An empty password argument is no password at all, as with a token account's user name alone.
static CurlAuthenticationOptions? LoginFor(string user, string password, bool sendsBearerToken)
{
    if (user == "none")
    {
        return null;
    }

    if (sendsBearerToken)
    {
        return new CurlAuthenticationOptions { XOAuth2Bearer = password };
    }

    string? passwordOrNone = password == "" ? null : password;
    return new CurlAuthenticationOptions { UserName = user, Password = passwordOrNone };
}
