// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Seeds an in-process Surl.Api server once, takes a snapshot, and restores it before every test, so
// each test starts from the seeded data whatever ran before it. A small runner stands in for the
// test framework.
// Run: dotnet run restore-before-each.cs [-- <case>]
//   (no argument)  seed, snapshot, then three tests in order, each after a restore
//   reverse        the same tests in the opposite order
//   none           nothing between tests
//   reset          ResetAsync before each test instead of RestoreAsync
//   strict         without AllowPlaintextAuthentication
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "in-order";

// One server: HTTP and FTP over one content store, SMTP into one mail store.
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0", "ftp://127.0.0.1:0", "smtp://127.0.0.1:0" },
    AllowUploads = true,
    AllowPlaintextAuthentication = scenario != "strict",
};
options.Accounts.Add(new SurlAccount("app", "apppass"));
options.MailDomains.Add("example.com");
options.Mailboxes.Add("ann@example.com:annpass");
await using SurlServer server = await SurlServer.StartAsync(options);
string httpUrl = $"{server.BoundUrls[0]}";
string ftpUrl = $"{server.BoundUrls[1]}";
string smtpUrl = $"{server.BoundUrls[2]}";

await SeedCatalogAndInboxAsync();
SurlSnapshot seeded = await server.SnapshotAsync();
Console.WriteLine($"seeded and snapshot taken: {seeded.ByteCount} bytes");

// The tests: each changes the server through a client, then checks the catalog and ann's inbox.
await using CurlClient client = CurlClient.Create();
var login = new CurlAuthenticationOptions { UserName = "app", Password = "apppass" };
(string Name, Func<Task> Run)[] tests =
[
    ("Price_change_rewrites_one_item", PriceChangeRewritesOneItemAsync),
    ("Order_mail_adds_one_message", OrderMailAddsOneMessageAsync),
    ("Ftp_reader_sees_the_seeded_price", FtpReaderSeesTheSeededPriceAsync),
];
if (scenario == "reverse")
{
    Array.Reverse(tests);
}

int failedTests = 0;
foreach ((string name, Func<Task> run) in tests)
{
    await PrepareForTheNextTestAsync();
    bool hasPassed = await RunTestAsync(name, run);
    if (!hasPassed)
    {
        failedTests++;
    }
}

return failedTests == 0 ? 0 : 1;

// Once, before the first test: seed a catalog of 100 items and ann's three earlier mails.
async Task SeedCatalogAndInboxAsync()
{
    for (int itemNumber = 1; itemNumber <= 100; itemNumber++)
    {
        byte[] item = Encoding.UTF8.GetBytes($"{{\"id\":{itemNumber},\"price\":10}}\n");
        await server.Files.PutAsync($"/catalog/item-{itemNumber:000}.json", item);
    }

    for (int orderNumber = 1; orderNumber <= 3; orderNumber++)
    {
        byte[] mail = Encoding.UTF8.GetBytes($"From: shop@example.com\r\nSubject: Order {orderNumber}\r\n\r\nThanks.\r\n");
        await server.Mail.DeliverAsync("ann@example.com", mail);
    }
}

async Task PrepareForTheNextTestAsync()
{
    switch (scenario)
    {
        case "reset":
            await server.ResetAsync();
            break;
        case "none":
            break;
        default:
            await server.RestoreAsync(seeded);
            break;
    }
}

async Task<bool> RunTestAsync(string name, Func<Task> run)
{
    try
    {
        await run();
        Console.WriteLine($"PASS {name}");
        return true;
    }
    catch (Exception failure)
    {
        string curlCode = failure is CurlException curlFailure ? $"CurlException {curlFailure.Code}: " : "";
        Console.WriteLine($"FAIL {name}: {curlCode}{failure.Message}");
        return false;
    }
}

async Task PriceChangeRewritesOneItemAsync()
{
    await SendAsync(new CurlRequest(HttpMethod.Put, $"{httpUrl}catalog/item-007.json")
    {
        Authentication = login with { HttpAuthentication = HttpAuthenticationMethods.Digest },
        Body = "{\"id\":7,\"price\":12}\n"u8.ToArray(),
    });
    await ExpectAsync(item7: "{\"id\":7,\"price\":12}", mail: 3);
}

async Task OrderMailAddsOneMessageAsync()
{
    byte[] orderMail = "From: shop@example.com\r\nSubject: Order 4\r\n\r\nThanks.\r\n"u8.ToArray();
    await SendAsync(new CurlRequest(HttpMethod.Put, $"{smtpUrl}example.com")
    {
        Authentication = login,
        Mail = new CurlMailOptions { MailFrom = "shop@example.com", MailRecipients = ["ann@example.com"] },
        Body = CurlContent.FromStream(new MemoryStream(orderMail)),
    });
    await ExpectAsync(item7: "{\"id\":7,\"price\":10}", mail: 4);
}

async Task FtpReaderSeesTheSeededPriceAsync()
{
    string item = await SendAsync(new CurlRequest(HttpMethod.Get, $"{ftpUrl}catalog/item-007.json") { Authentication = login });
    string itemText = item.Trim();
    if (itemText != "{\"id\":7,\"price\":10}")
    {
        throw new Exception($"FTP read {itemText}");
    }

    await ExpectAsync(item7: "{\"id\":7,\"price\":10}", mail: 3);
}

async Task<string> SendAsync(CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
}

// The whole catalog must still be there, item 7 as given, and ann's inbox must hold this many mails.
async Task ExpectAsync(string item7, int mail)
{
    int catalogItemCount = await CountCatalogItemsAsync();
    string actualItem7 = catalogItemCount == 0 ? "(none)" : await ReadItem7Async();
    SurlMessagePage inbox = await server.Mail.ListMessagesAsync("ann@example.com", "INBOX");
    int mailCount = inbox.Messages.Count;

    bool isAsSeededOrChanged = catalogItemCount == 100 && actualItem7 == item7 && mailCount == mail;
    if (!isAsSeededOrChanged)
    {
        throw new Exception($"{catalogItemCount} items, item 7 {actualItem7}, {mailCount} mails; want 100, {item7}, {mail}");
    }
}

// The listing comes in pages: each page starts after the last name of the one before.
async Task<int> CountCatalogItemsAsync()
{
    int itemCount = 0;
    string? afterName = null;
    SurlFolderPage page;
    do
    {
        page = await server.Files.ListAsync("/catalog", afterName, 1000);
        itemCount += page.Entries.Count;
        if (page.Entries.Count > 0)
        {
            afterName = page.Entries[^1].Name;
        }
    }
    while (page.HasMore);

    return itemCount;
}

async Task<string> ReadItem7Async()
{
    SurlFileContents item7File = await server.Files.ReadAsync("/catalog/item-007.json");
    return Encoding.UTF8.GetString(item7File.Bytes.Span).Trim();
}
