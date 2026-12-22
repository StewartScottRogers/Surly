// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An app that may mail addresses no test set up: a Surl catch-all keeps that mail, and the test
// waits for a delivery event, then reads what was caught from the store.
// Run: dotnet run stray-mail.cs [-- <case>]
//   (no argument)  two stray addresses and ann, on a server with a catch-all
//   no-catch-all   the same mail, on a server without one
//   letter-case    Ann@Example.COM
//   alias          support@example.com, an alias for ann
//   other-domain   one message to stray@ and team@example.org, a domain with no catch-all
//   envelope-only  a message to jo@example.com whose To header names ann
//   outside        one address outside every mail domain
//   twice          two catch-alls for one domain
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Collections.Concurrent;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "catch-all";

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
    string smtpUrl = $"{server.BoundUrls[0]}";
    AppMail[] mailToSend = MailToSendFor(scenario);
    string lastRecipientMailbox = LastDeliveryMailboxFor(scenario);

    // Delivery is asynchronous: every delivery is an event, and the program waits on them, with a bound.
    var deliveries = new ConcurrentQueue<string>();
    var lastDelivered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    using IDisposable watching = server.OnEvent(
        new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail },
        (surlEvent, cancellationToken) =>
        {
            string deliveredName = ((StoreChangedEvent)surlEvent).Name;
            deliveries.Enqueue(deliveredName);
            bool isLastDelivery = deliveredName.StartsWith(lastRecipientMailbox + "/");
            if (isLastDelivery)
            {
                lastDelivered.TrySetResult();
            }

            return ValueTask.CompletedTask;
        });

    // The app: one message per send, logged in as app@example.com.
    await using CurlClient client = CurlClient.Create();
    foreach (AppMail mail in mailToSend)
    {
        bool wasSent = await SendAsAppAsync(client, smtpUrl, mail);
        if (!wasSent)
        {
            return 1;
        }
    }

    // Deliveries happen in order, so once the last one has come, those before it have been dealt with.
    Task finishedFirst = await Task.WhenAny(lastDelivered.Task, Task.Delay(TimeSpan.FromSeconds(10)));
    bool hasTimedOut = finishedFirst != lastDelivered.Task;
    if (hasTimedOut)
    {
        Console.WriteLine($"no delivery to {lastRecipientMailbox} within 10 s");
        return 1;
    }

    Console.WriteLine($"delivered: {string.Join(", ", deliveries)}");

    // The test: what the catch-all holds, and to whom each message says it was written.
    SurlMessagePage caught = await server.Mail.ListMessagesAsync("catchall@example.com", "INBOX");
    foreach (SurlMessageSummary message in caught.Messages)
    {
        string toHeader = await ReadToHeaderAsync(server, message.Uid);
        Console.WriteLine($"caught UID {message.Uid}: {toHeader}");
    }

    Console.WriteLine($"stray messages caught: {caught.Messages.Count}");
    bool wereBothStraysCaught = caught.Messages.Count == 2;
    return wereBothStraysCaught ? 0 : 1;
}

// SMTP on a free port; example.com with the app's mailbox, ann's and the catch-all's; example.org with team's.
static SurlServerOptions BuildServerOptions(string scenario)
{
    var options = new SurlServerOptions { ListenUrls = { "smtp://127.0.0.1:0" } };
    options.MailDomains.Add("example.com");
    options.MailDomains.Add("example.org");
    options.Mailboxes.Add("app@example.com:apppass");
    options.Mailboxes.Add("ann@example.com:annpass");
    options.Mailboxes.Add("catchall@example.com:catchpass");
    options.Mailboxes.Add("team@example.org:teampass");
    options.MailAliases.Add("support@example.com=ann@example.com");

    bool hasCatchAll = scenario != "no-catch-all";
    if (hasCatchAll)
    {
        options.MailCatchAlls.Add("example.com=catchall@example.com");
    }

    bool hasSecondCatchAll = scenario == "twice";
    if (hasSecondCatchAll)
    {
        options.MailCatchAlls.Add("example.com=ann@example.com");
    }

    return options;
}

// What the app sends in each case: the envelope recipients and the To header.
static AppMail[] MailToSendFor(string scenario)
{
    return scenario switch
    {
        "letter-case" => [new(["Ann@Example.COM"], "Ann@Example.COM")],
        "alias" => [new(["support@example.com"], "support@example.com")],
        "other-domain" => [new(["stray@example.org", "team@example.org"], "stray@example.org, team@example.org")],
        "envelope-only" => [new(["jo@example.com"], "ann@example.com")],
        "outside" => [new(["someone@example.net"], "someone@example.net")],
        _ =>
        [
            new(["anne@example.com"], "anne@example.com"),
            new(["bob.smith@example.com"], "bob.smith@example.com"),
            new(["ann@example.com"], "ann@example.com"),
        ],
    };
}

// Whose delivery comes last.
static string LastDeliveryMailboxFor(string scenario)
{
    return scenario switch
    {
        "other-domain" => "team@example.org",
        "envelope-only" => "catchall@example.com",
        _ => "ann@example.com",
    };
}

static async Task<bool> SendAsAppAsync(CurlClient client, string smtpUrl, AppMail mail)
{
    string message = $"From: app@example.com\r\nTo: {mail.ToHeader}\r\nSubject: Welcome\r\n\r\nYour account is ready.\r\n";
    var send = new CurlRequest(HttpMethod.Put, smtpUrl + "example.com")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "app@example.com", Password = "apppass" },
        Mail = new CurlMailOptions { MailFrom = "app@example.com", MailRecipients = mail.Recipients },
        Body = CurlContent.FromStream(new MemoryStream(Encoding.ASCII.GetBytes(message))),
    };
    string recipientList = string.Join(", ", mail.Recipients);
    try
    {
        CurlResponse sent = await client.SendAsync(send, CancellationToken.None);
        await sent.Body.DisposeAsync();
        Console.WriteLine($"sent to {recipientList}: {sent.StatusCode}");
        return true;
    }
    catch (CurlException refused)
    {
        Console.WriteLine($"sent to {recipientList}: curl error {(int)refused.Code}, {refused.Message}");
        return false;
    }
}

static async Task<string> ReadToHeaderAsync(SurlServer server, long uid)
{
    SurlMailMessage read = await server.Mail.ReadMessageAsync("catchall@example.com", "INBOX", uid);
    return Encoding.ASCII.GetString(read.Bytes.Span)
        .Split("\r\n")
        .First(header => header.StartsWith("To: "));
}

record AppMail(string[] Recipients, string ToHeader);
