// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Asks an XMPP server what it offers with service discovery, using Surl.Api and Curl.Api, in one process.
// Run: dotnet run program.cs
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Net.Sockets;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

// The server, in-process, with TLS: a certificate made by `openssl` in setup, and two accounts.
await using SurlServer server = await SurlServer.StartAsync(new SurlServerOptions
{
    ListenUrls = { "xmpp://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    Accounts = { new SurlAccount("alice", "s3cret"), new SurlAccount("bob", "hunter2") },
});

// The client trusts that certificate, as curl --cacert does.
var trustedCertificate = new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem" };
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = new CurlTlsOptions { Origin = trustedCertificate } });

await AskAsync("server", "127.0.0.1", "alice", "s3cret");
await AskAsync("account", "alice@127.0.0.1", "alice", "s3cret");
await AskAsync("?disco", "127.0.0.1?disco", "alice", "s3cret");
await AskAsync("?disco;items", "127.0.0.1?disco;items", "alice", "s3cret");
await AskAsync("node x", "127.0.0.1?disco;node=x", "alice", "s3cret");
await AskAsync("bob", "bob@127.0.0.1", "alice", "s3cret");
await AskAsync("example.com", "example.com", "alice", "s3cret");
await AskAsync("wrong password", "127.0.0.1", "alice", "wrong");
await AskAsync("no login", "127.0.0.1", null, null);

// curl asks for info only. To read the items answer, a program writes the stanzas itself, on a server
// that takes a password with no TLS, which is for a test.
await using SurlServer plaintextServer = await SurlServer.StartAsync(new SurlServerOptions
{
    ListenUrls = { "xmpp://127.0.0.1:0" },
    Accounts = { new SurlAccount("alice", "s3cret") },
    AllowPlaintextAuthentication = true,
});
await AskByHandAsync(plaintextServer);
return 0;

// One question: the entity to ask is the path, and the answer prints on one line.
async Task AskAsync(string label, string entityPath, string? user, string? password)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{entityPath}")
    {
        Authentication = new CurlAuthenticationOptions { UserName = user, Password = password },
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string answer = await new StreamReader(body).ReadToEndAsync();
        Console.WriteLine($"{label}: {answer.Trim()}");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{label}: CurlException {(int)failure.Code} {failure.Code}: {failure.Message}");
    }
}

// A client by hand: SASL PLAIN, a resource, then two IQs to the server and to the account.
static async Task AskByHandAsync(SurlServer plaintextServer)
{
    Uri address = plaintextServer.BoundUrl;
    using var tcp = new TcpClient();
    await tcp.ConnectAsync(address.Host, address.Port);
    NetworkStream stream = tcp.GetStream();
    const string StreamHeader = "<?xml version='1.0'?><stream:stream to='127.0.0.1' xmlns='jabber:client' xmlns:stream='http://etherx.jabber.org/streams' version='1.0'>";

    await SendAndReadReplyAsync(stream, StreamHeader);
    string plainCredentials = Convert.ToBase64String("\0alice\0s3cret"u8.ToArray());
    await SendAndReadReplyAsync(stream, $"<auth xmlns='urn:ietf:params:xml:ns:xmpp-sasl' mechanism='PLAIN'>{plainCredentials}</auth>");
    await SendAndReadReplyAsync(stream, StreamHeader);
    await SendAndReadReplyAsync(stream, "<iq type='set' id='b'><bind xmlns='urn:ietf:params:xml:ns:xmpp-bind'><resource>r</resource></bind></iq>");

    (string Label, string Entity, string DiscoveryKind)[] questions =
    [
        ("raw info, server", "127.0.0.1", "info"),
        ("raw items, server", "127.0.0.1", "items"),
        ("raw items, account", "alice@127.0.0.1", "items"),
    ];
    foreach ((string label, string entity, string discoveryKind) in questions)
    {
        string question = $"<iq type='get' id='q' to='{entity}'><query xmlns='http://jabber.org/protocol/disco#{discoveryKind}'/></iq>";
        string answer = await SendAndReadReplyAsync(stream, question);
        Console.WriteLine($"{label}: {answer}");
    }
}

// Writes the bytes and reads what comes back until the server pauses.
static async Task<string> SendAndReadReplyAsync(NetworkStream stream, string xml)
{
    await stream.WriteAsync(Encoding.UTF8.GetBytes(xml));
    var received = new StringBuilder();
    var buffer = new byte[4096];
    using var pause = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
    try
    {
        while (true)
        {
            int bytesRead = await stream.ReadAsync(buffer, pause.Token);
            if (bytesRead == 0)
            {
                break;
            }

            received.Append(Encoding.UTF8.GetString(buffer, 0, bytesRead));
            pause.CancelAfter(TimeSpan.FromMilliseconds(500));
        }
    }
    catch (OperationCanceledException)
    {
        // A pause of half a second is the end of the reply.
    }

    return received.ToString();
}
