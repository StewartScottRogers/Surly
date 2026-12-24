// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of a mail client's run: the app reads two orders and marks the spam \Deleted over IMAP
// with Curl.Api; the test then reads every message's flags from Surl.Api's store.
// Run: dotnet run app-flags.cs
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Surl.Api;

const string Ann = "ann@example.com";

// IMAP on a free port, example.com, one mailbox.
var options = new SurlServerOptions { ListenUrls = { "imap://127.0.0.1:0" } };
options.MailDomains.Add("example.com");
options.Mailboxes.Add("ann@example.com:annpass");
await using SurlServer server = await SurlServer.StartAsync(options);
string imapUrl = $"{server.BoundUrls[0]}";
var annLogin = new CurlAuthenticationOptions { UserName = Ann, Password = "annpass" };

// Four messages into ann's INBOX; DeliverAsync returns once each is stored.
string[] subjects = ["Order 1 shipped", "Order 2 shipped", "You have won a prize", "Our autumn newsletter"];
foreach (string subject in subjects)
{
    string message = $"From: shop@example.com\r\nTo: ann@example.com\r\nSubject: {subject}\r\n\r\nSee inside.\r\n";
    await server.Mail.DeliverAsync(Ann, Encoding.ASCII.GetBytes(message));
}

// The app's run: it reads both orders, reads the spam's subject and marks it \Deleted, and leaves the newsletter alone.
await ImapAsync("INBOX;UID=1");
await ImapAsync("INBOX;UID=2");
await ImapAsync("INBOX;UID=3;SECTION=HEADER.FIELDS%20(SUBJECT)");
await ImapAsync("INBOX", @"STORE 3 +FLAGS (\Deleted)");

// The test: every message's flags, from the store, which sets none.
Console.WriteLine($"after the app: {await FlagsInInboxAsync()}");
Console.WriteLine($"listed again: {await FlagsInInboxAsync()}");
Console.WriteLine($"IMAP UNSEEN: {await ImapAsync("INBOX?UNSEEN")}");
Console.WriteLine($"IMAP DELETED: {await ImapAsync("INBOX?DELETED")}");
Console.WriteLine($"IMAP SEEN NOT DELETED: {await ImapAsync("INBOX?SEEN%20NOT%20DELETED")}");

IReadOnlyList<SurlMailboxInfo> mailboxes = await server.Mail.ListMailboxesAsync(Ann);
SurlMailboxInfo inbox = mailboxes.Single(mailbox => mailbox.Name == "INBOX");
Console.WriteLine($"store: {inbox.MessageCount} messages, {inbox.UnseenCount} unseen");

// Reading through the store sets no flag; fetching over IMAP to look is a read and sets \Seen.
SurlMailMessage peeked = await server.Mail.ReadMessageAsync(Ann, "INBOX", 4);
string peekedFlags = string.Join(" ", peeked.Summary.Flags);
Console.WriteLine($"ReadMessageAsync UID 4: {peeked.Bytes.Length} bytes, flags ({peekedFlags})");
await ImapAsync("INBOX;UID=4");
Console.WriteLine($"after an IMAP fetch of UID 4: {await FlagsInInboxAsync()}");
Console.WriteLine($"STORE 4 -FLAGS (\\Seen): {await ImapAsync("INBOX", @"STORE 4 -FLAGS (\Seen)")}");

// EXPUNGE removes what is marked \Deleted; numbers shift, UIDs do not.
Console.WriteLine($"EXPUNGE: {await ImapAsync("INBOX", "EXPUNGE")}");
Console.WriteLine($"after EXPUNGE: {await FlagsInInboxAsync()}");
string uidFetch = await ImapAsync("INBOX", "UID FETCH 1:* FLAGS");
Console.WriteLine($"IMAP UID FETCH: {uidFetch.ReplaceLineEndings(" | ")}");
return 0;

// One IMAP request on a fresh connection: a URL to fetch, or a command (CURLOPT_CUSTOMREQUEST) on INBOX.
async Task<string> ImapAsync(string path, string? command = null)
{
    var request = new CurlRequest(HttpMethod.Get, imapUrl + path)
    {
        Authentication = annLogin,
        CustomRequest = command,
    };

    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string answer = await new StreamReader(body).ReadToEndAsync();
    return answer.Trim();
}

async Task<string> FlagsInInboxAsync()
{
    SurlMessagePage page = await server.Mail.ListMessagesAsync(Ann, "INBOX", 0, 100);
    IEnumerable<string> messageFlags = page.Messages
        .Select(message => $"UID {message.Uid} ({string.Join(" ", message.Flags)})");
    return string.Join("; ", messageFlags);
}
