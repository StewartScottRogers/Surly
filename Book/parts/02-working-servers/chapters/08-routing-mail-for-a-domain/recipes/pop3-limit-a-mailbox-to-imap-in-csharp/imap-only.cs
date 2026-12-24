// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that a mail client never uses POP3: ann's mailbox logs in over IMAP only, the POP3 login is
// refused through Curl.Api, and the server's record shows each refusal alike and no POP3 login accepted.
// Run: dotnet run imap-only.cs
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Codes;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

var serverLog = new StringWriter();
SurlServerOptions options = BuildServerOptions(serverLog);
await using SurlServer server = await SurlServer.StartAsync(options);
string smtpUrl = $"{server.BoundUrls[0]}";
string imapUrl = $"{server.BoundUrls[1]}";
string pop3Url = $"{server.BoundUrls[2]}";
long lastSequence = 0;

// The shop's mail to ann over SMTP; the test waits, at most ten seconds, for its delivery.
await SendOrderMailAsync(smtpUrl);
var annDelivery = new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail, Name = "ann@example.com" };
await server.WaitForEventAsync(annDelivery, TimeSpan.FromSeconds(10));

// POP3 with ann's right password, then the line the server answered, from the recorded exchange.
Console.WriteLine($"ann over POP3: {await TryPop3ListingAsync("ann@example.com", "annpass")}");
Console.WriteLine($"nobody over POP3: {await TryPop3ListingAsync("nobody@example.com", "annpass")}");
Console.WriteLine($"bob, wrong password, over POP3: {await TryPop3ListingAsync("bob@example.com", "wrong")}");

// IMAP reads the mail; a client that falls back from POP3 to IMAP gets it.
string annSubject = await ReadAsync(imapUrl + "INBOX;UID=1;SECTION=HEADER.FIELDS%20(SUBJECT)", "ann@example.com", "annpass");
Console.WriteLine($"ann over IMAP: {annSubject}");
Console.WriteLine($"fall back to IMAP: {await ReadWithFallbackToImapAsync(pop3Url, imapUrl)}");

// The test's assertion: every POP3 login the server judged, and how many it accepted.
var pop3LoginQuery = new SurlEventQuery { Kind = SurlEventKind.LoginJudged, Scheme = "pop3" };
List<LoginJudgedEvent> pop3Logins = server.FindEvents(pop3LoginQuery)
    .Cast<LoginJudgedEvent>()
    .ToList();
foreach (LoginJudgedEvent judged in pop3Logins)
{
    Console.WriteLine($"judged: {judged.Scheme} {judged.Mechanism} {judged.Account} IsAccepted={judged.IsAccepted}");
}

Console.WriteLine($"POP3 logins accepted: {pop3Logins.Count(login => login.IsAccepted)}");

// The log named the protocols at start.
await server.StopAsync();
Console.WriteLine($"log: {FindAnnMailboxLogLine(serverLog.ToString())}");
return 0;

// A POP3 listing on a fresh client; on a refusal, the exception and the server's last line, read once the exchange has ended.
async Task<string> TryPop3ListingAsync(string userName, string password)
{
    string outcome = await DescribePop3ListingAsync(pop3Url, userName, password);
    var exchangeEnded = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded, Scheme = "pop3", AfterSequence = lastSequence };
    SurlEvent ended = await server.WaitForEventAsync(exchangeEnded, TimeSpan.FromSeconds(10));
    lastSequence = ended.Sequence;

    SurlExchangeRecord exchange = server.Exchanges.Last(record => record.Scheme == "pop3");
    string lastServerLine = exchange.Chunks
        .Where(chunk => chunk.Direction == SurlExchangeDirection.Sent)
        .Select(chunk => Encoding.ASCII.GetString(chunk.Bytes.Span).TrimEnd())
        .Last();
    return $"{outcome} | server: {lastServerLine}";
}

// SMTP, IMAP and POP3 on free ports over one mail store; ann logs in over IMAP alone, bob everywhere.
static SurlServerOptions BuildServerOptions(StringWriter serverLog)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "smtp://127.0.0.1:0", "imap://127.0.0.1:0", "pop3://127.0.0.1:0" },
        RecordExchanges = true,
        Log = TextWriter.Synchronized(serverLog),
        LogLevel = LogLevel.Verbose,
    };
    options.MailDomains.Add("example.com");
    options.Mailboxes.Add("ann@example.com:annpass;protocols=imap");
    options.Mailboxes.Add("bob@example.com:bobpass");
    options.Mailboxes.Add("shop@example.com:shoppass");
    return options;
}

static async Task SendOrderMailAsync(string smtpUrl)
{
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Put, smtpUrl + "shop.example.com")
    {
        Mail = new CurlMailOptions { MailFrom = "shop@example.com", MailRecipients = ["ann@example.com"] },
        Authentication = LoginOf("shop@example.com", "shoppass"),
        Body = "From: shop@example.com\r\nTo: ann@example.com\r\nSubject: Order 1042 shipped\r\n\r\nYour order is on its way.\r\n"u8.ToArray(),
    };
    await client.SendAsync(request, CancellationToken.None);
}

static async Task<string> DescribePop3ListingAsync(string pop3Url, string userName, string password)
{
    try
    {
        return await ReadAsync(pop3Url, userName, password);
    }
    catch (CurlException refused)
    {
        return $"CurlException {refused.Code} ({(int)refused.Code}): {refused.Message}";
    }
}

static async Task<string> ReadWithFallbackToImapAsync(string pop3Url, string imapUrl)
{
    try
    {
        return await ReadAsync(pop3Url, "ann@example.com", "annpass");
    }
    catch (CurlException refused) when (refused.Code == CurlCode.LoginDenied)
    {
        return await ReadAsync(imapUrl + "INBOX?ALL", "ann@example.com", "annpass");
    }
}

static CurlAuthenticationOptions LoginOf(string userName, string password)
{
    return new CurlAuthenticationOptions { UserName = userName, Password = password };
}

static async Task<string> ReadAsync(string url, string userName, string password)
{
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, url) { Authentication = LoginOf(userName, password) };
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
