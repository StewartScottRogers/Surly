// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Searching a mailbox by sender and date through Curl.Api: a query on an IMAP URL is a SEARCH.
// Run: dotnet run search.cs [-- <case>]
//   (no argument)  FROM shop and SENTSINCE 01-Jun-2026, then fetch the matches by UID
//   substring      FROM in two letter cases
//   name           FROM with a display name
//   since          SINCE a date in the past
//   future         SINCE a date in the future
//   sent           SENTSINCE and SENTBEFORE
//   combine        several criteria in one search
//   or             OR
//   nothing        a search that matches nothing
//   bad-date       a date in the wrong format
//   renumber       the same search after an expunge
//   uid            UID SEARCH, then a fetch of its first UID
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

const string Owner = "ann@example.com";
string caseName = args.Length > 0 ? args[0] : "solution";

await using SurlServer server = await SurlServer.StartAsync(CreateImapServerOptions());
string imapUrl = $"{server.BoundUrls[0]}";

// Four messages with a From and a Date header, put in with DeliverAsync, which returns once each is stored.
string[] messagesWithoutRecipient =
[
    "From: shop@example.com\r\nDate: Mon, 02 Mar 2026 10:00:00 +0000\r\nSubject: Order 1\r\n\r\nFirst.\r\n",
    "From: bank@example.org\r\nDate: Wed, 15 Apr 2026 10:00:00 +0000\r\nSubject: Statement\r\n\r\nYour statement.\r\n",
    "From: shop@example.com\r\nDate: Fri, 10 Jul 2026 10:00:00 +0000\r\nSubject: Order 2\r\n\r\nSecond.\r\n",
    "From: Shop Team <shop@example.com>\r\nDate: Tue, 03 Nov 2026 10:00:00 +0000\r\nSubject: Order 3\r\n\r\nThird.\r\n",
];
foreach (string message in messagesWithoutRecipient)
{
    string addressedMessage = $"To: {Owner}\r\n" + message;
    await server.Mail.DeliverAsync(Owner, Encoding.ASCII.GetBytes(addressedMessage));
}

await using CurlClient client = CurlClient.Create();
var login = new CurlAuthenticationOptions { UserName = Owner, Password = "annpass" };

switch (caseName)
{
    case "solution":
        Console.WriteLine($"search: {await SearchAsync("FROM shop SENTSINCE 01-Jun-2026")}");
        Console.WriteLine($"UID 3: {await ReadSenderAndSubjectAsync(3)}");
        Console.WriteLine($"UID 4: {await ReadSenderAndSubjectAsync(4)}");
        break;

    case "substring":
        Console.WriteLine($"shop: {await SearchAsync("FROM shop")}");
        Console.WriteLine($"SHOP: {await SearchAsync("FROM SHOP")}");
        break;

    case "name":
        Console.WriteLine(await SearchAsync("FROM \"Shop Team\""));
        break;

    case "since":
        Console.WriteLine(await SearchAsync("SINCE 01-Jan-2020"));
        break;

    case "future":
        Console.WriteLine(await SearchAsync("SINCE 01-Jan-2099"));
        break;

    case "sent":
        Console.WriteLine($"SENTSINCE: {await SearchAsync("SENTSINCE 01-Jul-2026")}");
        Console.WriteLine($"SENTBEFORE: {await SearchAsync("SENTBEFORE 01-Jul-2026")}");
        break;

    case "combine":
        Console.WriteLine(await SearchAsync("FROM shop SENTSINCE 01-Jun-2026 SENTBEFORE 01-Oct-2026"));
        break;

    case "or":
        Console.WriteLine(await SearchAsync("OR FROM bank FROM Team"));
        break;

    case "nothing":
        Console.WriteLine(await SearchAsync("SINCE 01-Jan-2020 FROM nobody"));
        break;

    case "bad-date":
        await ReportBadDateRefusalAsync();
        break;

    case "renumber":
        Console.WriteLine($"before: {await SearchAsync("FROM shop")}");
        await ExpungeMessageOneAsync();
        Console.WriteLine($"after expunging 1: {await SearchAsync("FROM shop")}");
        break;

    case "uid":
        await ExpungeMessageOneAsync();
        Console.WriteLine($"UID SEARCH: {await SendImapAsync("INBOX", "UID SEARCH FROM shop")}");
        Console.WriteLine($"UID 3: {await SendImapAsync("INBOX;UID=3;SECTION=HEADER.FIELDS%20(SUBJECT)")}");
        break;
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

// One IMAP request through Curl.Api; the body is the answer. A path with ? is a SEARCH, with ;UID= a FETCH.
async Task<string> SendImapAsync(string path, string? customCommand = null)
{
    var request = new CurlRequest(HttpMethod.Get, imapUrl + path) { Authentication = login, CustomRequest = customCommand };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string answer = await new StreamReader(body).ReadToEndAsync();
    return answer.Trim();
}

// A search is the query of the folder's URL; %20 is a space.
async Task<string> SearchAsync(string criteria)
{
    string query = criteria.Replace(" ", "%20");
    return await SendImapAsync("INBOX?" + query);
}

// The From and Subject headers of one message by UID, on one line.
async Task<string> ReadSenderAndSubjectAsync(int uid)
{
    string headers = await SendImapAsync($"INBOX;UID={uid};SECTION=HEADER.FIELDS%20(FROM%20SUBJECT)");
    return headers.Replace("\r\n", " | ");
}

async Task ExpungeMessageOneAsync()
{
    await SendImapAsync("INBOX", @"STORE 1 +FLAGS (\Deleted)");
    await SendImapAsync("INBOX", "EXPUNGE");
}

async Task ReportBadDateRefusalAsync()
{
    try
    {
        await SearchAsync("SENTSINCE 2026-11-03");
    }
    catch (CurlException failed)
    {
        // Code is curl's exit code; the exception does not carry the server's BAD line.
        Console.WriteLine($"curl error {(int)failed.Code}, {failed.Message}");
    }
}
