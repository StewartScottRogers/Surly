// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# test whose HTTPS and SMTPS servers carry certificates one test certificate authority signed,
// and whose clients trust that authority alone. The certificates come from setup: in recipe.yml.
// Run: dotnet run trust-ca.cs [-- <case>]
//   (no argument)  trust ca.pem: fetch over HTTPS, send over SMTPS, find the mail in Ann's mailbox
//   no-ca          trust nothing: both clients fail
//   stray          trust ca.pem, against a server another authority signed for
//   insecure       skip the check against that server
//   revocation     trust ca.pem, without NoRevoke
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Tls;
using Surl.Api;
using Surl.Protocol.Abstractions;

string mode = args.Length > 0 ? args[0] : "trusted";
bool isAgainstStrayServer = mode is "stray" or "insecure";
bool shouldTrustTestCa = mode != "no-ca";
bool shouldSkipRevocationCheck = mode != "revocation";
bool shouldVerifyServer = mode != "insecure";

await using SurlServer web = await StartWebServerAsync();
await using SurlServer mail = await StartMailServerAsync();

// The clients' trust: the test CA alone. NoRevoke is --ssl-no-revoke, for Windows, which asks
// about revocation and finds no revocation list in a test certificate.
var peer = new CurlTlsPeerOptions
{
    CertificateAuthorityFile = shouldTrustTestCa ? "ca.pem" : null,
    SslOptions = shouldSkipRevocationCheck ? SslOptions.NoRevoke : SslOptions.None,
    VerifyPeer = shouldVerifyServer,
    VerifyHost = shouldVerifyServer,
};
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = new CurlTlsOptions { Origin = peer } });

await FetchOverHttpsAsync();

bool isWebOnlyCase = mode is "stray" or "insecure" or "revocation";
if (isWebOnlyCase)
{
    return 0;
}

bool wasMailSent = await SendMailOverSmtpsAsync();
if (!wasMailSent)
{
    return 0;
}

// Delivery is asynchronous: wait, with a bound, for the mail to reach Ann's mailbox.
var annMailboxChanged = new SurlEventQuery
{
    Kind = SurlEventKind.StoreChanged,
    Store = StoreKind.Mail,
    Name = "ann@example.com",
};
await mail.WaitForEventAsync(annMailboxChanged, TimeSpan.FromSeconds(10), CancellationToken.None);
SurlMessagePage annInbox = await mail.Mail.ListMessagesAsync("ann@example.com", "INBOX");
Console.WriteLine($"ann@example.com holds {annInbox.Messages.Count}");
return 0;

// HTTPS with the www certificate; or, for stray and insecure, a certificate another authority signed.
async Task<SurlServer> StartWebServerAsync()
{
    string certificateName = isAgainstStrayServer ? "stray" : "www";
    var webOptions = new SurlServerOptions
    {
        ListenUrls = { "https://127.0.0.1:0" },
        CertificateFile = $"{certificateName}.pem",
        KeyFile = $"{certificateName}.key",
    };
    webOptions.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
    return await SurlServer.StartAsync(webOptions);
}

// SMTPS with the mail certificate, for example.com: the app's mailbox and Ann's.
async Task<SurlServer> StartMailServerAsync()
{
    var mailOptions = new SurlServerOptions
    {
        ListenUrls = { "smtps://127.0.0.1:0" },
        CertificateFile = "mail.pem",
        KeyFile = "mail.key",
        RecordExchanges = true,
    };
    mailOptions.MailDomains.Add("example.com");
    mailOptions.Mailboxes.Add("app@example.com:apppass");
    mailOptions.Mailboxes.Add("ann@example.com:annpass");
    return await SurlServer.StartAsync(mailOptions);
}

async Task FetchOverHttpsAsync()
{
    try
    {
        var request = new CurlRequest(HttpMethod.Get, $"{web.BoundUrl}hello.txt");
        CurlResponse page = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = page.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        Console.WriteLine($"HTTPS {(int)page.StatusCode}: {text.TrimEnd()}");
    }
    catch (CurlException refusal)
    {
        Console.WriteLine($"HTTPS refused: {refusal.Code} ({(int)refusal.Code})");
    }
}

async Task<bool> SendMailOverSmtpsAsync()
{
    var request = new CurlRequest(HttpMethod.Put, $"{mail.BoundUrl}client.example.com")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "app@example.com", Password = "apppass" },
        Mail = new CurlMailOptions { MailFrom = "app@example.com", MailRecipients = ["ann@example.com"] },
        Body = "From: app@example.com\r\nTo: ann@example.com\r\nSubject: Signed by the test CA\r\n\r\nThis came over SMTPS.\r\n"u8.ToArray(),
    };
    try
    {
        CurlResponse sent = await client.SendAsync(request, CancellationToken.None);
        await sent.Body.DisposeAsync();
        Console.WriteLine($"SMTPS {sent.StatusCode}");
        return true;
    }
    catch (CurlException refusal)
    {
        Console.WriteLine($"SMTPS refused: {refusal.Code} ({(int)refusal.Code})");
        return false;
    }
}
