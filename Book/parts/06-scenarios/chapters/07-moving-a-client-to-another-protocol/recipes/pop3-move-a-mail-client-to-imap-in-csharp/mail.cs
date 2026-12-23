// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of moving a mail client from POP3 to IMAP: one in-process server serves one mailbox over both,
// the old client and the new one read it, and the store and the recorded logins are read back.
// Run: dotnet run mail.cs [-- ids|flags|password|delete|cutover]
//   (no argument) the first message over POP3 and over IMAP, compared, and the logins recorded
//   ids           the POP3 listing, the IMAP search and the POP3 unique IDs
//   flags         what each client's read does to the unseen count
//   password      a wrong password over both
//   delete        the old client deletes a message
//   cutover       a mailbox whose logins are limited to SMTP and IMAP
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

const string Ann = "ann@example.com";
const string RightPassword = "s3cret";
const string WrongPassword = "wrong";

string scenario = args.Length > 0 ? args[0] : "move";
bool isImapOnly = scenario == "cutover";

// The server: one mail store served over POP3 and IMAP, one mailbox, two orders in it.
var options = new SurlServerOptions
{
    ListenUrls = { "pop3://127.0.0.1:0", "imap://127.0.0.1:0" },
    RecordExchanges = true,
};
options.MailDomains.Add("example.com");
string mailbox = isImapOnly ? $"{Ann}:{RightPassword};protocols=smtp,imap" : $"{Ann}:{RightPassword}";
options.Mailboxes.Add(mailbox);
await using SurlServer server = await SurlServer.StartAsync(options);
string pop3Root = server.BoundUrls[0].ToString();
string imapRoot = server.BoundUrls[1].ToString();
foreach (int orderNumber in new[] { 1, 2 })
{
    string order = $"From: shop@example.com\r\nTo: {Ann}\r\nSubject: Order {orderNumber}\r\n\r\norder {orderNumber}\r\n";
    await server.Mail.DeliverAsync(Ann, Encoding.ASCII.GetBytes(order));
}

string firstMessageOverPop3 = $"{pop3Root}1";
string firstMessageOverImap = $"{imapRoot}INBOX;UID=1";
string imapSearchAll = $"{imapRoot}INBOX?ALL";
string imapSearchUnseen = $"{imapRoot}INBOX?UNSEEN";

switch (scenario)
{
    case "move":
        await CompareTheTwoCopiesAsync();
        break;
    case "ids":
        Console.Write(await ReadAsync(label: null, HttpMethod.Get, pop3Root));
        Console.Write(await ReadAsync(label: null, HttpMethod.Get, imapSearchAll));
        Console.Write(await ReadAsync(label: null, new HttpMethod("UIDL"), pop3Root));
        break;
    case "flags":
        await ReportInboxCountsAsync("at start");
        await ReadAsync(label: null, HttpMethod.Get, firstMessageOverImap);
        Console.Write($"IMAP search after an IMAP fetch of UID 1: {await ReadAsync(label: null, HttpMethod.Get, imapSearchUnseen)}");
        await ReadAsync(label: null, HttpMethod.Get, $"{pop3Root}2");
        Console.Write($"IMAP search after a POP3 retrieve of 2: {await ReadAsync(label: null, HttpMethod.Get, imapSearchUnseen)}");
        await ReportInboxCountsAsync("at the end");
        break;
    case "password":
        await ReadAsync("pop3", HttpMethod.Get, pop3Root, WrongPassword);
        await ReadAsync("imap", HttpMethod.Get, imapSearchAll, WrongPassword);
        break;
    case "delete":
        await ReadAsync(label: null, new HttpMethod("DELE"), firstMessageOverPop3);
        await ReportInboxCountsAsync("after a POP3 DELE 1");
        await ReadAsync("IMAP fetch of UID 1", HttpMethod.Get, firstMessageOverImap);
        break;
    case "cutover":
        await ReadAsync("pop3", HttpMethod.Get, pop3Root);
        Console.Write($"imap: {await ReadAsync(label: null, HttpMethod.Get, imapSearchAll)}");
        break;
}

return 0;

// The first message over each protocol, compared, then the logins the server accepted over each.
async Task CompareTheTwoCopiesAsync()
{
    string? pop3Copy = await ReadAsync("over pop3", HttpMethod.Get, firstMessageOverPop3);
    string? imapCopy = await ReadAsync("over imap", HttpMethod.Get, firstMessageOverImap);
    Console.WriteLine(pop3Copy == imapCopy ? "the two copies are identical" : "the copies DIFFER");

    foreach (string scheme in new[] { "pop3", "imap" })
    {
        int acceptedLogins = server
            .FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged })
            .Cast<LoginJudgedEvent>()
            .Where(login => login.Scheme == scheme)
            .Where(login => login.Account == Ann)
            .Count(login => login.IsAccepted);
        Console.WriteLine($"{scheme} logins recorded: {acceptedLogins}");
    }
}

// One request through a client of its own, disposed at the end: a CurlClient keeps its connection, and
// a POP3 delete is committed when the session ends. The body as text, or null with the refusal.
async Task<string?> ReadAsync(string? label, HttpMethod method, string url, string password = RightPassword)
{
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(method, url)
    {
        Authentication = new CurlAuthenticationOptions { UserName = Ann, Password = password },
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        string textWithLineFeeds = text.Replace("\r\n", "\n");
        if (label is not null)
        {
            Console.WriteLine($"{label}: {textWithLineFeeds.Length} characters");
        }

        return textWithLineFeeds;
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{label ?? "refused"}: {(int)failure.Code} {failure.Code}");
        return null;
    }
}

// The store's count for INBOX, read without a protocol.
async Task ReportInboxCountsAsync(string when)
{
    IReadOnlyList<SurlMailboxInfo> mailboxes = await server.Mail.ListMailboxesAsync(Ann);
    SurlMailboxInfo inbox = mailboxes.Single(candidate => candidate.Name == "INBOX");
    Console.WriteLine($"INBOX {when}: {inbox.MessageCount} messages, {inbox.UnseenCount} unseen");
}
