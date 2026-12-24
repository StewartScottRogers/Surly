// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run program.cs -- stomps alice s3cret`. Package versions are the
// book's pins in Book/build/packages.yml; build/pin.py rewrites these lines, and lint checks they match.
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

// The scheme to listen on, stomps (TLS) or stomp (plain); the user name and password to log in with,
// or "none" for no login; "plaintext" to loosen the server; "untrusted" to leave the certificate untrusted.
string scheme = args[0];
string user = args[1];
string password = args[2];
bool allowsPlaintextLogin = args.Contains("plaintext");
bool isCertificateUntrusted = args.Contains("untrusted");

// The server, in-process: one account and one queue. AllowPlaintextAuthentication is --allow-plaintext-auth.
var options = new SurlServerOptions
{
    ListenUrls = { $"{scheme}://127.0.0.1:0" },
    Accounts = { new SurlAccount("alice", "s3cret") },
    AllowPlaintextAuthentication = allowsPlaintextLogin,
    RecordExchanges = true,
};
options.Queues.Add("jobs");
if (scheme == "stomps")
{
    options.CertificateFile = "server.pem";
    options.KeyFile = "server.key";
}

await using SurlServer server = await SurlServer.StartAsync(options);

// The client: a login, the certificate to trust (curl -u and --cacert) and a message to send (-d).
CurlAuthenticationOptions? login = user == "none"
    ? null
    : new CurlAuthenticationOptions { UserName = user, Password = password };
var sendToJobs = new CurlRequest(HttpMethod.Post, $"{server.BoundUrl}queue/jobs")
{
    Body = CurlContent.FromBytes("hello"u8.ToArray()),
    Authentication = login,
};
var originTrust = new CurlTlsPeerOptions { CertificateAuthorityFile = isCertificateUntrusted ? null : "server.pem" };
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = new CurlTlsOptions { Origin = originTrust } });
try
{
    CurlResponse response = await client.SendAsync(sendToJobs, CancellationToken.None);
    await response.Body.DisposeAsync();
}
catch (CurlException refused)
{
    Console.WriteLine($"refused: curl code {(int)refused.Code} {refused.Code}: {refused.Message}");
    return (int)refused.Code;
}

// The send is not acknowledged, so the call can return before the server has applied it: wait, for at
// most 10 s, for the end of the client's exchange, which the server records after applying it.
var exchangeEndedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded, AfterSequence = 0 };
await server.WaitForEventAsync(exchangeEndedQuery, TimeSpan.FromSeconds(10));

// The server holds the message, so it can say what the login let through.
SurlQueuePage held = await server.Messages.BrowseQueueAsync("jobs", -1, 100, CancellationToken.None);
IEnumerable<string> messageTexts = held.Messages
    .Select(message => Encoding.UTF8.GetString(message.Payload.Span));
Console.WriteLine($"queue jobs holds {held.ReadyCount}: {string.Join(", ", messageTexts)}");
return 0;
