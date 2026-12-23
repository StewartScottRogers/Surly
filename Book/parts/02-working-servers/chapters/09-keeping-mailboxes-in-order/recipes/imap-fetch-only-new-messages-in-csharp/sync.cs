// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of a sync client that fetches only new mail: it remembers the last UID it fetched, asks
// IMAP for the UIDs above it with UID SEARCH through Curl.Api, and fetches those. Mail is delivered
// between syncs, and Surl.Api's record shows which messages each sync fetched.
// Run: dotnet run sync.cs
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

const string Owner = "ann@example.com";

await using SurlServer server = await SurlServer.StartAsync(CreateRecordingImapServerOptions());
string imapUrl = $"{server.BoundUrls[0]}";
var login = new CurlAuthenticationOptions { UserName = Owner, Password = "annpass" };
long lastEndedSequence = 0;

await DeliverOrderAsync(1);
await DeliverOrderAsync(2);
long lastFetchedUid = await SyncAsync("sync 1", 0);

// Two more orders between syncs. The store lists what is above the last UID, as the test expects it.
await DeliverOrderAsync(3);
await DeliverOrderAsync(4);
SurlMessagePage newerMessages = await server.Mail.ListMessagesAsync(Owner, "INBOX", lastFetchedUid, 100);
string newerUids = string.Join(" ", newerMessages.Messages.Select(message => message.Uid));
Console.WriteLine($"store above UID {lastFetchedUid}: {newerUids}");
lastFetchedUid = await SyncAsync("sync 2", lastFetchedUid);
lastFetchedUid = await SyncAsync("sync 3", lastFetchedUid);

await CompareUidValidityWithStoreAsync();

// Another client deletes message 1; a fifth order arrives. UIDs are not reused; message numbers shift.
await ExpungeMessageOneFromAnotherClientAsync();
await DeliverOrderAsync(5);
lastFetchedUid = await SyncAsync("sync 4", lastFetchedUid);
await ShowExpungedUidIsGoneAsync();
return 0;

// IMAP on a free port, example.com, one mailbox; every exchange recorded.
static SurlServerOptions CreateRecordingImapServerOptions()
{
    var options = new SurlServerOptions { ListenUrls = { "imap://127.0.0.1:0" }, RecordExchanges = true };
    options.MailDomains.Add("example.com");
    options.Mailboxes.Add($"{Owner}:annpass");
    return options;
}

async Task DeliverOrderAsync(int orderNumber)
{
    string order = $"From: shop@example.com\r\nTo: {Owner}\r\nSubject: Order {orderNumber} shipped\r\n\r\nOn its way.\r\n";
    await server.Mail.DeliverAsync(Owner, Encoding.ASCII.GetBytes(order));
}

// One IMAP request; a custom command, when given, is sent as written in place of the method.
async Task<string> SendImapAsync(CurlClient client, string path, string? customCommand = null)
{
    var request = new CurlRequest(HttpMethod.Get, imapUrl + path) { Authentication = login, CustomRequest = customCommand };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string answer = await new StreamReader(body).ReadToEndAsync();
    return answer.Trim();
}

// The sync client: one connection per sync, so it selects INBOX afresh and sees what came since.
async Task<long> SyncAsync(string syncName, long lastUid)
{
    int exchangeCountBefore = server.Exchanges.Count;
    string searchAnswer;
    List<long> fetchedUids;
    await using (CurlClient client = CurlClient.Create())
    {
        searchAnswer = await SendImapAsync(client, "INBOX", $"UID SEARCH UID {lastUid + 1}:*");
        fetchedUids = await FetchUidsAboveAsync(client, searchAnswer, lastUid);
    }

    await WaitUntilEveryExchangeHasEndedAsync();
    string uidFetchesReceived = DescribeUidFetchesSince(exchangeCountBefore);

    long newLastUid = fetchedUids.Count > 0 ? fetchedUids.Max() : lastUid;
    string fetchedList = fetchedUids.Count > 0 ? string.Join(" ", fetchedUids) : "none";
    string receivedList = uidFetchesReceived.Length > 0 ? uidFetchesReceived : "no UID FETCH";
    Console.WriteLine($"{syncName} (after UID {lastUid}): {searchAnswer}; fetched {fetchedList}; last UID {newLastUid}");
    Console.WriteLine($"{syncName}, surl received: {receivedList}");
    return newLastUid;
}

// * is the largest UID in use, so the answer can hold one already fetched: keep only those above lastUid.
async Task<List<long>> FetchUidsAboveAsync(CurlClient client, string searchAnswer, long lastUid)
{
    IEnumerable<long> newUids = searchAnswer
        .Split(' ')
        .Skip(2)
        .Select(long.Parse)
        .Where(uid => uid > lastUid);
    var fetchedUids = new List<long>();
    foreach (long uid in newUids)
    {
        await SendImapAsync(client, $"INBOX;UID={uid}");
        fetchedUids.Add(uid);
    }

    return fetchedUids;
}

// The test reads the record only once surl has ended every exchange it started; each wait is at most 10 s.
async Task WaitUntilEveryExchangeHasEndedAsync()
{
    while (CountEvents(SurlEventKind.ExchangeEnded) < CountEvents(SurlEventKind.ExchangeStarted))
    {
        var nextEndedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded, AfterSequence = lastEndedSequence };
        SurlEvent ended = await server.WaitForEventAsync(nextEndedQuery, TimeSpan.FromSeconds(10));
        lastEndedSequence = ended.Sequence;
    }
}

int CountEvents(SurlEventKind kind) => server.FindEvents(new SurlEventQuery { Kind = kind }).Count;

// What the sync asked surl to fetch: every UID FETCH command it received since the sync began.
string DescribeUidFetchesSince(int exchangeIndex)
{
    IEnumerable<string> uidFetchCommands = server.Exchanges
        .Skip(exchangeIndex)
        .SelectMany(exchange => Encoding.ASCII.GetString(exchange.Received).Split("\r\n"))
        .Where(line => line.Contains(" UID FETCH "))
        .Select(WithoutTag);
    return string.Join(" | ", uidFetchCommands);
}

// UIDNEXT and UIDVALIDITY: STATUS through CustomRequest, and the store's own UidValidity.
async Task CompareUidValidityWithStoreAsync()
{
    await using CurlClient client = CurlClient.Create();
    string statusAnswer = await SendImapAsync(client, "", "STATUS INBOX (UIDNEXT UIDVALIDITY)");
    IReadOnlyList<SurlMailboxInfo> mailboxes = await server.Mail.ListMailboxesAsync(Owner);
    uint storeUidValidity = mailboxes.Single(mailbox => mailbox.Name == "INBOX").UidValidity;

    string uidNext = statusAnswer.Split(' ')[4];
    bool isSameUidValidity = statusAnswer.Contains($"UIDVALIDITY {storeUidValidity})");
    Console.WriteLine($"STATUS: UIDNEXT {uidNext}; UIDVALIDITY equals the store's: {isSameUidValidity}");
}

async Task ExpungeMessageOneFromAnotherClientAsync()
{
    await using CurlClient otherClient = CurlClient.Create();
    await SendImapAsync(otherClient, "INBOX", @"STORE 1 +FLAGS (\Deleted)");
    string expungeAnswer = await SendImapAsync(otherClient, "INBOX", "EXPUNGE");
    Console.WriteLine($"EXPUNGE: {expungeAnswer}");
}

async Task ShowExpungedUidIsGoneAsync()
{
    await using CurlClient client = CurlClient.Create();
    string searchAnswer = await SendImapAsync(client, "INBOX?UID%205:*");
    Console.WriteLine($"URL query INBOX?UID%205:*: {searchAnswer}");
    try
    {
        await SendImapAsync(client, "INBOX;UID=1");
    }
    catch (CurlException gone)
    {
        Console.WriteLine($"UID 1: CurlException {gone.Code} ({(int)gone.Code})");
    }
}

// An IMAP command line starts with its tag; the command is what follows the first space.
static string WithoutTag(string commandLine) => commandLine[(commandLine.IndexOf(' ') + 1)..];
