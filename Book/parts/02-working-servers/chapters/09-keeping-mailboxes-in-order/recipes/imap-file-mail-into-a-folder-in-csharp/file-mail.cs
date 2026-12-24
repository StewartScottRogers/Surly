// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A mail rule's filing steps, sent as IMAP commands through Curl.Api and checked in the server's store:
// CREATE a folder, COPY or MOVE a message into it, mark the original deleted and EXPUNGE it.
// Run: dotnet run file-mail.cs [-- <case>]
//   (no argument)  create, copy, mark deleted, expunge
//   exists         CREATE a folder that exists
//   no-folder      COPY into a folder that does not exist
//   no-message     COPY a message number the folder does not have
//   keeps          COPY alone
//   flags          COPY a flagged message
//   deleted        mark a message deleted, no EXPUNGE
//   expunge        EXPUNGE it
//   move           MOVE
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

const string Owner = "ann@example.com";
string caseName = args.Length > 0 ? args[0] : "file";

await using SurlServer server = await SurlServer.StartAsync(CreateImapServerOptions());
string imapUrl = $"{server.BoundUrls[0]}";

// DeliverAsync returns once each order is stored, so no command below waits for mail.
for (int orderNumber = 1; orderNumber <= 3; orderNumber++)
{
    string order = $"From: shop@example.com\r\nTo: {Owner}\r\nSubject: Order {orderNumber} shipped\r\n\r\nOn its way.\r\n";
    await server.Mail.DeliverAsync(Owner, Encoding.ASCII.GetBytes(order));
}

await using CurlClient client = CurlClient.Create();
var login = new CurlAuthenticationOptions { UserName = Owner, Password = "annpass" };

switch (caseName)
{
    case "exists":
        await SendCommandAsync("", "CREATE Archive");
        await ReportRefusalAsync("", "CREATE Archive");
        Console.WriteLine($"folders: {await DescribeFolderCountsAsync()}");
        return 0;

    case "no-folder":
        await ReportRefusalAsync("INBOX", "COPY 1 Nowhere");
        Console.WriteLine($"folders: {await DescribeFolderCountsAsync()}");
        return 0;

    case "no-message":
        await SendCommandAsync("", "CREATE Archive");
        await ReportRefusalAsync("INBOX", "COPY 9 Archive");
        Console.WriteLine($"folders: {await DescribeFolderCountsAsync()}");
        return 0;
}

await SendCommandAsync("", "CREATE Archive");

switch (caseName)
{
    case "keeps":
        await SendCommandAsync("INBOX", "COPY 2 Archive");
        Console.WriteLine($"after COPY 2: {await DescribeFolderCountsAsync()}");
        return 0;

    case "flags":
        await SendCommandAsync("INBOX", @"STORE 2 +FLAGS (\Flagged)");
        await SendCommandAsync("INBOX", "COPY 2 Archive");
        Console.WriteLine($"FLAGGED in Archive: {await SearchAsync("Archive", "FLAGGED")}");
        Console.WriteLine($"FLAGGED in INBOX: {await SearchAsync("INBOX", "FLAGGED")}");
        return 0;

    case "move":
        Console.WriteLine($"before: {await DescribeFolderCountsAsync()}");
        await SendCommandAsync("INBOX", "MOVE 1 Archive");
        Console.WriteLine($"after MOVE 1: {await DescribeFolderCountsAsync()}");
        Console.WriteLine($"Archive UIDs: {await DescribeUidsInAsync("Archive")}");
        return 0;
}

// The filing itself: copy order 1, mark the original deleted, expunge it.
await SendCommandAsync("INBOX", "COPY 1 Archive");
Console.WriteLine($"copied: {await DescribeFolderCountsAsync()}");
Console.WriteLine($"STORE: {await SendCommandAsync("INBOX", @"STORE 1 +FLAGS (\Deleted)")}");

if (caseName == "deleted")
{
    await ReportMarkedButNotExpungedAsync();
    return 0;
}

Console.WriteLine($"EXPUNGE: {await SendCommandAsync("INBOX", "EXPUNGE")}");
Console.WriteLine($"filed: {await DescribeFolderCountsAsync()}");
if (caseName == "expunge")
{
    Console.WriteLine($"STATUS: {await SendCommandAsync("", "STATUS INBOX (MESSAGES UIDNEXT)")}");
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

// One IMAP command: CustomRequest is sent as written, spaces and all, in place of the method.
// The folder in the URL is selected first; the body is the server's untagged answer.
async Task<string> SendCommandAsync(string folder, string command)
{
    var request = new CurlRequest(HttpMethod.Get, imapUrl + folder) { Authentication = login, CustomRequest = command };
    return await ReadAnswerAsync(request);
}

// A plain GET with a query is a SEARCH.
async Task<string> SearchAsync(string folder, string criteria)
{
    var request = new CurlRequest(HttpMethod.Get, imapUrl + folder + "?" + criteria) { Authentication = login };
    return await ReadAnswerAsync(request);
}

async Task<string> ReadAnswerAsync(CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string answer = await new StreamReader(body).ReadToEndAsync();
    return answer.Trim();
}

// The server's own view: how many messages each folder holds, read with no client.
async Task<string> DescribeFolderCountsAsync()
{
    IReadOnlyList<SurlMailboxInfo> mailboxes = await server.Mail.ListMailboxesAsync(Owner);
    IEnumerable<string> folderCounts = mailboxes.Select(mailbox => $"{mailbox.Name} {mailbox.MessageCount}");
    return string.Join(", ", folderCounts);
}

async Task<string> DescribeUidsInAsync(string folder)
{
    SurlMessagePage page = await server.Mail.ListMessagesAsync(Owner, folder);
    return string.Join(" ", page.Messages.Select(message => message.Uid));
}

// A refusal is a CurlException; Code is curl's exit code.
async Task ReportRefusalAsync(string folder, string command)
{
    try
    {
        await SendCommandAsync(folder, command);
        Console.WriteLine("accepted");
    }
    catch (CurlException failed)
    {
        Console.WriteLine($"curl error {(int)failed.Code}, {failed.Message}");
    }
}

async Task ReportMarkedButNotExpungedAsync()
{
    SurlMessagePage inbox = await server.Mail.ListMessagesAsync(Owner, "INBOX");
    Console.WriteLine($"DELETED in INBOX: {await SearchAsync("INBOX", "DELETED")}");
    SurlMessageSummary firstOrder = inbox.Messages.First(message => message.Uid == 1);
    Console.WriteLine($"store flags of UID 1: {string.Join(" ", firstOrder.Flags)}");
    Console.WriteLine($"marked: {await DescribeFolderCountsAsync()}");
}
