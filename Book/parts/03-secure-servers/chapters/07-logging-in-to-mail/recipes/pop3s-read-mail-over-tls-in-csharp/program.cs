// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run program.cs -- trusted`. Package versions are the book's
// pins in Book/build/packages.yml; build/pin.py rewrites these lines, and lint checks they match.
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Tls;
using Surl.Api;

// What the client does: trusted (names the certificate as the one to trust), untrusted (names
// nothing), wrong-name (trusts it but reaches the server as localhost), or wrong-password.
string mode = args[0];

// The server, in-process: Ann's mailbox over pop3s://. CertificateFile and KeyFile are --cert and --key.
var options = new SurlServerOptions
{
    ListenUrls = { "pop3s://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
};
options.MailDomains.Add("example.com");
options.Mailboxes.Add("ann@example.com:annpass");

await using SurlServer server = await SurlServer.StartAsync(options);

// The mailbox under test holds one message, put straight into the store.
byte[] message = Encoding.ASCII.GetBytes(
    "From: app@example.com\r\nTo: ann@example.com\r\nSubject: Hello\r\n\r\nA test message.\r\n");
await server.Mail.DeliverAsync("ann@example.com", message, CancellationToken.None);

CurlTlsPeerOptions tls = mode == "untrusted"
    ? new CurlTlsPeerOptions()
    : new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem" };
string host = mode == "wrong-name" ? "localhost" : "127.0.0.1";
string password = mode == "wrong-password" ? "wrong" : "annpass";
string maildropUrl = $"pop3s://{host}:{server.BoundUrl.Port}/";

await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = new CurlTlsOptions { Origin = tls } });
try
{
    string listing = await ReadAsync(maildropUrl);
    Console.WriteLine($"maildrop: {listing.Trim()}");

    string firstMessage = await ReadAsync(maildropUrl + "1");
    string[] lines = firstMessage.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
    Console.WriteLine($"message 1 first line: {lines[0]}");
    Console.WriteLine($"message 1 subject: {lines.First(line => line.StartsWith("Subject: "))}");
}
catch (CurlException refusal)
{
    Console.WriteLine($"refused: curl code {(int)refusal.Code} {refusal.Code}");
    return (int)refusal.Code;
}

return 0;

async Task<string> ReadAsync(string url)
{
    var request = new CurlRequest(HttpMethod.Get, url)
    {
        Authentication = new CurlAuthenticationOptions { UserName = "ann@example.com", Password = password },
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body, Encoding.ASCII).ReadToEndAsync();
}
