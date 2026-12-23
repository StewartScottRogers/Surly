// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of an app's password reset mail against an in-process surl: the app sends three mails, and
// the test waits for each delivery, then checks recipient, subject and link in the stored copy.
// Run: dotnet run check-reset-mail.cs
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using System.Text.RegularExpressions;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

// SMTP and IMAP on free ports over one mail store; each stored copy starts with Delivered-To.
var options = new SurlServerOptions
{
    ListenUrls = { "smtp://127.0.0.1:0", "imap://127.0.0.1:0" },
    MailDeliveredTo = true,
    RecordExchanges = true,
};
options.MailDomains.Add("example.com");
string[] mailboxOwners = ["app", "ann", "bob", "carol", "dave"];
foreach (string owner in mailboxOwners)
{
    options.Mailboxes.Add($"{owner}@example.com:{owner}pass");
}

await using SurlServer server = await SurlServer.StartAsync(options);
string smtpUrl = $"{server.BoundUrls[0]}";
string imapUrl = $"{server.BoundUrls[1]}";

// The app's three runs: the right mail to ann, a local link to carol, and To: dave sent to bob.
await SendAsync("ann@example.com", ResetMail("ann@example.com", "https://app.example.com/reset/4f9c2a7e"));
await SendAsync("carol@example.com", ResetMail("carol@example.com", "http://localhost:5000/reset/9b03d6e1"));
await SendAsync("bob@example.com", ResetMail("dave@example.com", "https://app.example.com/reset/c71e0a52"));

// The test. Recipient and subject: the first copy in ann's INBOX, once it is there.
string annsMail = await DeliveredAsync("ann@example.com", TimeSpan.FromSeconds(10));
Console.WriteLine($"ann: {HeaderFields(annsMail, "Delivered-To", "Subject")}");
Console.WriteLine($"ann's link: {ResetLink(annsMail)}");
Console.WriteLine($"search in ann's INBOX: {await SearchForTheResetMailAsync("ann@example.com")}");

// The local link: delivered, but the search for the right link finds nothing.
string carolsMail = await DeliveredAsync("carol@example.com", TimeSpan.FromSeconds(10));
Console.WriteLine($"search in carol's INBOX: {await SearchForTheResetMailAsync("carol@example.com")}");
Console.WriteLine($"carol's link: {ResetLink(carolsMail)}");

// The wrong envelope: nothing reaches dave, so a two-second wait ends; bob has the copy.
try
{
    await DeliveredAsync("dave@example.com", TimeSpan.FromSeconds(2));
    Console.WriteLine("dave: delivered");
}
catch (TimeoutException)
{
    Console.WriteLine("dave: TimeoutException after 2 s");
}

string bobsMail = await DeliveredAsync("bob@example.com", TimeSpan.FromSeconds(10));
Console.WriteLine($"bob: {HeaderFields(bobsMail, "Delivered-To", "To")}");
return 0;

static byte[] ResetMail(string to, string link)
{
    string message =
        $"From: app@example.com\r\nTo: {to}\r\nSubject: Reset your password\r\n\r\n" +
        $"Someone asked to reset the password for {to}.\r\nOpen this link to choose a new one:\r\n{link}\r\n";
    return Encoding.ASCII.GetBytes(message);
}

// The app's send through Curl.Api: the envelope recipient is the one that counts.
async Task SendAsync(string recipient, byte[] message)
{
    var request = new CurlRequest(HttpMethod.Put, smtpUrl + "app.example.com")
    {
        Mail = new CurlMailOptions { MailFrom = "app@example.com", MailRecipients = [recipient] },
        Authentication = new CurlAuthenticationOptions { UserName = "app@example.com", Password = "apppass" },
        Body = message,
    };

    await using CurlClient client = CurlClient.Create();
    await client.SendAsync(request, CancellationToken.None);
}

// Waits, within the bound, for the first delivery to owner's mailbox, then reads that copy from the store.
async Task<string> DeliveredAsync(string owner, TimeSpan bound)
{
    var deliveryToOwner = new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail, Name = owner };
    await server.WaitForEventAsync(deliveryToOwner, bound);
    SurlMailMessage message = await server.Mail.ReadMessageAsync(owner, "INBOX", 1);
    return Encoding.ASCII.GetString(message.Bytes.Span);
}

// The named header fields, in the order the message has them.
static string HeaderFields(string message, params string[] fieldNames)
{
    string header = message[..message.IndexOf("\r\n\r\n")];
    IEnumerable<string> wantedLines = header
        .Split("\r\n")
        .Where(line => fieldNames.Any(fieldName => line.StartsWith(fieldName + ": ")));
    return string.Join(" | ", wantedLines);
}

// The first reset link in the message, whatever its scheme and host.
static string ResetLink(string message) => Regex.Match(message, @"https?://\S+/reset/[0-9a-f]+").Value;

// Recipient, subject and link in one IMAP SEARCH, as the owner.
async Task<string> SearchForTheResetMailAsync(string owner)
{
    string password = owner[..owner.IndexOf('@')] + "pass";
    string searchUrl = imapUrl
        + $"INBOX?TO%20{owner}%20SUBJECT%20%22Reset%20your%20password%22%20BODY%20https://app.example.com/reset/";
    var search = new CurlRequest(HttpMethod.Get, searchUrl)
    {
        Authentication = new CurlAuthenticationOptions { UserName = owner, Password = password },
    };

    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(search, CancellationToken.None);
    await using Stream body = response.Body;
    string matches = await new StreamReader(body).ReadToEndAsync();
    return matches.Trim();
}
