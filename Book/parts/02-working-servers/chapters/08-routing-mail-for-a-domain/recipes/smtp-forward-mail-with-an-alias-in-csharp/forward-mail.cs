// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of an app that mails a role address: an in-process Surl server forwards support@ to two
// mailboxes with an alias given through MailAliases, the app sends with Curl.Api, and the test waits
// for the delivery events and reads both mailboxes from the store.
// Run: dotnet run forward-mail.cs [-- <case>]
//   (no argument)  the app mails support@; Ann and Bob each get it
//   arguments      the same alias, given through AdditionalArguments
//   to-field       the To field of the stored copy
//   trace          the lines the server puts above Bob's stored copy
//   seen           the \Seen flag after a store read, then after Ann's own IMAP fetch
//   sender         the sending account's own mailbox
//   one-copy       one message to support@ and ann@ together
//   stored         what the mailboxes hold as soon as the app has its 250, with no wait
//   unknown        a second mail, to an address of the domain that is neither mailbox nor alias
//   elsewhere      a second mail, to an address outside the domain
//   login          IMAP login as the alias
//   also-mailbox   an alias that is also a mailbox
//   no-mailbox     an alias whose target is no mailbox
//   outside        an alias whose target is outside the domain
//   catch-all      an alias with a mistyped target, in a domain whose catch-all is Bob
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Collections.Concurrent;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "solution";

SurlServerOptions options = BuildServerOptions(scenario);
SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refused)
{
    Console.WriteLine($"refused: {refused.ExitCode}: {refused.Lines[0]}");
    return 2;
}

await using (server)
{
    string smtpUrl = $"{server.BoundUrls[0]}";
    string imapUrl = $"{server.BoundUrls[1]}";
    using var deliveryWatcher = new DeliveryWatcher(server);
    await using CurlClient client = CurlClient.Create();

    if (scenario == "login")
    {
        return await TryLoginAsAliasAsync(client, imapUrl);
    }

    // The app: one mail to support@, as the form, then (in one-copy) a second to support@ and ann@ together.
    Console.WriteLine($"support@: SMTP {await SendAsFormAsync(smtpUrl, ["support@example.com"])}");
    if (scenario is "stored" or "catch-all")
    {
        // No wait: the server stores a message before it answers 250.
        await PrintInboxCountsAsync(server, "ann@example.com", "bob@example.com");
        return 0;
    }

    bool haveBothArrived = await deliveryWatcher.WaitForDeliveriesAsync(2);
    if (!haveBothArrived)
    {
        return 1;
    }

    if (scenario == "one-copy")
    {
        Console.WriteLine($"support@ and ann@: SMTP {await SendAsFormAsync(smtpUrl, ["support@example.com", "ann@example.com"])}");
    }

    IEnumerable<string> firstTwoDeliveries = deliveryWatcher.DeliveredNames
        .Take(2)
        .OrderBy(name => name);
    Console.WriteLine($"delivered: {string.Join(", ", firstTwoDeliveries)}");

    // The test: what each mailbox holds, read from the store with no client.
    switch (scenario)
    {
        case "to-field":
            await PrintStoredCopyRecipientAsync(server);
            break;
        case "trace":
            await PrintTraceLinesAsync(server);
            break;
        case "seen":
            await PrintSeenFlagAsync(server, client, imapUrl);
            break;
        case "sender":
            Console.WriteLine($"form@example.com holds {await CountInboxMessagesAsync(server, "form@example.com")}");
            break;
        case "one-copy":
            await PrintInboxCountsAsync(server, "ann@example.com", "bob@example.com");
            break;
        case "unknown":
            Console.WriteLine($"anne@: SMTP {await SendAsFormAsync(smtpUrl, ["anne@example.com"])}");
            await PrintInboxCountsAsync(server, "ann@example.com", "bob@example.com", "form@example.com");
            break;
        case "elsewhere":
            return await TrySendOutsideDomainAsync(smtpUrl);
        default:
            await PrintSubjectsAsync(server, "ann@example.com", "bob@example.com");
            break;
    }

    return 0;
}

// SMTP for the app and IMAP for the login tests, serving example.com: the form's mailbox, Ann's and Bob's.
static SurlServerOptions BuildServerOptions(string scenario)
{
    var options = new SurlServerOptions { ListenUrls = { "smtp://127.0.0.1:0", "imap://127.0.0.1:0" } };
    options.MailDomains.Add("example.com");
    foreach (string owner in new[] { "form", "ann", "bob" })
    {
        options.Mailboxes.Add($"{owner}@example.com:{owner}pass");
    }

    string alias = AliasFor(scenario);
    if (scenario == "catch-all")
    {
        options.MailCatchAlls.Add("example.com=bob@example.com");
    }

    if (scenario == "arguments")
    {
        options.AdditionalArguments.Add("--mail-alias");
        options.AdditionalArguments.Add(alias);
        return options;
    }

    options.MailAliases.Add(alias);
    return options;
}

static string AliasFor(string scenario)
{
    return scenario switch
    {
        "also-mailbox" => "ann@example.com=bob@example.com",
        "no-mailbox" => "support@example.com=anne@example.com",
        "outside" => "support@example.com=ann@elsewhere.org",
        "catch-all" => "support@example.com=ann@example.com,anne@example.com",
        _ => "support@example.com=ann@example.com,bob@example.com",
    };
}

// An alias is an address, not an account: the server has no login for it.
static async Task<int> TryLoginAsAliasAsync(CurlClient client, string imapUrl)
{
    var read = new CurlRequest(HttpMethod.Get, $"{imapUrl}INBOX?ALL")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "support@example.com", Password = "annpass" },
    };
    try
    {
        await client.SendAsync(read, CancellationToken.None);
        Console.WriteLine("login as support@example.com: accepted");
        return 1;
    }
    catch (CurlException denied)
    {
        Console.WriteLine($"login as support@example.com: curl error {(int)denied.Code} {denied.Code}");
        return 0;
    }
}

static async Task<int> TrySendOutsideDomainAsync(string smtpUrl)
{
    try
    {
        Console.WriteLine($"ann@elsewhere.org: SMTP {await SendAsFormAsync(smtpUrl, ["ann@elsewhere.org"])}");
        return 1;
    }
    catch (CurlException refused)
    {
        Console.WriteLine($"ann@elsewhere.org: curl error {(int)refused.Code} {refused.Code}");
        Console.WriteLine($"names reply 550: {refused.Message.Contains("550")}");
        return 0;
    }
}

// One mail from the form: Curl.Api sends SMTP with a stream body, logging in with CRAM-MD5.
static async Task<int> SendAsFormAsync(string smtpUrl, string[] recipients)
{
    await using CurlClient app = CurlClient.Create();
    byte[] message = Encoding.ASCII.GetBytes(HelpRequestTo(recipients[0]));
    var mail = new CurlRequest(HttpMethod.Put, $"{smtpUrl}example.com")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "form@example.com", Password = "formpass" },
        Mail = new CurlMailOptions { MailFrom = "form@example.com", MailRecipients = recipients },
        Body = CurlContent.FromStream(new MemoryStream(message)),
    };
    CurlResponse sent = await app.SendAsync(mail, CancellationToken.None);
    await sent.Body.DisposeAsync();
    return sent.StatusCode;
}

// The message the form sends.
static string HelpRequestTo(string recipient)
{
    return $"From: form@example.com\r\nTo: {recipient}\r\nSubject: Cannot log in\r\n\r\nPlease reset my password.\r\n";
}

static async Task PrintStoredCopyRecipientAsync(SurlServer server)
{
    SurlMailMessage storedCopy = await server.Mail.ReadMessageAsync("ann@example.com", "INBOX", 1);
    string storedText = Encoding.ASCII.GetString(storedCopy.Bytes.Span);
    bool doesMentionAnnOrBob = storedText.Contains("ann@example.com") || storedText.Contains("bob@example.com");
    Console.WriteLine(HeaderLine(storedCopy, "To: "));
    Console.WriteLine($"mentions ann or bob: {doesMentionAnnOrBob}");
}

static async Task PrintTraceLinesAsync(SurlServer server)
{
    SurlMailMessage bobCopy = await server.Mail.ReadMessageAsync("bob@example.com", "INBOX", 1);
    string storedText = Encoding.ASCII.GetString(bobCopy.Bytes.Span);
    string[] addedLines = storedText.Split("\r\n").Take(2).ToArray();
    int addedLength = string.Join("\r\n", addedLines).Length + 2;
    bool isRestAsSent = storedText[addedLength..] == HelpRequestTo("support@example.com");
    Console.WriteLine(addedLines[0]);
    Console.WriteLine($"then a Received line: {addedLines[1].StartsWith("Received: ")}");
    Console.WriteLine($"the rest is as sent: {isRestAsSent}");
}

static async Task PrintSeenFlagAsync(SurlServer server, CurlClient client, string imapUrl)
{
    await server.Mail.ReadMessageAsync("ann@example.com", "INBOX", 1);
    Console.WriteLine($"after ReadMessageAsync, seen: {await IsAnnMessageSeenAsync(server)}");

    var fetch = new CurlRequest(HttpMethod.Get, $"{imapUrl}INBOX;UID=1")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "ann@example.com", Password = "annpass" },
    };
    CurlResponse fetched = await client.SendAsync(fetch, CancellationToken.None);
    await fetched.Body.DisposeAsync();
    Console.WriteLine($"after Ann's IMAP fetch, seen: {await IsAnnMessageSeenAsync(server)}");
}

// Whether Ann's message has the \Seen flag.
static async Task<bool> IsAnnMessageSeenAsync(SurlServer server)
{
    SurlMessagePage inbox = await server.Mail.ListMessagesAsync("ann@example.com", "INBOX");
    return inbox.Messages[0].Flags.Contains("\\Seen");
}

static async Task PrintSubjectsAsync(SurlServer server, params string[] owners)
{
    foreach (string owner in owners)
    {
        SurlMailMessage message = await server.Mail.ReadMessageAsync(owner, "INBOX", 1);
        string subject = HeaderLine(message, "Subject: ")["Subject: ".Length..];
        Console.WriteLine($"{owner}: {subject}");
    }
}

// How many messages each mailbox's INBOX holds, one line each.
static async Task PrintInboxCountsAsync(SurlServer server, params string[] owners)
{
    foreach (string owner in owners)
    {
        Console.WriteLine($"{owner} holds {await CountInboxMessagesAsync(server, owner)}");
    }
}

static async Task<int> CountInboxMessagesAsync(SurlServer server, string owner)
{
    SurlMessagePage inbox = await server.Mail.ListMessagesAsync(owner, "INBOX");
    return inbox.Messages.Count;
}

// The line of one header field of a stored message.
static string HeaderLine(SurlMailMessage message, string fieldPrefix)
{
    return Encoding.ASCII.GetString(message.Bytes.Span)
        .Split("\r\n")
        .First(line => line.StartsWith(fieldPrefix));
}

// Every delivery is a StoreChanged event; a waiter is released once the store has had its count in all.
sealed class DeliveryWatcher : IDisposable
{
    private readonly ConcurrentQueue<string> deliveredNames = new();
    private readonly ConcurrentQueue<(int Count, TaskCompletionSource Done)> waiters = new();
    private readonly IDisposable subscription;

    public DeliveryWatcher(SurlServer server)
    {
        var mailStoreChanges = new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail };
        subscription = server.OnEvent(mailStoreChanges, (surlEvent, cancellationToken) =>
        {
            deliveredNames.Enqueue(((StoreChangedEvent)surlEvent).Name);
            ReleaseSatisfiedWaiters();
            return ValueTask.CompletedTask;
        });
    }

    public IEnumerable<string> DeliveredNames => deliveredNames;

    // Waits, with a bound, until the store has had this many deliveries in all.
    public async Task<bool> WaitForDeliveriesAsync(int expectedCount)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        waiters.Enqueue((expectedCount, done));
        if (deliveredNames.Count >= expectedCount)
        {
            done.TrySetResult();
        }

        Task finishedFirst = await Task.WhenAny(done.Task, Task.Delay(TimeSpan.FromSeconds(10)));
        if (finishedFirst == done.Task)
        {
            return true;
        }

        Console.WriteLine($"only {deliveredNames.Count} of {expectedCount} deliveries within 10 s");
        return false;
    }

    public void Dispose() => subscription.Dispose();

    private void ReleaseSatisfiedWaiters()
    {
        foreach ((int count, TaskCompletionSource done) in waiters)
        {
            if (deliveredNames.Count >= count)
            {
                done.TrySetResult();
            }
        }
    }
}
