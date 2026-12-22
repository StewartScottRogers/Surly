// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Seeds ten messages into a mailbox with Surl.Api before the client connects, lets the client
// read one over IMAP and delete one over POP3 with Curl.Api, and checks what it marked.
// Run: dotnet run seed-mailbox.cs [-- <address>]
//   (no argument)  seed ann@example.com and run the client (the default)
//   <address>      seed another address instead, such as bob@example.com
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Text;
using Curl.Api;
using Surl.Api;

string recipient = args.Length > 0 ? args[0] : "ann@example.com";

// The server: SMTP, IMAP and POP3 over one mail store, with one mailbox.
var options = new SurlServerOptions
{
    ListenUrls = { "smtp://127.0.0.1:0", "imap://127.0.0.1:0", "pop3://127.0.0.1:0" },
};
options.MailDomains.Add("example.com");
options.Mailboxes.Add("ann@example.com:secret");
await using SurlServer server = await SurlServer.StartAsync(options);

bool wasTheSeedAccepted = await SeedTenMessagesAsync();
if (!wasTheSeedAccepted)
{
    return 1;
}

SurlMailboxInfo inbox = await InboxAsync();
Console.WriteLine($"seeded: {inbox.MessageCount} messages, {inbox.UnseenCount} unseen");

await RunTheClientAsync();

int messagesBeforeTheDelete = inbox.MessageCount;
inbox = await WaitForTheCountToDropAsync(messagesBeforeTheDelete);
Console.WriteLine($"after: {inbox.MessageCount} messages, {inbox.UnseenCount} unseen");

SurlMessagePage inboxPage = await server.Mail.ListMessagesAsync("ann@example.com", "INBOX");
IReadOnlyList<SurlMessageSummary> messagesLeft = inboxPage.Messages;
IEnumerable<uint> seenUids = messagesLeft
    .Where(summary => summary.Flags.Contains(@"\Seen"))
    .Select(summary => summary.Uid);
IEnumerable<uint> leftUids = messagesLeft.Select(summary => summary.Uid);
Console.WriteLine($"seen: UID {string.Join(" ", seenUids)}");
Console.WriteLine($"left: UID {string.Join(" ", leftUids)}");
return 0;

// The seed: ten messages, delivered as SMTP would deliver them, before any client connects.
async Task<bool> SeedTenMessagesAsync()
{
    try
    {
        for (int orderNumber = 1; orderNumber <= 10; orderNumber++)
        {
            string order = $"From: shop@example.com\r\nTo: ann@example.com\r\nSubject: Order {orderNumber:00}\r\n\r\nOrder {orderNumber:00} is ready.\r\n";
            await server.Mail.DeliverAsync(recipient, Encoding.UTF8.GetBytes(order));
        }
    }
    catch (SurlSeedRefusedException refused)
    {
        Console.WriteLine($"seed refused: {refused.Store} {refused.Refusal}");
        return false;
    }

    return true;
}

// The client under test: it reads UID 3 over IMAP and deletes message 1 over POP3, then closes.
async Task RunTheClientAsync()
{
    var ann = new CurlAuthenticationOptions { UserName = "ann@example.com", Password = "secret" };
    await using CurlClient client = CurlClient.Create();

    var readUid3 = new CurlRequest(HttpMethod.Get, $"{server.BoundUrls[1]}INBOX;UID=3") { Authentication = ann };
    CurlResponse read = await client.SendAsync(readUid3, CancellationToken.None);
    string message = await ReadBodyAsync(read);
    string subjectLine = message.Split("\r\n").First(line => line.StartsWith("Subject:"));
    Console.WriteLine($"the client read: {subjectLine}");

    var deleteMessage1 = new CurlRequest(new HttpMethod("DELE"), $"{server.BoundUrls[2]}1") { Authentication = ann };
    CurlResponse deleted = await client.SendAsync(deleteMessage1, CancellationToken.None);
    await deleted.Body.DisposeAsync();
    Console.WriteLine("the client sent DELE 1");

    SurlMailboxInfo inboxBeforeClose = await InboxAsync();
    Console.WriteLine($"before the client closed: {inboxBeforeClose.MessageCount} messages");
}

static async Task<string> ReadBodyAsync(CurlResponse response)
{
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
}

// After: the store as the client left it, read from the server's side. The server commits the DELE
// when it sees the POP3 session end, a moment after the client closes, so the test reads again until
// the count drops, for at most 10 s.
async Task<SurlMailboxInfo> WaitForTheCountToDropAsync(int messagesBefore)
{
    SurlMailboxInfo currentInbox = await InboxAsync();
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (currentInbox.MessageCount >= messagesBefore && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        currentInbox = await InboxAsync();
    }

    return currentInbox;
}

async Task<SurlMailboxInfo> InboxAsync()
{
    IReadOnlyList<SurlMailboxInfo> mailboxes = await server.Mail.ListMailboxesAsync("ann@example.com");
    return mailboxes.Single(mailbox => mailbox.Name == "INBOX");
}
