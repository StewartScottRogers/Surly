// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test server for an app that serves two brands, one.test and two.test: an in-process Surl server
// takes mail for both, each brand sends with Curl.Api, and the test checks each mailbox in the store.
// Run: dotnet run serve-brands.cs [-- <case>]
//   (no argument)  each brand sends its welcome to Ann in its own domain
//   own-password   an IMAP login as ann@two.test with ann@one.test's password
//   bare-name      an IMAP login as ann
//   third          a send to ann@three.test, then the server's log line for it
//   subdomain      a send to ann@mail.one.test
//   unknown        a send to cy@two.test, which has no mailbox, then the server's log line for it
//   both           one send to Bo in both domains
//   right-password an IMAP login as ann@two.test with its own password
//   anonymous      with AllowAnonymous, a send with no login to ann@three.test
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "welcome";

var serverLog = new StringWriter();
SurlServerOptions options = BuildServerOptions(serverLog, scenario);
await using SurlServer server = await SurlServer.StartAsync(options);
string smtpUrl = $"{server.BoundUrls[0]}";
string imapUrl = $"{server.BoundUrls[1]}";

// Every delivery is an event; the program waits for those it expects, with a bound.
var deliveredNames = new ConcurrentQueue<string>();
using IDisposable watching = server.OnEvent(
    new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail },
    (surlEvent, cancellationToken) =>
    {
        deliveredNames.Enqueue(((StoreChangedEvent)surlEvent).Name);
        return ValueTask.CompletedTask;
    });

switch (scenario)
{
    case "own-password":
        Console.WriteLine(await TryImapLoginAsync(imapUrl, "ann@two.test", "annone"));
        break;
    case "bare-name":
        Console.WriteLine(await TryImapLoginAsync(imapUrl, "ann", "annone"));
        break;
    case "right-password":
        Console.WriteLine(await TryImapLoginAsync(imapUrl, "ann@two.test", "anntwo"));
        break;
    case "anonymous":
        Console.WriteLine(await SendWelcomeAsync(smtpUrl, "two", ["ann@three.test"], shouldLogIn: false));
        break;
    case "third":
        Console.WriteLine(await SendWelcomeAsync(smtpUrl, "two", ["ann@three.test"]));
        Console.WriteLine(await WaitForLogLineAsync(serverLog, "ann@three.test refused"));
        break;
    case "subdomain":
        Console.WriteLine(await SendWelcomeAsync(smtpUrl, "one", ["ann@mail.one.test"]));
        break;
    case "unknown":
        Console.WriteLine(await SendWelcomeAsync(smtpUrl, "two", ["cy@two.test"]));
        Console.WriteLine(await WaitForLogLineAsync(serverLog, "cy@two.test discarded"));
        break;
    case "both":
        Console.WriteLine(await SendWelcomeAsync(smtpUrl, "one", ["bo@one.test", "bo@two.test"]));
        await WaitForDeliveriesToAsync(deliveredNames, "bo@one.test", "bo@two.test");
        await ReportInboxesAsync(server, "bo@one.test", "bo@two.test");
        break;
    default:
        Console.WriteLine(await SendWelcomeAsync(smtpUrl, "one", ["ann@one.test"]));
        Console.WriteLine(await SendWelcomeAsync(smtpUrl, "two", ["ann@two.test"]));
        await WaitForDeliveriesToAsync(deliveredNames, "ann@one.test", "ann@two.test");
        await ReportInboxesAsync(server, "ann@one.test", "ann@two.test");
        break;
}

return 0;

// SMTP and IMAP on free ports, for two domains: a noreply mailbox per brand, and Ann and Bo in each.
static SurlServerOptions BuildServerOptions(StringWriter serverLog, string scenario)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "smtp://127.0.0.1:0", "imap://127.0.0.1:0" },
        Log = serverLog,
        LogLevel = LogLevel.Verbose,
    };
    options.MailDomains.Add("one.test");
    options.MailDomains.Add("two.test");
    string[] mailboxes = ["noreply@one.test:onepass", "noreply@two.test:twopass", "ann@one.test:annone", "ann@two.test:anntwo", "bo@one.test:boone", "bo@two.test:botwo"];
    foreach (string mailbox in mailboxes)
    {
        options.Mailboxes.Add(mailbox);
    }

    // AllowAnonymous is --allow-anonymous: for one case only, to show what it loosens.
    options.AllowAnonymous = scenario == "anonymous";
    return options;
}

// A brand's welcome, sent as that brand's noreply mailbox with a client of its own, since each brand
// logs in as itself: the server's last reply, or what the CurlException says.
static async Task<string> SendWelcomeAsync(string smtpUrl, string brand, string[] recipients, bool shouldLogIn = true)
{
    await using CurlClient client = CurlClient.Create();
    string sender = $"noreply@{brand}.test";
    string brandName = brand == "one" ? "One" : "Two";
    byte[] welcome = Encoding.ASCII.GetBytes(
        $"From: {sender}\r\nTo: {recipients[0]}\r\nSubject: Welcome to {brandName}\r\n\r\nThanks for joining.\r\n");
    CurlAuthenticationOptions login = shouldLogIn
        ? new CurlAuthenticationOptions { UserName = sender, Password = $"{brand}pass" }
        : new CurlAuthenticationOptions();
    var request = new CurlRequest(HttpMethod.Put, $"{smtpUrl}{brand}.test")
    {
        Authentication = login,
        Mail = new CurlMailOptions { MailFrom = sender, MailRecipients = recipients },
        Body = welcome,
    };
    try
    {
        CurlResponse sent = await client.SendAsync(request, CancellationToken.None);
        await sent.Body.DisposeAsync();
        return $"SMTP {sent.StatusCode}";
    }
    catch (CurlException refused)
    {
        return $"refused: curl error {(int)refused.Code} {refused.Code}: {refused.Message}";
    }
}

// An IMAP login through Curl.Api, with a client of its own: a SEARCH of the INBOX.
static async Task<string> TryImapLoginAsync(string imapUrl, string userName, string password)
{
    await using CurlClient reader = CurlClient.Create();
    var search = new CurlRequest(HttpMethod.Get, $"{imapUrl}INBOX?ALL")
    {
        Authentication = new CurlAuthenticationOptions { UserName = userName, Password = password },
    };
    try
    {
        CurlResponse found = await reader.SendAsync(search, CancellationToken.None);
        string searchResult = await new StreamReader(found.Body).ReadToEndAsync();
        return $"logged in: {searchResult.Trim()}";
    }
    catch (CurlException refused)
    {
        return $"refused: curl error {(int)refused.Code} {refused.Code}";
    }
}

// Waits, for at most 10 seconds, until each named mailbox has had a delivery.
static async Task WaitForDeliveriesToAsync(ConcurrentQueue<string> deliveredNames, params string[] owners)
{
    Stopwatch waited = Stopwatch.StartNew();
    while (!owners.All(owner => deliveredNames.Any(name => name.StartsWith(owner + "/"))))
    {
        if (waited.Elapsed > TimeSpan.FromSeconds(10))
        {
            throw new TimeoutException($"no delivery to all of {string.Join(", ", owners)} within 10 s");
        }

        await Task.Delay(50);
    }

    Console.WriteLine($"delivered: {string.Join(", ", deliveredNames.Order())}");
}

// What each mailbox holds, read from the store: the count, and the subject of UID 1.
static async Task ReportInboxesAsync(SurlServer server, params string[] owners)
{
    foreach (string owner in owners)
    {
        SurlMessagePage inbox = await server.Mail.ListMessagesAsync(owner, "INBOX");
        SurlMailMessage firstMessage = await server.Mail.ReadMessageAsync(owner, "INBOX", 1);
        string subject = Encoding.ASCII.GetString(firstMessage.Bytes.Span)
            .Split("\r\n")
            .First(header => header.StartsWith("Subject: "));
        Console.WriteLine($"{owner} holds {inbox.Messages.Count}: {subject}");
    }
}

// Waits, for at most 10 seconds, for a line of the verbose log holding text, and returns it
// without its leading exchange number.
static async Task<string> WaitForLogLineAsync(StringWriter serverLog, string text)
{
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed < TimeSpan.FromSeconds(10))
    {
        string? matchingLine = serverLog.ToString()
            .Split('\n')
            .FirstOrDefault(line => line.Contains(text));
        if (matchingLine is not null)
        {
            return matchingLine[(matchingLine.IndexOf(' ') + 1)..].TrimEnd('\r');
        }

        await Task.Delay(50);
    }

    return $"no log line with {text} within 10 s";
}
