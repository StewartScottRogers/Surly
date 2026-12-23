// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A client's folder management through Curl.Api: RENAME and DELETE sent as IMAP commands, with the
// folder list checked in the server's own store.
// Run: dotnet run rename-folders.cs [-- <case>]
//   (no argument)  RENAME Old Archive, then LIST
//   keeps          the renamed folder's messages
//   gone           STATUS of the old name
//   delete         DELETE Drafts
//   no-rename      RENAME a folder that does not exist
//   no-delete      DELETE a folder that is already gone
//   onto           RENAME onto a name in use
//   delete-inbox   DELETE INBOX
//   rename-inbox   RENAME INBOX
//   delete-full    DELETE a folder that holds messages
//   path           RENAME to a name with a slash
//   parent         DELETE the implied parent of that path
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

const string Owner = "ann@example.com";
string caseName = args.Length > 0 ? args[0] : "rename";

await using SurlServer server = await SurlServer.StartAsync(CreateImapServerOptions());
string imapUrl = $"{server.BoundUrls[0]}";

await using CurlClient client = CurlClient.Create();
var login = new CurlAuthenticationOptions { UserName = Owner, Password = "annpass" };

// Three orders delivered into INBOX from the store; the first two are then moved into Old below.
for (int orderNumber = 1; orderNumber <= 3; orderNumber++)
{
    string order = $"From: shop@example.com\r\nTo: {Owner}\r\nSubject: Order {orderNumber} shipped\r\n\r\nOn its way.\r\n";
    await server.Mail.DeliverAsync(Owner, Encoding.ASCII.GetBytes(order));
}

// Curl.Api 0.2.0 has no IMAP APPEND, so the setup files orders 1 and 2 into Old with MOVE.
await SendCommandAsync("MOVE 1:2 Old", "INBOX");

switch (caseName)
{
    case "rename":
        await SendCommandAsync("RENAME Old Archive");
        Console.WriteLine(await ListFoldersOverImapAsync());
        break;

    case "keeps":
        await SendCommandAsync("RENAME Old Archive");
        Console.WriteLine($"folders: {await DescribeStoreFoldersAsync()}");
        break;

    case "gone":
        await SendCommandAsync("RENAME Old Archive");
        await ReportRefusalAsync("STATUS Old (MESSAGES)");
        Console.WriteLine($"folders: {await DescribeStoreFoldersAsync()}");
        break;

    case "delete":
        await SendCommandAsync("DELETE Drafts");
        Console.WriteLine($"folders: {await DescribeStoreFoldersAsync()}");
        break;

    case "no-rename":
        await ReportRefusalAsync("RENAME Nowhere Elsewhere");
        Console.WriteLine($"folders: {await DescribeStoreFoldersAsync()}");
        break;

    case "no-delete":
        await SendCommandAsync("DELETE Drafts");
        await ReportRefusalAsync("DELETE Drafts");
        Console.WriteLine($"folders: {await DescribeStoreFoldersAsync()}");
        break;

    case "onto":
        await ReportRefusalAsync("RENAME Keep Old");
        Console.WriteLine($"folders: {await DescribeStoreFoldersAsync()}");
        break;

    case "delete-inbox":
        await ReportRefusalAsync("DELETE INBOX");
        Console.WriteLine($"folders: {await DescribeStoreFoldersAsync()}");
        break;

    case "rename-inbox":
        await ReportRefusalAsync("RENAME INBOX Mail2025");
        Console.WriteLine($"folders: {await DescribeStoreFoldersAsync()}");
        Console.WriteLine($"STATUS INBOX: {await SendCommandAsync("STATUS INBOX (MESSAGES)")}");
        break;

    case "delete-full":
        Console.WriteLine($"before: {await DescribeStoreFoldersAsync()}");
        await ReportRefusalAsync("DELETE Old");
        Console.WriteLine($"after: {await DescribeStoreFoldersAsync()}");
        break;

    case "path":
        await SendCommandAsync("RENAME Keep Work/Notes");
        Console.WriteLine(await ListFoldersOverImapAsync());
        break;

    case "parent":
        await SendCommandAsync("RENAME Keep Work/Notes");
        await ReportRefusalAsync("DELETE Work");
        Console.WriteLine($"folders: {await DescribeStoreFoldersAsync()}");
        break;
}

return 0;

// IMAP on a free port, example.com, ann with the folders Old, Drafts and Keep.
static SurlServerOptions CreateImapServerOptions()
{
    var options = new SurlServerOptions { ListenUrls = { "imap://127.0.0.1:0" } };
    options.MailDomains.Add("example.com");
    options.Mailboxes.Add($"{Owner}:annpass;folders=Old,Drafts,Keep");
    return options;
}

// One IMAP command, sent as written: CustomRequest takes the place of the method. A URL with no
// folder sends it straight after the login; with one, that folder is selected first. The body is the
// server's untagged answer.
async Task<string> SendCommandAsync(string command, string folder = "")
{
    var request = new CurlRequest(HttpMethod.Get, imapUrl + folder) { Authentication = login, CustomRequest = command };
    return await ReadAnswerAsync(request);
}

// A plain GET of the root URL is a LIST.
async Task<string> ListFoldersOverImapAsync()
{
    var request = new CurlRequest(HttpMethod.Get, imapUrl) { Authentication = login };
    return await ReadAnswerAsync(request);
}

async Task<string> ReadAnswerAsync(CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string answer = await new StreamReader(body).ReadToEndAsync();
    return answer.Trim();
}

// The server's own view: each folder and how many messages it holds, read with no client.
async Task<string> DescribeStoreFoldersAsync()
{
    IReadOnlyList<SurlMailboxInfo> mailboxes = await server.Mail.ListMailboxesAsync(Owner);
    IEnumerable<string> folderCounts = mailboxes.Select(mailbox => $"{mailbox.Name} {mailbox.MessageCount}");
    return string.Join(", ", folderCounts);
}

// A refusal is a CurlException; Code is curl's exit code.
async Task ReportRefusalAsync(string command)
{
    try
    {
        await SendCommandAsync(command);
        Console.WriteLine($"{command}: accepted");
    }
    catch (CurlException failed)
    {
        Console.WriteLine($"{command}: curl error {(int)failed.Code}, {failed.Message}");
    }
}
