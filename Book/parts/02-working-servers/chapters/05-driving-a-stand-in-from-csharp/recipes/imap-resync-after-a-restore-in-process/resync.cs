// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A fixture restores a snapshot of an in-process Surl server between tests. An IMAP client that
// caches messages by UID keeps the UIDVALIDITY it last saw; when the restore changes it, the client
// drops its cache and reads the mailbox again instead of trusting UIDs that now name other mail.
// Run: dotnet run resync.cs [-- <case>]
//   (no argument)  two tests with a restore between them; the client checks UIDVALIDITY
//   naive          the same two tests; the client ignores UIDVALIDITY and fetches only new UIDs
//   status         STATUS before and after a restore, and the store's own UidValidity
//   unchanged      a restore with nothing changed since the snapshot
//   reset          STATUS after ResetAsync instead of a restore
//   again          the same snapshot restored twice
//   past-end       a UID search that starts above the largest UID
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using System.Text.RegularExpressions;
using Curl.Api;
using Surl.Api;

string mode = args.Length > 0 ? args[0] : "resync";

// The fixture: IMAP on a free port, Ann's mailbox seeded with two messages, then a snapshot.
var options = new SurlServerOptions { ListenUrls = { "imap://127.0.0.1:0" } };
options.MailDomains.Add("example.com");
options.Mailboxes.Add("ann@example.com:annpass");
await using SurlServer server = await SurlServer.StartAsync(options);
await DeliverAsync("Welcome");
await DeliverAsync("Invoice 1042");
SurlSnapshot clean = await server.SnapshotAsync();

await using CurlClient curl = CurlClient.Create();
string imapUrl = $"{server.BoundUrl}";

switch (mode)
{
    case "status":
        await ShowStatusAcrossRestoreAsync();
        return 0;
    case "unchanged":
        await ShowRestoreWithNothingChangedAsync();
        return 0;
    case "again":
        await ShowRepeatedRestoresAsync();
        return 0;
    case "past-end":
        Console.WriteLine(await SendImapAsync("INBOX", "UID SEARCH UID 9:*"));
        return 0;
    case "reset":
        await ShowStatusAcrossResetAsync();
        return 0;
}

// The client's cache: the UIDVALIDITY it was filled under, and each message's Subject by UID.
long? cachedUidValidity = null;
var cachedSubjects = new SortedDictionary<long, string>();

// Test 1: the app's mail arrives; the client syncs.
await DeliverAsync("Reset your password");
await SyncAsync();
PrintCache("after test 1");

// Between tests the fixture restores the snapshot. Test 2: different mail arrives; the client syncs.
await server.RestoreAsync(clean);
await DeliverAsync("Your order has shipped");
await SyncAsync();
PrintCache("after test 2");

bool isUid3TheNewMessage = cachedSubjects.GetValueOrDefault(3) == "Subject: Your order has shipped";
return isUid3TheNewMessage ? 0 : 1;

// If UIDVALIDITY changed, drop the cache and read every UID; otherwise read only UIDs above the last.
async Task SyncAsync()
{
    long currentUidValidity = await ReadUidValidityAsync();
    bool shouldTrustCache = mode == "naive" || cachedUidValidity == currentUidValidity;
    if (!shouldTrustCache)
    {
        DropCache(currentUidValidity);
    }

    cachedUidValidity = currentUidValidity;
    long firstUidToFetch = cachedSubjects.Count == 0 ? 1 : cachedSubjects.Keys.Last() + 1;
    await FetchSubjectsFromAsync(firstUidToFetch);
}

void DropCache(long currentUidValidity)
{
    if (cachedUidValidity is not null)
    {
        Console.WriteLine($"UIDVALIDITY changed: {cachedUidValidity} to {currentUidValidity}; cache dropped");
    }

    cachedSubjects.Clear();
}

// A search for UIDs above the largest answers the largest, so only UIDs at or above the start are kept.
async Task FetchSubjectsFromAsync(long firstUid)
{
    string searchAnswer = await SendImapAsync("INBOX", $"UID SEARCH UID {firstUid}:*");
    IEnumerable<long> uidsToFetch = searchAnswer
        .Split(' ')
        .Skip(2)
        .Select(long.Parse)
        .Where(uid => uid >= firstUid);
    foreach (long uid in uidsToFetch)
    {
        cachedSubjects[uid] = await SendImapAsync($"INBOX;UID={uid};SECTION=HEADER.FIELDS%20(SUBJECT)", null);
    }
}

void PrintCache(string when)
{
    Console.WriteLine($"{when}:");
    foreach ((long uid, string subject) in cachedSubjects)
    {
        Console.WriteLine($"  UID {uid} {subject}");
    }
}

async Task ShowStatusAcrossRestoreAsync()
{
    Console.WriteLine($"before: {await SendImapAsync("", "STATUS INBOX (UIDVALIDITY UIDNEXT)")}");
    await DeliverAsync("Reset your password");
    await server.RestoreAsync(clean);
    Console.WriteLine($"after:  {await SendImapAsync("", "STATUS INBOX (UIDVALIDITY UIDNEXT)")}");

    IEnumerable<SurlMailboxInfo> mailboxes = await server.Mail.ListMailboxesAsync("ann@example.com");
    SurlMailboxInfo inbox = mailboxes.Single(mailbox => mailbox.Name == "INBOX");
    Console.WriteLine($"store:  UidValidity {inbox.UidValidity}");
}

async Task ShowRestoreWithNothingChangedAsync()
{
    string statusBefore = await SendImapAsync("", "STATUS INBOX (UIDVALIDITY)");
    await server.RestoreAsync(clean);
    string statusAfter = await SendImapAsync("", "STATUS INBOX (UIDVALIDITY)");
    Console.WriteLine(statusBefore == statusAfter ? "UIDVALIDITY kept" : "UIDVALIDITY changed");
}

async Task ShowRepeatedRestoresAsync()
{
    var uidValidities = new List<long> { await ReadUidValidityAsync() };
    for (int restore = 0; restore < 2; restore++)
    {
        await server.RestoreAsync(clean);
        uidValidities.Add(await ReadUidValidityAsync());
    }

    Console.WriteLine($"{uidValidities.Distinct().Count()} different UIDVALIDITY values");
}

async Task ShowStatusAcrossResetAsync()
{
    string statusBefore = await SendImapAsync("", "STATUS INBOX (UIDVALIDITY)");
    await server.ResetAsync();
    string statusAfter = await SendImapAsync("", "STATUS INBOX (UIDVALIDITY UIDNEXT MESSAGES)");

    bool isUidValidityKept = ParseUidValidity(statusBefore) == ParseUidValidity(statusAfter);
    string verdict = isUidValidityKept ? "UIDVALIDITY kept" : "UIDVALIDITY changed";
    string countsAfterReset = statusAfter[statusAfter.IndexOf("UIDNEXT")..^1];
    Console.WriteLine($"{verdict}, {countsAfterReset}");
}

async Task<long> ReadUidValidityAsync()
{
    string status = await SendImapAsync("", "STATUS INBOX (UIDVALIDITY)");
    return ParseUidValidity(status);
}

async Task DeliverAsync(string subject)
{
    byte[] message = Encoding.ASCII.GetBytes(
        $"From: shop@example.com\r\nTo: ann@example.com\r\nSubject: {subject}\r\n\r\nHello.\r\n");
    await server.Mail.DeliverAsync("ann@example.com", message);
}

// One IMAP request as Ann with Curl.Api: a fetch by URL, or a command of its own. Answers the first line.
async Task<string> SendImapAsync(string path, string? command)
{
    var request = new CurlRequest(HttpMethod.Get, imapUrl + path)
    {
        Authentication = new CurlAuthenticationOptions { UserName = "ann@example.com", Password = "annpass" },
        CustomRequest = command,
    };
    CurlResponse response = await curl.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string answer = await new StreamReader(body, Encoding.ASCII).ReadToEndAsync();
    return answer.Split("\r\n")[0];
}

static long ParseUidValidity(string statusLine)
{
    Match uidValidity = Regex.Match(statusLine, @"UIDVALIDITY (\d+)");
    return long.Parse(uidValidity.Groups[1].Value);
}
