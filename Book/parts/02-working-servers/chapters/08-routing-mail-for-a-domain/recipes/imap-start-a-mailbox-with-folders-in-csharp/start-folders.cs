// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Test mailboxes that start with the folders a client expects: Surl.Api creates them at start from
// folders=, and the test lists them over IMAP with Curl.Api and from the store.
// Run: dotnet run start-folders.cs [-- <case>]
//   (no argument)  ann with Sent, Drafts and Archive; carol with none; dave and erin with odd names; a reset
//   twice          a folders= list that names Sent twice
//   empty          folders= with nothing after it
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "folders";

SurlServerOptions options = BuildServerOptions(scenario);
SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refused)
{
    Console.WriteLine($"refused at start: {refused.ExitCode}, {refused.Lines[0]}");
    return 1;
}

await using (server)
{
    string imapUrl = $"{server.BoundUrls[0]}";
    await using CurlClient client = CurlClient.Create();

    Console.WriteLine($"ann over IMAP: {await ListFolderNamesAsync(client, imapUrl, "ann@example.com", "annpass")}");
    Console.WriteLine($"ann in the store: {await DescribeStoredFoldersAsync(server, "ann@example.com")}");
    Console.WriteLine($"carol over IMAP: {await ListFolderNamesAsync(client, imapUrl, "carol@example.com", "carolpass")}");

    // A start folder is a real folder: it can be selected and searched, and holds nothing.
    string[] searchResult = await ReadImapLinesAsync(client, imapUrl + "Sent?ALL", "ann@example.com", "annpass");
    Console.WriteLine($"ann SEARCH ALL in Sent: {string.Join(" ", searchResult)}");

    // Names: a space is kept and quoted, a slash nests, and the parent is implied; %2C is a comma.
    foreach (string line in await ReadImapLinesAsync(client, imapUrl, "dave@example.com", "davepass"))
    {
        Console.WriteLine($"dave: {line}");
    }

    Console.WriteLine($"erin in the store: {await DescribeStoredFoldersAsync(server, "erin@example.com")}");

    // A reset empties every mailbox between tests and keeps the folders.
    await server.Mail.DeliverAsync("ann@example.com", "Subject: Hello\r\n\r\nHello.\r\n"u8.ToArray());
    Console.WriteLine($"after a delivery: {await DescribeStoredFoldersAsync(server, "ann@example.com")}");
    await server.ResetAsync();
    Console.WriteLine($"after ResetAsync: {await DescribeStoredFoldersAsync(server, "ann@example.com")}");
}

return 0;

// IMAP on a free port, example.com; ann's mailbox starts with three folders, carol's with none,
// dave's with a nested name and one with a space, erin's with a comma written %2C.
static SurlServerOptions BuildServerOptions(string scenario)
{
    string annMailbox = scenario switch
    {
        "twice" => "ann@example.com:annpass;folders=Sent,Sent",
        "empty" => "ann@example.com:annpass;folders=",
        _ => "ann@example.com:annpass;folders=Sent,Drafts,Archive",
    };
    var options = new SurlServerOptions { ListenUrls = { "imap://127.0.0.1:0" } };
    options.MailDomains.Add("example.com");
    options.Mailboxes.Add(annMailbox);
    options.Mailboxes.Add("carol@example.com:carolpass");
    options.Mailboxes.Add("dave@example.com:davepass;folders=Sent Items,Archive/2026");
    options.Mailboxes.Add("erin@example.com:erinpass;folders=Paid%2CUnpaid");
    return options;
}

// One IMAP request through Curl.Api; the body is the answer, one line per entry.
static async Task<string[]> ReadImapLinesAsync(CurlClient client, string url, string userName, string password)
{
    var request = new CurlRequest(HttpMethod.Get, url)
    {
        Authentication = new CurlAuthenticationOptions { UserName = userName, Password = password },
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string answer = await new StreamReader(body, Encoding.ASCII).ReadToEndAsync();
    return answer.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
}

// The client's view: an IMAP URL with no folder lists them, one "* LIST" line each, name last.
static async Task<string> ListFolderNamesAsync(CurlClient client, string imapUrl, string userName, string password)
{
    string[] listing = await ReadImapLinesAsync(client, imapUrl, userName, password);
    IEnumerable<string> folderNames = listing.Select(line => line.Split(" \"/\" ")[1]);
    return string.Join(", ", folderNames);
}

// The server's view, with no client: each folder and how many messages it holds.
static async Task<string> DescribeStoredFoldersAsync(SurlServer server, string owner)
{
    IReadOnlyList<SurlMailboxInfo> folders = await server.Mail.ListMailboxesAsync(owner);
    IEnumerable<string> foldersWithCounts = folders.Select(folder => $"{folder.Name} ({folder.MessageCount})");
    return string.Join(", ", foldersWithCounts);
}
