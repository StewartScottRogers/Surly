// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that mail survives a restart: an in-process Surl server keeps its mail store in DataDirectory,
// the test delivers over SMTP, stops the server, starts another on the same folder and reads the same message.
// Run: dotnet run keep-mail.cs [-- <case>]
//   (no argument)  deliver, stop, start again, read the message
//   on-disk        the folder's files, while the server runs and after it stops
//   uid            the next message, after the restart
//   seen           a flag set by a fetch before the restart
//   twice          two restarts, with a message in between
//   in-use         a second server on the folder while the first runs
//   memory         the same test with no DataDirectory
//   same           the message's bytes and the INBOX's UIDVALIDITY, before and after
//   missing        a DataDirectory that does not exist
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Text;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

string caseName = args.Length > 0 ? args[0] : "restart";
bool shouldKeepMail = caseName != "memory";

// The folder the mail store lives in: it must exist before the server starts.
DirectoryInfo dataFolder = Directory.CreateTempSubdirectory("surl-keep-");
string lockFile = Path.Combine(dataFolder.FullName, ".surl", "lock");
string indexFile = Path.Combine(dataFolder.FullName, ".surl", "mail", "index");

try
{
    SurlServer server = await StartAsync(shouldKeepMail);

    // The shop mails Ann, and the test waits for the delivery event before it goes on.
    await DeliverAsync(server, "Order 1042 has shipped");

    switch (caseName)
    {
        case "on-disk":
            await ShowFilesWhileRunningAndAfterAsync(server);
            break;
        case "in-use":
            await TrySecondServerOnTheFolderAsync(server);
            break;
        case "same":
            await CompareBeforeAndAfterRestartAsync(server);
            break;
        case "missing":
            await TryMissingFolderAsync(server);
            break;
        case "seen":
            await FollowSeenFlagAcrossRestartAsync(server);
            break;
        default:
            await RestartAndReportAsync(server);
            break;
    }

    return 0;
}
finally
{
    dataFolder.Delete(true);
}

async Task ShowFilesWhileRunningAndAfterAsync(SurlServer server)
{
    Console.WriteLine($"running: lock {File.Exists(lockFile)}, index {File.Exists(indexFile)}");
    await server.DisposeAsync();
    Console.WriteLine($"stopped: lock {File.Exists(lockFile)}, index {File.Exists(indexFile)}");
}

async Task TrySecondServerOnTheFolderAsync(SurlServer server)
{
    try
    {
        await using SurlServer second = await StartAsync(keepsMail: true);
        Console.WriteLine("second server: started");
    }
    catch (SurlServerStartException refused)
    {
        // The line holds the temporary folder's path, so only whether it says the folder is in use is printed.
        bool isInUse = refused.Lines[0].Contains("is in use by another surl process");
        Console.WriteLine($"second server: {refused.ExitCode}, in use: {isInUse}");
    }

    await server.DisposeAsync();
}

async Task CompareBeforeAndAfterRestartAsync(SurlServer server)
{
    byte[] bytesBefore = await ReadFirstMessageBytesAsync(server);
    uint validityBefore = (uint)(await ReadInboxAsync(server)).UidValidity;
    await server.DisposeAsync();

    SurlServer restarted = await StartAsync(keepsMail: true);
    byte[] bytesAfter = await ReadFirstMessageBytesAsync(restarted);
    Console.WriteLine($"same bytes: {bytesBefore.SequenceEqual(bytesAfter)}");
    uint validityAfter = (uint)(await ReadInboxAsync(restarted)).UidValidity;
    Console.WriteLine($"same UIDVALIDITY: {validityBefore == validityAfter}");
    await restarted.DisposeAsync();
}

async Task TryMissingFolderAsync(SurlServer server)
{
    await server.DisposeAsync();
    var options = new SurlServerOptions
    {
        ListenUrls = { "smtp://127.0.0.1:0" },
        DataDirectory = Path.Combine(dataFolder.FullName, "nosuch"),
    };

    try
    {
        await using SurlServer lost = await SurlServer.StartAsync(options);
        Console.WriteLine("missing folder: started");
    }
    catch (SurlServerStartException refused)
    {
        Console.WriteLine($"missing folder: {refused.ExitCode} ({(int)refused.ExitCode})");
    }
}

async Task FollowSeenFlagAcrossRestartAsync(SurlServer server)
{
    // curl fetches with a plain UID FETCH, which sets \Seen; the store keeps the flag.
    Console.WriteLine($"unseen before the fetch: {await CountUnseenAsync(server)}");
    await FetchAsAnnAsync(server);
    Console.WriteLine($"unseen after the fetch: {await CountUnseenAsync(server)}");
    await server.DisposeAsync();

    SurlServer restarted = await StartAsync(keepsMail: true);
    Console.WriteLine($"unseen after the restart: {await CountUnseenAsync(restarted)}");
    await restarted.DisposeAsync();
}

async Task RestartAndReportAsync(SurlServer server)
{
    bool shouldSendAnother = caseName is "uid" or "twice";
    bool shouldRestartTwice = caseName == "twice";

    await server.DisposeAsync();
    SurlServer restarted = await StartAsync(shouldKeepMail);
    await ReportInboxAsync(restarted, "after the restart");
    if (shouldSendAnother)
    {
        await DeliverAsync(restarted, "Order 1043 has shipped");
        await ReportInboxAsync(restarted, "after the next message");
    }

    if (!shouldRestartTwice)
    {
        await restarted.DisposeAsync();
        return;
    }

    await restarted.DisposeAsync();
    SurlServer restartedAgain = await StartAsync(keepsMail: true);
    await ReportInboxAsync(restartedAgain, "after the second restart");
    await restartedAgain.DisposeAsync();
}

// The same options every time; the directory is what is kept.
async Task<SurlServer> StartAsync(bool keepsMail)
{
    var options = new SurlServerOptions { ListenUrls = { "smtp://127.0.0.1:0", "imap://127.0.0.1:0" } };
    options.MailDomains.Add("example.com");
    options.Mailboxes.Add("shop@example.com:shoppass");
    options.Mailboxes.Add("ann@example.com:annpass");
    if (keepsMail)
    {
        options.DataDirectory = dataFolder.FullName;
    }

    return await SurlServer.StartAsync(options);
}

// One message from the shop to Ann, sent with Curl.Api; delivery is asynchronous, so wait for its event, with a bound.
static async Task DeliverAsync(SurlServer server, string subject)
{
    var delivered = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
    var mailDeliveries = new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail };
    using IDisposable watching = server.OnEvent(mailDeliveries, (serverEvent, cancellationToken) =>
    {
        delivered.TrySetResult(((StoreChangedEvent)serverEvent).Name);
        return ValueTask.CompletedTask;
    });

    await using CurlClient shop = CurlClient.Create();
    byte[] order = Encoding.ASCII.GetBytes(
        $"From: shop@example.com\r\nTo: ann@example.com\r\nSubject: {subject}\r\n\r\nYour order is on its way.\r\n");
    var mail = new CurlRequest(HttpMethod.Put, $"{server.BoundUrls[0]}example.com")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "shop@example.com", Password = "shoppass" },
        Mail = new CurlMailOptions { MailFrom = "shop@example.com", MailRecipients = ["ann@example.com"] },
        Body = CurlContent.FromStream(new MemoryStream(order)),
    };
    CurlResponse sent = await shop.SendAsync(mail, CancellationToken.None);
    await sent.Body.DisposeAsync();

    Task firstToFinish = await Task.WhenAny(delivered.Task, Task.Delay(TimeSpan.FromSeconds(10)));
    bool hasArrived = firstToFinish == delivered.Task;
    if (!hasArrived)
    {
        throw new TimeoutException("no delivery within 10 s");
    }

    Console.WriteLine($"SMTP {sent.StatusCode}, delivered {delivered.Task.Result}");
}

// What Ann's INBOX holds, read from the store with no client: each message's UID and subject.
static async Task ReportInboxAsync(SurlServer server, string when)
{
    SurlMessagePage page = await server.Mail.ListMessagesAsync("ann@example.com", "INBOX");
    var messageLines = new List<string>();
    foreach (SurlMessageSummary summary in page.Messages)
    {
        SurlMailMessage message = await server.Mail.ReadMessageAsync("ann@example.com", "INBOX", summary.Uid);
        string subject = ReadSubject(Encoding.ASCII.GetString(message.Bytes.Span));
        messageLines.Add($"UID {summary.Uid} {subject}");
    }

    string report = $"{when}: {messageLines.Count} message(s)";
    if (messageLines.Count > 0)
    {
        report += ": " + string.Join(", ", messageLines);
    }

    Console.WriteLine(report);
}

static string ReadSubject(string messageText)
{
    string subjectLine = messageText
        .Split("\r\n")
        .First(line => line.StartsWith("Subject: "));
    return subjectLine["Subject: ".Length..];
}

static async Task<SurlMailboxInfo> ReadInboxAsync(SurlServer server)
{
    IReadOnlyList<SurlMailboxInfo> mailboxes = await server.Mail.ListMailboxesAsync("ann@example.com");
    return mailboxes.Single(mailbox => mailbox.Name == "INBOX");
}

static async Task<int> CountUnseenAsync(SurlServer server)
{
    SurlMailboxInfo inbox = await ReadInboxAsync(server);
    return inbox.UnseenCount;
}

static async Task<byte[]> ReadFirstMessageBytesAsync(SurlServer server)
{
    SurlMailMessage message = await server.Mail.ReadMessageAsync("ann@example.com", "INBOX", 1);
    return message.Bytes.ToArray();
}

// The app's own read over IMAP, as Ann.
static async Task FetchAsAnnAsync(SurlServer server)
{
    await using CurlClient ann = CurlClient.Create();
    var read = new CurlRequest(HttpMethod.Get, $"{server.BoundUrls[1]}INBOX;UID=1;SECTION=TEXT")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "ann@example.com", Password = "annpass" },
    };
    CurlResponse response = await ann.SendAsync(read, CancellationToken.None);
    await response.Body.DisposeAsync();
}
