// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An unread badge, checked two ways: the client's count over IMAP with Curl.Api, and the server's
// own count from Surl.Api, as a client reads messages and new mail comes in.
// Run: dotnet run unread-counts.cs [-- <case>]
//   (no argument)  three messages; counts after each read and after a fourth arrives
//   status         try to send IMAP STATUS through Curl.Api
//   no-folder      count a folder ann does not have
//   unknown-owner  ask the store about an account that does not exist
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

const string Owner = "ann@example.com";
string caseName = args.Length > 0 ? args[0] : "counts";

await using SurlServer server = await SurlServer.StartAsync(CreateImapServerOptions());
string imapUrl = $"{server.BoundUrls[0]}";

for (int orderNumber = 1; orderNumber <= 3; orderNumber++)
{
    await DeliverOrderAsync(orderNumber);
}

await using CurlClient client = CurlClient.Create();
var login = new CurlAuthenticationOptions { UserName = Owner, Password = "annpass" };

switch (caseName)
{
    case "status":
        TrySpellingStatusAsMethod();
        return 1;
    case "no-folder":
        return await CountUnseenInMissingFolderAsync();
    case "unknown-owner":
        return await ListMailboxesOfUnknownOwnerAsync();
}

await ReportCountsAsync("before");

// The client reads message 1 in full, which sets its \Seen flag.
await ReadImapAsync(client, "INBOX;UID=1");
await ReportCountsAsync("after reading UID 1");

// The client reads only message 2's Subject header: curl asks for BODY[...], so that is a read too.
string subjectHeader = await ReadImapAsync(client, "INBOX;UID=2;SECTION=HEADER.FIELDS%20(SUBJECT)");
Console.WriteLine($"UID 2 header: {subjectHeader}");
await ReportCountsAsync("after reading UID 2's header");

// The test reads message 3 from the store: ReadMessageAsync never sets \Seen.
SurlMailMessage peekedMessage = await server.Mail.ReadMessageAsync(Owner, "INBOX", 3);
Console.WriteLine($"ReadMessageAsync UID 3: {peekedMessage.Bytes.Length} bytes");
await ReportCountsAsync("after ReadMessageAsync UID 3");

// New mail raises both counts.
await DeliverOrderAsync(4);
await ReportCountsAsync("after a fourth delivery");
string allOnSameClient = await ReadImapAsync(client, "INBOX?ALL");
Console.WriteLine($"same client, ALL: {allOnSameClient}");

// A new client logs in and selects INBOX afresh, so it sees what came in since the first selected it.
await using (CurlClient freshClient = CurlClient.Create())
{
    string unseenOnFreshClient = await ReadImapAsync(freshClient, "INBOX?UNSEEN");
    Console.WriteLine($"new client, UNSEEN: {unseenOnFreshClient}");
}

return 0;

// IMAP on a free port, example.com, one mailbox.
static SurlServerOptions CreateImapServerOptions()
{
    var options = new SurlServerOptions { ListenUrls = { "imap://127.0.0.1:0" } };
    options.MailDomains.Add("example.com");
    options.Mailboxes.Add($"{Owner}:annpass");
    return options;
}

// An order put straight into ann's INBOX; DeliverAsync returns once it is stored.
async Task DeliverOrderAsync(int orderNumber)
{
    string order = $"From: shop@example.com\r\nTo: {Owner}\r\nSubject: Order {orderNumber} shipped\r\n\r\nOn its way.\r\n";
    await server.Mail.DeliverAsync(Owner, Encoding.ASCII.GetBytes(order));
}

// One IMAP request through Curl.Api; the body is the answer.
async Task<string> ReadImapAsync(CurlClient imapClient, string path)
{
    var request = new CurlRequest(HttpMethod.Get, imapUrl + path) { Authentication = login };
    CurlResponse response = await imapClient.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string answer = await new StreamReader(body).ReadToEndAsync();
    return answer.Trim();
}

// curl -X "STATUS INBOX (MESSAGES UNSEEN)" has no Curl.Api spelling: the method is one token.
void TrySpellingStatusAsMethod()
{
    try
    {
        _ = new CurlRequest(new HttpMethod("STATUS INBOX (MESSAGES UNSEEN)"), imapUrl) { Authentication = login };
    }
    catch (FormatException refused)
    {
        Console.WriteLine($"{refused.GetType().Name}: {refused.Message}");
    }
}

async Task<int> CountUnseenInMissingFolderAsync()
{
    try
    {
        await ReadImapAsync(client, "Archive?UNSEEN");
        return 0;
    }
    catch (CurlException failed)
    {
        Console.WriteLine($"Archive: curl error {(int)failed.Code}, {failed.Message}");
        return 1;
    }
}

async Task<int> ListMailboxesOfUnknownOwnerAsync()
{
    try
    {
        await server.Mail.ListMailboxesAsync("nobody@example.com");
        return 0;
    }
    catch (SurlNotFoundException missing)
    {
        Console.WriteLine($"{missing.GetType().Name}: {missing.Message}");
        return 1;
    }
}

async Task ReportCountsAsync(string moment)
{
    // The client's count: IMAP SEARCH UNSEEN, a query in the URL, answers "* SEARCH" and the numbers.
    string unseenOverImap = await ReadImapAsync(client, "INBOX?UNSEEN");
    string storeCount = await DescribeStoreCountAsync();
    Console.WriteLine($"{moment}: IMAP {unseenOverImap}; store {storeCount}");
}

// The server's count, read with no client and setting no flag.
async Task<string> DescribeStoreCountAsync()
{
    IReadOnlyList<SurlMailboxInfo> mailboxes = await server.Mail.ListMailboxesAsync(Owner);
    SurlMailboxInfo inbox = mailboxes.Single(mailbox => mailbox.Name == "INBOX");
    return $"{inbox.MessageCount} messages, {inbox.UnseenCount} unseen";
}
