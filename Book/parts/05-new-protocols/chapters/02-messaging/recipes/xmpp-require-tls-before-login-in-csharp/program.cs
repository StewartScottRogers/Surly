// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Shows that an XMPP server requires TLS before a login, with Surl.Api for the server and Curl.Api and a plain socket for
// the clients. Run: dotnet run program.cs [-- case]
//   (no argument)  Curl.Api upgrades with STARTTLS, logs in and asks the server's disco info
//   offered        a raw client sends its stream header: what does the server offer?
//   early          a raw client sends a PLAIN login before STARTTLS
//   manual         a raw client upgrades with STARTTLS itself, then logs in
//   xmpps          Curl.Api over xmpps://
//   untrusted      Curl.Api without the certificate
//   wrong          a wrong password
//   no-login       no login
//   no-cert        a server with no certificate and no loosening
//   plain-offered  a server with AllowPlaintextAuthentication and no certificate: what does it offer?
//   plain-login    the same server accepts a PLAIN login in clear
//   plain-curl     the same server, Curl.Api with no TLS
//   plain-wrong    the same server, a wrong password
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Surl.Api;

string caseName = args.Length > 0 ? args[0] : "solution";
const string StreamHeader = "<?xml version='1.0'?><stream:stream to='127.0.0.1' xmlns='jabber:client' xmlns:stream='http://etherx.jabber.org/streams' version='1.0'>";
bool isPlaintextServer = caseName.StartsWith("plain-");
bool hasNoCertificate = caseName == "no-cert";

SurlServerOptions options = ServerOptions();
if (hasNoCertificate)
{
    await TryToStartWithoutACertificateAsync(options);
    return 0;
}

await using SurlServer server = await SurlServer.StartAsync(options);
Uri xmpp = server.BoundUrls[0];
var trustedCertificate = new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem" };
await using CurlClient trustingClient = CurlClient.Create(new CurlClientOptions { Tls = new CurlTlsOptions { Origin = trustedCertificate } });
await using CurlClient bareClient = CurlClient.Create();

switch (caseName)
{
    case "offered":
    case "plain-offered":
        await PrintOfferedFeaturesAsync(xmpp);
        break;
    case "early":
        await PrintAnswerToAnEarlyLoginAsync(xmpp, "</failure>");
        break;
    case "plain-login":
        await PrintAnswerToAnEarlyLoginAsync(xmpp, "<success");
        break;
    case "manual":
        await UpgradeByHandThenLogInAsync(xmpp);
        break;
    case "xmpps":
        await AskDiscoveryInfoAsync(trustingClient, server.BoundUrls[1], "alice", "s3cret");
        break;
    case "untrusted":
        await AskDiscoveryInfoAsync(bareClient, xmpp, "alice", "s3cret");
        break;
    case "wrong":
        await AskDiscoveryInfoAsync(trustingClient, xmpp, "alice", "wrong");
        break;
    case "no-login":
        await AskDiscoveryInfoAsync(trustingClient, xmpp, null, null);
        break;
    case "plain-curl":
        await AskDiscoveryInfoAsync(bareClient, xmpp, "alice", "s3cret");
        break;
    case "plain-wrong":
        await AskDiscoveryInfoAsync(bareClient, xmpp, "alice", "wrong");
        break;
    default:
        await AskDiscoveryInfoAsync(trustingClient, xmpp, "alice", "s3cret");
        break;
}

return 0;

SurlServerOptions ServerOptions()
{
    var serverOptions = new SurlServerOptions
    {
        ListenUrls = { "xmpp://127.0.0.1:0" },
        Accounts = { new SurlAccount("alice", "s3cret") },
    };
    if (isPlaintextServer)
    {
        serverOptions.AllowPlaintextAuthentication = true;
        return serverOptions;
    }

    if (hasNoCertificate)
    {
        return serverOptions;
    }

    serverOptions.ListenUrls.Add("xmpps://127.0.0.1:0");
    serverOptions.CertificateFile = "server.pem";
    serverOptions.KeyFile = "server.key";
    return serverOptions;
}

static async Task TryToStartWithoutACertificateAsync(SurlServerOptions serverOptions)
{
    try
    {
        await using SurlServer refused = await SurlServer.StartAsync(serverOptions);
        Console.WriteLine("started");
    }
    catch (SurlServerStartException failure)
    {
        Console.WriteLine($"SurlServerStartException: exit {(int)failure.ExitCode}, {failure.Message}");
    }
}

// SASL PLAIN is the account name and the password after a NUL byte each, in base64: here alice and s3cret.
static string PlainLoginStanza()
{
    string credentials = Convert.ToBase64String("\0alice\0s3cret"u8.ToArray());
    return "<auth xmlns='urn:ietf:params:xml:ns:xmpp-sasl' mechanism='PLAIN'>" + credentials + "</auth>";
}

static string Between(string text, string from, string to)
{
    int start = text.IndexOf(from, StringComparison.Ordinal);
    int end = text.IndexOf(to, StringComparison.Ordinal) + to.Length;
    return text[start..end];
}

static async Task PrintOfferedFeaturesAsync(Uri xmpp)
{
    using var rawClient = new RawClient(xmpp);
    await rawClient.SendAsync(StreamHeader);
    string received = await rawClient.ReadUntilAsync("</stream:features>");
    Console.WriteLine(Between(received, "<stream:features>", "</stream:features>"));
}

static async Task PrintAnswerToAnEarlyLoginAsync(Uri xmpp, string expectedMarker)
{
    using var rawClient = new RawClient(xmpp);
    await rawClient.SendAsync(StreamHeader + PlainLoginStanza());
    string answer = await rawClient.ReadUntilAsync(expectedMarker);
    Console.WriteLine(Regex.Match(answer, "<failure.*</failure>|<success[^>]*>").Value);
}

// Curl.Api upgrades with STARTTLS itself when the server asks, logs in, and asks the server's domain what it is.
static async Task AskDiscoveryInfoAsync(CurlClient client, Uri server, string? user, string? password)
{
    var request = new CurlRequest(HttpMethod.Get, server + "127.0.0.1")
    {
        Authentication = user is null ? null : new CurlAuthenticationOptions { UserName = user, Password = password },
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        Console.Write(await new StreamReader(body).ReadToEndAsync());
    }
    catch (CurlException failure)
    {
        Console.WriteLine(RefusalMessage(failure));
    }
}

// A refusal is a CurlException; a TLS error's wording is the TLS library's, so only its code is shown.
static string RefusalMessage(CurlException failure)
{
    int errorCode = (int)failure.Code;
    bool isCertificateFailure = errorCode == 60;
    if (isCertificateFailure)
    {
        return $"refused: curl error {errorCode}";
    }

    return $"refused: curl error {errorCode}: {failure.Message}";
}

// What curl does for a client, by hand: ask for STARTTLS, run the handshake on the same connection, start the stream
// again, and only then log in.
static async Task UpgradeByHandThenLogInAsync(Uri xmpp)
{
    using var rawClient = new RawClient(xmpp);
    await rawClient.SendAsync(StreamHeader);
    await rawClient.ReadUntilAsync("</stream:features>");
    await rawClient.SendAsync("<starttls xmlns='urn:ietf:params:xml:ns:xmpp-tls'/>");
    string proceedAnswer = await rawClient.ReadUntilAsync("<proceed");
    Console.WriteLine(Regex.Match(proceedAnswer, "<proceed[^>]*>").Value);

    rawClient.Stream = await UpgradeToTlsAsync(rawClient.Stream);

    await rawClient.SendAsync(StreamHeader);
    string features = await rawClient.ReadUntilAsync("</stream:features>");
    bool isPlainOffered = features.Contains("<mechanism>PLAIN</mechanism>");
    Console.WriteLine(isPlainOffered ? "mechanisms offered, PLAIN among them" : "no PLAIN");
    await rawClient.SendAsync(PlainLoginStanza());
    string loginAnswer = await rawClient.ReadUntilAsync("<success");
    Console.WriteLine(Regex.Match(loginAnswer, "<success[^>]*>").Value);
}

// The client trusts exactly the server's own certificate, by its hash.
static async Task<Stream> UpgradeToTlsAsync(Stream plainStream)
{
    using var handshakeTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    X509Certificate2 serverCertificate = X509Certificate2.CreateFromPemFile("server.pem", "server.key");
    var tlsStream = new SslStream(
        plainStream,
        false,
        (_, presented, _, _) => presented?.GetCertHashString() == serverCertificate.GetCertHashString());
    await tlsStream.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = "127.0.0.1" }, handshakeTimeout.Token);
    return tlsStream;
}

// A client that sends and reads XML as it is, with no library between: the bytes of a chat client's first minute.
sealed class RawClient : IDisposable
{
    private readonly TcpClient tcp = new();

    public RawClient(Uri server)
    {
        tcp.Connect(server.Host, server.Port);
        Stream = tcp.GetStream();
    }

    public Stream Stream { get; set; }

    public async Task SendAsync(string xml) => await Stream.WriteAsync(Encoding.UTF8.GetBytes(xml));

    // Reads until the text holds the marker, with a bound: a server that never sends it fails the read, not the run.
    public async Task<string> ReadUntilAsync(string marker)
    {
        using var readTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var received = new StringBuilder();
        var buffer = new byte[4096];
        while (!received.ToString().Contains(marker))
        {
            int bytesRead = await Stream.ReadAsync(buffer, readTimeout.Token);
            if (bytesRead == 0)
            {
                throw new EndOfStreamException($"the server closed the connection before {marker}");
            }

            received.Append(Encoding.UTF8.GetString(buffer, 0, bytesRead));
        }

        return received.ToString();
    }

    public void Dispose() => tcp.Dispose();
}
