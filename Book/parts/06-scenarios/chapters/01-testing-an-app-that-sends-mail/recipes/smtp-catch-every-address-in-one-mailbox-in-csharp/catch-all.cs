// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// The app mails generated addresses with SmtpClient; a Surl catch-all lands them in one mailbox,
// and the test counts that mailbox over POP3 with Curl.Api.
// Run: dotnet run catch-all.cs [-- <case>]
//   (no argument)  one mail to each of three generated addresses
//   one-message    one mail to all three addresses at once
//   no-catch-all   the same three mails to a server with no catch-all
//   other-domain   one mail to an address outside the mail domain
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Net;
using System.Net.Mail;
using Curl.Api;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "each";

// The server: SMTP and POP3 on free ports, example.com, the app's mailbox and the catch-all's.
var options = new SurlServerOptions
{
    ListenUrls = { "smtp://127.0.0.1:0", "pop3://127.0.0.1:0" },
    AllowPlaintextAuthentication = true,
};
options.MailDomains.Add("example.com");
options.Mailboxes.Add("app@example.com:apppass");
options.Mailboxes.Add("catchall@example.com:catchpass");
if (scenario != "no-catch-all")
{
    options.MailCatchAlls.Add("example.com=catchall@example.com");
}

await using SurlServer server = await SurlServer.StartAsync(options);
Uri smtpUrl = server.BoundUrls[0];
string pop3Url = $"{server.BoundUrls[1]}";

// The app: addresses it made up, mailed one message each, or one message for all.
bool isOutsideTheMailDomain = scenario == "other-domain";
string domain = isOutsideTheMailDomain ? "example.org" : "example.com";
int addressCount = isOutsideTheMailDomain ? 1 : 3;
string[] addresses = Enumerable
    .Range(1, addressCount)
    .Select(number => $"user-{number}@{domain}")
    .ToArray();

using (var app = new SmtpClient(smtpUrl.Host, smtpUrl.Port) { Credentials = new NetworkCredential("app@example.com", "apppass") })
{
    try
    {
        SendInvitations(app);
    }
    catch (SmtpFailedRecipientException refused)
    {
        Console.WriteLine($"refused {refused.FailedRecipient}: {refused.Message}");
        return 1;
    }
}

Console.WriteLine($"mailed {addresses.Length} addresses");

// The test: list the catch-all's maildrop over POP3, one line per message, and count the lines.
string scanListing = await ReadCatchAllListingAsync();
int caughtCount = scanListing.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Length;
Console.WriteLine($"caught over POP3: {caughtCount}");

// The same count from the store itself, with no client.
SurlMailboxInfo inbox = (await server.Mail.ListMailboxesAsync("catchall@example.com")).Single();
Console.WriteLine($"caught in the store: {inbox.MessageCount}");

bool wasEachAddressCaughtOnce = caughtCount == addresses.Length;
return wasEachAddressCaughtOnce ? 0 : 1;

void SendInvitations(SmtpClient sender)
{
    if (scenario == "one-message")
    {
        sender.Send("app@example.com", string.Join(",", addresses), "You are invited", "Follow the link to join.");
        return;
    }

    foreach (string address in addresses)
    {
        sender.Send("app@example.com", address, "You are invited", "Follow the link to join.");
    }
}

async Task<string> ReadCatchAllListingAsync()
{
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, pop3Url)
    {
        Authentication = new CurlAuthenticationOptions { UserName = "catchall@example.com", Password = "catchpass" },
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
}
