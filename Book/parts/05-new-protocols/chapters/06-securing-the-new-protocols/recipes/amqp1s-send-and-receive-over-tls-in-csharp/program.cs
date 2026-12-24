// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Sends a message to an in-process surl over AMQP 1.0 on TLS and receives it, with Curl.Api. PLAIN is refused over
// plain amqp1, accepted over amqp1s, and a certificate the client does not trust fails the call.
// Run: dotnet run program.cs [-- case]
//   (no argument)            alice sends hello to orders over amqp1s, trusting the certificate, and receives it
//   plain-refused            the same login over plain amqp1 on the same server
//   plaintext-allowed        plain amqp1 on a server given AllowPlaintextAuthentication
//   plaintext-wrong-password a wrong password over plain amqp1 with AllowPlaintextAuthentication
//   anonymous-allowed        no login over plain amqp1 on a server given AllowAnonymous
//   wrong-password           a wrong password over amqp1s
//   no-login                 no login at all over amqp1s
//   untrusted-certificate    amqp1s with no certificate to trust
//   nothing-waiting          a receive at an address nothing was sent to
//   needs-a-certificate      start an amqp1s listener with no certificate
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "solution";

// One server, two listeners: amqp1s with the certificate that setup made, and plain amqp1. One account and, unless a
// case asks for it, no loosening: AllowPlaintextAuthentication is --allow-plaintext-auth, AllowAnonymous is
// --allow-anonymous.
bool startsWithoutCertificate = scenario == "needs-a-certificate";
var options = new SurlServerOptions
{
    ListenUrls = { "amqp1s://127.0.0.1:0", "amqp1://127.0.0.1:0" },
    CertificateFile = startsWithoutCertificate ? null : "server.pem",
    KeyFile = startsWithoutCertificate ? null : "server.key",
    AllowPlaintextAuthentication = scenario is "plaintext-allowed" or "plaintext-wrong-password",
    AllowAnonymous = scenario == "anonymous-allowed",
};
options.Accounts.Add(new SurlAccount("alice", "s3cret"));

SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refused)
{
    // The same refusal surl makes: exit 58, a listener of that scheme with no certificate.
    Console.WriteLine($"start refused: {(int)refused.ExitCode} {refused.ExitCode}");
    return 1;
}

await using SurlServer runningServer = server;
Uri amqp1sListener = server.BoundUrls[0];
Uri amqp1Listener = server.BoundUrls[1];

// The client trusts the certificate setup made, except in the case that leaves it out (curl --cacert).
bool trustsCertificate = scenario != "untrusted-certificate";
CurlClientOptions clientOptions = trustsCertificate
    ? OptionsTrustingCertificate("server.pem")
    : new CurlClientOptions();
await using CurlClient client = CurlClient.Create(clientOptions);

string outcome = scenario switch
{
    "plain-refused" => await SendAndReceiveAsync(amqp1Listener, "orders", "alice", "s3cret"),
    "plaintext-allowed" => await SendAndReceiveAsync(amqp1Listener, "orders", "alice", "s3cret"),
    "plaintext-wrong-password" => await SendAndReceiveAsync(amqp1Listener, "orders", "alice", "wrong"),
    "anonymous-allowed" => await SendAndReceiveAsync(amqp1Listener, "orders", null, null),
    "wrong-password" => await SendAndReceiveAsync(amqp1sListener, "orders", "alice", "wrong"),
    "no-login" => await SendAndReceiveAsync(amqp1sListener, "orders", null, null),
    "nothing-waiting" => await ReceiveWithinTwoSecondsAsync(amqp1sListener, "refunds"),
    _ => await SendAndReceiveAsync(amqp1sListener, "orders", "alice", "s3cret"),
};
Console.WriteLine(outcome);

return 0;

static CurlClientOptions OptionsTrustingCertificate(string certificateFile)
{
    var origin = new CurlTlsPeerOptions { CertificateAuthorityFile = certificateFile };
    return new CurlClientOptions { Tls = new CurlTlsOptions { Origin = origin } };
}

static CurlAuthenticationOptions? LoginFor(string? user, string? password) =>
    user is null ? null : new CurlAuthenticationOptions { UserName = user, Password = password };

// A POST sends one message to the address and a GET receives one from it. AMQP 1.0 has only the address, no
// virtual host. A refusal is a CurlException with curl's own code, not a status.
async Task<string> SendAndReceiveAsync(Uri listener, string address, string? user, string? password)
{
    var send = new CurlRequest(HttpMethod.Post, $"{listener}{address}")
    {
        Authentication = LoginFor(user, password),
        Body = CurlContent.FromBytes(Encoding.UTF8.GetBytes("hello")),
    };
    var receive = new CurlRequest(HttpMethod.Get, $"{listener}{address}")
    {
        Authentication = LoginFor(user, password),
    };
    try
    {
        await client.SendAsync(send, CancellationToken.None);
        CurlResponse response = await client.SendAsync(receive, CancellationToken.None);
        await using Stream body = response.Body;
        string message = await new StreamReader(body).ReadToEndAsync();
        return $"received: {message}";
    }
    catch (CurlException failed)
    {
        return DescribeRefusal(failed);
    }
}

// A receive at an address nothing was sent to waits, so the caller's own time limit ends it (curl -m).
async Task<string> ReceiveWithinTwoSecondsAsync(Uri listener, string address)
{
    var receive = new CurlRequest(HttpMethod.Get, $"{listener}{address}")
    {
        Authentication = LoginFor("alice", "s3cret"),
    };
    using var twoSecondLimit = new CancellationTokenSource(TimeSpan.FromSeconds(2));
    try
    {
        CurlResponse response = await client.SendAsync(receive, twoSecondLimit.Token);
        await using Stream body = response.Body;
        string message = await new StreamReader(body).ReadToEndAsync(twoSecondLimit.Token);
        return $"received: {message}";
    }
    catch (OperationCanceledException)
    {
        return "cancelled after 2 seconds, nothing received";
    }
    catch (CurlException failed)
    {
        return DescribeRefusal(failed);
    }
}

// Only a login refusal has words of surl's; a certificate refusal is the TLS library's, so the code is enough.
static string DescribeRefusal(CurlException failed)
{
    string refusal = $"refused: {(int)failed.Code} {failed.Code}";
    bool isLoginRefusal = (int)failed.Code == 67;
    if (isLoginRefusal)
    {
        return $"{refusal}: {failed.Message}";
    }

    return refusal;
}
