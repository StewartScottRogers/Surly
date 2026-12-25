// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of a client against a full mailbox: ann's mailboxes hold 1k, two newsletters fill most of
// it, and the next send is refused. Curl.Api reports the refusal; Surl.Api's record and store explain it.
// Run: dotnet run full-mailbox.cs [-- zero]
//   (no argument)  fill the mailbox, send again, then find what frees room
//   zero           start a server whose quota is 0
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "fill";
bool shouldStartWithZeroQuota = scenario == "zero";

var serverLog = new StringWriter();
SurlServerOptions options = BuildServerOptions(serverLog, shouldStartWithZeroQuota);

if (shouldStartWithZeroQuota)
{
    return await TryStartWithZeroQuotaAsync(options);
}

await using SurlServer server = await SurlServer.StartAsync(options);
string smtpUrl = $"{server.BoundUrls[0]}";
string imapUrl = $"{server.BoundUrls[1]}";
byte[] newsletter = Encoding.ASCII.GetBytes(
    "From: shop@example.com\r\nTo: ann@example.com\r\nSubject: Our autumn newsletter\r\n\r\n" +
    "New this autumn: wool coats in five colours, boots with a lighter sole,\r\n" +
    "and scarves woven from the same yarn as the coats. Every order over\r\n" +
    "fifty pounds ships free until the end of the month, and returns stay\r\n" +
    "free for thirty days. See you in store.\r\n");
long lastSequence = 0;

Console.WriteLine($"send 1: {await SendNewsletterAsync("ann@example.com")}");
Console.WriteLine($"send 2: {await SendNewsletterAsync("ann@example.com")}");
Console.WriteLine($"send 3: {await SendNewsletterAsync("ann@example.com")}");

Console.WriteLine($"replies from RCPT on: {DescribeRepliesFromRecipientOn(server.Exchanges[^1])}");
Console.WriteLine($"INBOX: {await CountInboxMessagesAsync(server, "ann@example.com")} messages");
SurlMessagePage page = await server.Mail.ListMessagesAsync("ann@example.com", "INBOX", 0, 100);
string storedSizes = string.Join(", ", page.Messages.Select(message => message.Size));
Console.WriteLine($"stored sizes: {storedSizes} of {newsletter.Length} sent");

// The store's own delivery obeys the quota too.
Console.WriteLine($"DeliverAsync: {await TryDeliverDirectlyAsync(server, "ann@example.com", newsletter)}");

// One full mailbox holds the message back from every recipient; bob alone has room.
string sentToBobAndAnn = await SendNewsletterAsync("bob@example.com", "ann@example.com");
int bobInboxCount = await CountInboxMessagesAsync(server, "bob@example.com");
Console.WriteLine($"bob and ann: {sentToBobAndAnn}; bob's INBOX: {bobInboxCount} messages");
Console.WriteLine($"bob alone: {await SendNewsletterAsync("bob@example.com")}");

// \Deleted still counts; EXPUNGE frees the room.
Console.WriteLine($"STORE 1 +FLAGS (\\Deleted): {await RunInboxCommandAsync(imapUrl, @"STORE 1 +FLAGS (\Deleted)")}");
Console.WriteLine($"send with UID 1 deleted: {await SendNewsletterAsync("ann@example.com")}");
Console.WriteLine($"EXPUNGE: {await RunInboxCommandAsync(imapUrl, "EXPUNGE")}");
Console.WriteLine($"send after EXPUNGE: {await SendNewsletterAsync("ann@example.com")}");

// The log names the quota at start.
await server.StopAsync();
Console.WriteLine($"log: {FindAnnMailboxLogLine(serverLog.ToString())}");
return 0;

// The app's send, as the shop, then a bounded wait until surl has ended the exchange.
async Task<string> SendNewsletterAsync(params string[] recipients)
{
    string outcome = await SendAsShopAsync(smtpUrl, newsletter, recipients);
    var exchangeEnded = new SurlEventQuery
    {
        Kind = SurlEventKind.ExchangeEnded,
        Scheme = "smtp",
        AfterSequence = lastSequence,
    };
    SurlEvent ended = await server.WaitForEventAsync(exchangeEnded, TimeSpan.FromSeconds(10));
    lastSequence = ended.Sequence;
    return outcome;
}

// SMTP and IMAP on free ports; ann's mailboxes hold at most 1k, bob has no quota.
static SurlServerOptions BuildServerOptions(StringWriter serverLog, bool shouldStartWithZeroQuota)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "smtp://127.0.0.1:0", "imap://127.0.0.1:0" },
        RecordExchanges = true,
        Log = TextWriter.Synchronized(serverLog),
        LogLevel = LogLevel.Verbose,
    };
    string annMailbox = shouldStartWithZeroQuota
        ? "ann@example.com:annpass;quota=0"
        : "ann@example.com:annpass;quota=1k";
    options.MailDomains.Add("example.com");
    options.Mailboxes.Add(annMailbox);
    options.Mailboxes.Add("bob@example.com:bobpass");
    options.Mailboxes.Add("shop@example.com:shoppass");
    return options;
}

static async Task<int> TryStartWithZeroQuotaAsync(SurlServerOptions options)
{
    try
    {
        await using SurlServer unexpectedlyStarted = await SurlServer.StartAsync(options);
        return 0;
    }
    catch (SurlServerStartException failed)
    {
        Console.WriteLine($"{failed.GetType().Name}: {failed.ExitCode}, {failed.Lines[0]}");
        return 1;
    }
}

// One SMTP exchange as the shop, on a fresh CurlClient.
static async Task<string> SendAsShopAsync(string smtpUrl, byte[] message, string[] recipients)
{
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Put, smtpUrl + "example.com")
    {
        Mail = new CurlMailOptions { MailFrom = "shop@example.com", MailRecipients = recipients },
        Authentication = new CurlAuthenticationOptions { UserName = "shop@example.com", Password = "shoppass" },
        Body = message,
    };
    try
    {
        CurlResponse sent = await client.SendAsync(request, CancellationToken.None);
        return $"{sent.StatusCode}";
    }
    catch (CurlException refused)
    {
        return $"CurlException {refused.Code} ({(int)refused.Code}): {refused.Message}";
    }
}

// What surl answered after the RCPT, from the recorded exchange: each line it sent.
static string DescribeRepliesFromRecipientOn(SurlExchangeRecord exchange)
{
    IEnumerable<string> repliesFromRecipientOn = exchange.Chunks
        .Where(chunk => chunk.Direction == SurlExchangeDirection.Sent)
        .Select(chunk => Encoding.ASCII.GetString(chunk.Bytes.Span).TrimEnd())
        .SkipWhile(reply => !reply.StartsWith("250 2.1.5"))
        .TakeWhile(reply => !reply.StartsWith("221"));
    return string.Join(" | ", repliesFromRecipientOn);
}

static async Task<int> CountInboxMessagesAsync(SurlServer server, string owner)
{
    IReadOnlyList<SurlMailboxInfo> mailboxes = await server.Mail.ListMailboxesAsync(owner);
    SurlMailboxInfo inbox = mailboxes.Single(mailbox => mailbox.Name == "INBOX");
    return inbox.MessageCount;
}

static async Task<string> TryDeliverDirectlyAsync(SurlServer server, string recipient, byte[] message)
{
    try
    {
        await server.Mail.DeliverAsync(recipient, message);
        return "delivered";
    }
    catch (SurlSeedRefusedException refused)
    {
        return $"{refused.GetType().Name} {refused.Refusal}";
    }
}

// One IMAP command on INBOX, as ann, on a fresh connection.
static async Task<string> RunInboxCommandAsync(string imapUrl, string command)
{
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, imapUrl + "INBOX")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "ann@example.com", Password = "annpass" },
        CustomRequest = command,
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string answer = await new StreamReader(body).ReadToEndAsync();
    return answer.Trim();
}

static string FindAnnMailboxLogLine(string serverLog)
{
    return serverLog
        .Split('\n')
        .Select(line => line.TrimEnd())
        .Single(line => line.StartsWith("* Mailbox ann@example.com:"));
}
