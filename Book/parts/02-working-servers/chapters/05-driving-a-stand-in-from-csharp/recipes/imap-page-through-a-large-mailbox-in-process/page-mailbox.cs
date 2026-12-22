// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test checks a mailbox holding hundreds of messages by walking it a page at a time with
// ListMessagesAsync: each page starts after the last UID seen, and HasMore says when to stop.
// Run: dotnet run page-mailbox.cs [-- <case>]
//   (no argument)  250 messages, pages of 100
//   exact          200 messages, pages of 100
//   arrives        250 messages; one more is delivered after the first page
//   deleted        250 messages; UID 10, already seen, is deleted over IMAP after the first page
//   limit          a page of 1001
//   limit-zero     a page of 0
//   empty          a mailbox with no messages
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Text;
using Curl.Api;
using Surl.Api;

string mode = args.Length > 0 ? args[0] : "walk";

// IMAP on a free port for example.com, with Ann's mailbox.
var options = new SurlServerOptions { ListenUrls = { "imap://127.0.0.1:0" } };
options.MailDomains.Add("example.com");
options.Mailboxes.Add("ann@example.com:annpass");
await using SurlServer server = await SurlServer.StartAsync(options);

// The mailbox under test: one order notice per message, seeded straight into the store.
int messageCount = mode switch
{
    "exact" => 200,
    "empty" => 0,
    _ => 250,
};
for (int orderNumber = 1; orderNumber <= messageCount; orderNumber++)
{
    await DeliverOrderNoticeAsync(orderNumber);
}

if (mode is "limit" or "limit-zero")
{
    int limit = mode == "limit" ? 1001 : 0;
    await TryPageLimitAsync(limit);
    return 0;
}

// The walk: each page asks for the messages after the last UID seen, at most 100 of them.
var seenUids = new List<uint>();
long afterUid = 0;
int pageCount = 0;
bool hasMore = true;
while (hasMore)
{
    SurlMessagePage page = await ListInboxPageAsync(afterUid, 100);
    bool hasNoMessages = page.Messages.Count == 0;
    if (hasNoMessages)
    {
        break; // An empty page has no first or last UID to read.
    }

    pageCount++;
    Console.WriteLine($"page {pageCount}: {page.Messages.Count} messages, UIDs {page.Messages[0].Uid} to {page.Messages[^1].Uid}, HasMore {page.HasMore}");
    seenUids.AddRange(page.Messages.Select(message => message.Uid));

    hasMore = page.HasMore;
    afterUid = page.Messages[^1].Uid;
    bool isAfterFirstPageWithMoreToCome = hasMore && pageCount == 1;
    if (isAfterFirstPageWithMoreToCome)
    {
        await ChangeMailboxBetweenPagesAsync();
    }
}

bool isEachSeenOnce = seenUids.Distinct().Count() == seenUids.Count;
bool isInUidOrder = seenUids.SequenceEqual(seenUids.Order());
string verdict = isEachSeenOnce && isInUidOrder ? "each once, in UID order" : "with repeats or out of order";
Console.WriteLine($"{seenUids.Count} messages, {verdict}");

if (mode == "deleted")
{
    await PrintUidAtPosition101Async();
}
else if (seenUids.Count > 0)
{
    await PrintSubjectOfAsync(seenUids[^1]);
}

return 0;

async Task<SurlMessagePage> ListInboxPageAsync(long afterUid, int limit)
{
    return await server.Mail.ListMessagesAsync("ann@example.com", "INBOX", afterUid, limit, CancellationToken.None);
}

async Task TryPageLimitAsync(int limit)
{
    try
    {
        await ListInboxPageAsync(0, limit);
    }
    catch (SurlReadRefusedException refused)
    {
        Console.WriteLine($"{refused.GetType().Name}: {refused.Message}");
    }
}

// Mail arrives, or Ann's mail client deletes a message already seen, while the walk is under way.
async Task ChangeMailboxBetweenPagesAsync()
{
    if (mode == "arrives")
    {
        await DeliverOrderNoticeAsync(messageCount + 1);
    }
    else if (mode == "deleted")
    {
        await DeleteOverImapAsync(10);
    }
}

// Counting by position instead: the 101st message is no longer UID 101.
async Task PrintUidAtPosition101Async()
{
    SurlMessagePage everyMessage = await ListInboxPageAsync(0, 1000);
    Console.WriteLine($"by position, the 101st message is now UID {everyMessage.Messages[100].Uid}");
}

// The last message seen, read back from the store.
async Task PrintSubjectOfAsync(uint uid)
{
    SurlMailMessage message = await server.Mail.ReadMessageAsync("ann@example.com", "INBOX", uid, CancellationToken.None);
    string subjectLine = Encoding.ASCII.GetString(message.Bytes.Span)
        .Split("\r\n")
        .First(line => line.StartsWith("Subject: "));
    Console.WriteLine(subjectLine);
}

async Task DeliverOrderNoticeAsync(int orderNumber)
{
    byte[] notice = Encoding.ASCII.GetBytes(
        $"From: shop@example.com\r\nTo: ann@example.com\r\nSubject: Order {orderNumber} shipped\r\n\r\nOrder {orderNumber} left the warehouse.\r\n");
    await server.Mail.DeliverAsync("ann@example.com", notice, CancellationToken.None);
}

// Ann's mail client deletes a message by UID over IMAP: flag it \Deleted, then expunge.
async Task DeleteOverImapAsync(uint uid)
{
    await using CurlClient client = CurlClient.Create();
    var annLogin = new CurlAuthenticationOptions { UserName = "ann@example.com", Password = "annpass" };
    foreach (string command in new[] { $"UID STORE {uid} +FLAGS (\\Deleted)", "EXPUNGE" })
    {
        var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}INBOX")
        {
            Authentication = annLogin,
            CustomRequest = command,
        };
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await response.Body.DisposeAsync();
    }
}
