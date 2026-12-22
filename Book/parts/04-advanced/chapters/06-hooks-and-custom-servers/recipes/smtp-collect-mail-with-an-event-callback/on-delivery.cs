// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that reacts the moment mail is delivered: OnEvent registers a callback on the in-process Surl
// server's mail store, the app sends over SMTP with Curl.Api, and the callback runs for each delivery
// with no polling. Each case shows one thing a callback can do.
// Run: dotnet run on-delivery.cs [-- <case>]
//   (no argument)  one mail to ann: the callback reads the event and the message
//   filter         a query with Name set: mail to bob and then to ann, and the callback sees ann's only
//   dispose        the callback is disposed, and a later delivery does not reach it
//   two            two callbacks on the same query, each called for every delivery
//   order          three mails to ann: the callback runs in delivery order
//   kinds          the other changes to the store a callback is told about: Seeded and Reset
//   react          the callback itself delivers a reply into the sender's mailbox
//   throws         a callback that throws: the delivery and the other callbacks are not affected
//   unknown        mail to an address with no mailbox: no delivery, no event
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Collections.Concurrent;
using System.Text;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "one";

// SMTP for example.com: the app's mailbox, ann's, bob's and the support desk's.
var options = new SurlServerOptions { ListenUrls = { "smtp://127.0.0.1:0" } };
options.MailDomains.Add("example.com");
foreach (string name in new[] { "app", "ann", "bob", "support" })
{
    options.Mailboxes.Add($"{name}@example.com:{name}pass");
}

await using SurlServer server = await SurlServer.StartAsync(options);

// The callback: it runs for every event the query matches, off the serving path, one at a time, in order.
var callbackLines = new ConcurrentQueue<string>();
var callbackRuns = new SemaphoreSlim(0);
var mailStoreChanges = new SurlEventQuery
{
    Kind = SurlEventKind.StoreChanged,
    Store = StoreKind.Mail,
    Name = MailboxToWatch(scenario),
};
IDisposable firstCallback = server.OnEvent(mailStoreChanges, RecordingCallback(""));
IDisposable? secondCallback = scenario == "two"
    ? server.OnEvent(mailStoreChanges, RecordingCallback("again: "))
    : null;

// A witness for the dispose case, and a callback that fails for the throws case; neither is the test's own.
var witnessRuns = new SemaphoreSlim(0);
using IDisposable witness = server.OnEvent(mailStoreChanges, (surlEvent, cancellationToken) =>
{
    witnessRuns.Release();
    return ValueTask.CompletedTask;
});
using IDisposable? failingCallback = scenario == "throws"
    ? server.OnEvent(mailStoreChanges, (surlEvent, cancellationToken) => throw new InvalidOperationException("the callback failed"))
    : null;

// The app.
await using CurlClient client = CurlClient.Create();

Task<bool> scenarioRun = scenario switch
{
    "filter" => SendToBobThenToAnnAsync(),
    "dispose" => DisposeTheCallbackBetweenTwoDeliveriesAsync(),
    "two" => SendOneMailToTwoCallbacksAsync(),
    "order" => SendThreeMailsInOrderAsync(),
    "kinds" => SeedAMessageThenResetAsync(),
    "react" => WriteToTheSupportDeskAsync(),
    "throws" => SendTwoMailsBesideAFailingCallbackAsync(),
    "unknown" => SendToAnAddressWithNoMailboxAsync(),
    _ => SendOneMailToAnnAsync(),
};
bool didEveryCallbackRun = await scenarioRun;

secondCallback?.Dispose();
firstCallback.Dispose();
foreach (string line in callbackLines)
{
    Console.WriteLine($"callback: {line}".TrimEnd());
}

if (scenario == "react")
{
    SurlMessagePage appInbox = await server.Mail.ListMessagesAsync("app@example.com", "INBOX");
    Console.WriteLine($"app holds {appInbox.Messages.Count}");
}

if (scenario == "dispose")
{
    Console.WriteLine($"callback ran {callbackLines.Count} time(s)");
}

if (!didEveryCallbackRun)
{
    Console.WriteLine("no callback within 10 s");
    return 1;
}

return 0;

// Name narrows the query to one mailbox: Ann's for the filter case, and the support desk's for the react
// case, so the callback does not react to its own reply.
static string? MailboxToWatch(string scenario) => scenario switch
{
    "filter" => "ann@example.com",
    "react" => "support@example.com",
    _ => null,
};

// The label tells two callbacks on the same query apart.
Func<SurlEvent, CancellationToken, ValueTask> RecordingCallback(string label)
{
    return (surlEvent, cancellationToken) => RecordTheChangeAsync(label, surlEvent, cancellationToken);
}

async ValueTask RecordTheChangeAsync(string label, SurlEvent surlEvent, CancellationToken cancellationToken)
{
    var change = (StoreChangedEvent)surlEvent;
    string line = $"{label}{change.Change} {change.Name}";
    if (change.Change == StoreChangeName.Delivered)
    {
        line += await DescribeTheDeliveryAsync(change, cancellationToken);
    }

    callbackLines.Enqueue(line);
    callbackRuns.Release();
}

async Task<string> DescribeTheDeliveryAsync(StoreChangedEvent delivery, CancellationToken cancellationToken)
{
    SurlMailMessage message = await ReadTheDeliveredMessageAsync(delivery.Name, cancellationToken);
    string subjectLine = SubjectLineOf(message);
    bool doBytesMatch = delivery.ByteCount == message.Bytes.Length;
    string byteComparison = doBytesMatch ? "bytes match the stored message" : "bytes differ";
    string exchange = delivery.ExchangeId is null ? "none" : "recorded";
    if (scenario == "react")
    {
        await AcknowledgeToTheAppAsync(subjectLine, cancellationToken);
    }

    return $", {byteComparison}, exchange {exchange}, {subjectLine}";
}

// The event's name is the owner, the mailbox and the UID: ann@example.com/INBOX/;UID=1.
async Task<SurlMailMessage> ReadTheDeliveredMessageAsync(string eventName, CancellationToken cancellationToken)
{
    string owner = eventName[..eventName.IndexOf('/')];
    uint uid = uint.Parse(eventName[(eventName.LastIndexOf('=') + 1)..]);
    return await server.Mail.ReadMessageAsync(owner, "INBOX", uid, cancellationToken);
}

static string SubjectLineOf(SurlMailMessage message)
{
    string text = Encoding.ASCII.GetString(message.Bytes.Span);
    return text
        .Split("\r\n")
        .First(line => line.StartsWith("Subject: "));
}

// A reaction: the callback delivers an acknowledgement into the sender's own mailbox.
async Task AcknowledgeToTheAppAsync(string subjectLine, CancellationToken cancellationToken)
{
    string subject = subjectLine["Subject: ".Length..];
    string reply = $"From: support@example.com\r\nTo: app@example.com\r\nSubject: Re: {subject}\r\n\r\nWe have it.\r\n";
    await server.Mail.DeliverAsync("app@example.com", Encoding.ASCII.GetBytes(reply), cancellationToken);
}

async Task SendFromTheAppAsync(string to, string subject)
{
    string message = $"From: app@example.com\r\nTo: {to}\r\nSubject: {subject}\r\n\r\nHello.\r\n";
    var request = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}example.com")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "app@example.com", Password = "apppass" },
        Mail = new CurlMailOptions { MailFrom = "app@example.com", MailRecipients = [to] },
        Body = CurlContent.FromStream(new MemoryStream(Encoding.ASCII.GetBytes(message))),
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await response.Body.DisposeAsync();
    Console.WriteLine($"app sent to {to}: SMTP {response.StatusCode}");
}

// Each wait has a bound, so a missing mail fails the test instead of hanging it.
static async Task<bool> WaitForRunsAsync(SemaphoreSlim runs, int expectedRuns)
{
    for (int run = 0; run < expectedRuns; run++)
    {
        bool hasRun = await runs.WaitAsync(TimeSpan.FromSeconds(10));
        if (!hasRun)
        {
            return false;
        }
    }

    return true;
}

async Task<bool> SendOneMailToAnnAsync()
{
    await SendFromTheAppAsync("ann@example.com", "Order 1042 has shipped");
    return await WaitForRunsAsync(callbackRuns, 1);
}

async Task<bool> SendToBobThenToAnnAsync()
{
    await SendFromTheAppAsync("bob@example.com", "For Bob");
    await SendFromTheAppAsync("ann@example.com", "For Ann");
    return await WaitForRunsAsync(callbackRuns, 1);
}

async Task<bool> DisposeTheCallbackBetweenTwoDeliveriesAsync()
{
    await SendFromTheAppAsync("ann@example.com", "Before");
    bool didCallbackRun = await WaitForRunsAsync(callbackRuns, 1);
    firstCallback.Dispose();
    await SendFromTheAppAsync("ann@example.com", "After");

    // The delivery happened all the same: the witness, a callback that was not disposed, hears both.
    bool didWitnessHearBoth = didCallbackRun && await WaitForRunsAsync(witnessRuns, 2);
    Console.WriteLine($"witness heard 2 deliveries: {didWitnessHearBoth}");
    return didWitnessHearBoth;
}

async Task<bool> SendOneMailToTwoCallbacksAsync()
{
    await SendFromTheAppAsync("ann@example.com", "Hello");
    return await WaitForRunsAsync(callbackRuns, 2);
}

async Task<bool> SendThreeMailsInOrderAsync()
{
    await SendFromTheAppAsync("ann@example.com", "First");
    await SendFromTheAppAsync("ann@example.com", "Second");
    await SendFromTheAppAsync("ann@example.com", "Third");
    return await WaitForRunsAsync(callbackRuns, 3);
}

async Task<bool> SeedAMessageThenResetAsync()
{
    await server.Mail.DeliverAsync("ann@example.com", Encoding.ASCII.GetBytes("Subject: Seeded\r\n\r\nHello.\r\n"));
    await server.ResetAsync();
    return await WaitForRunsAsync(callbackRuns, 2);
}

async Task<bool> WriteToTheSupportDeskAsync()
{
    await SendFromTheAppAsync("support@example.com", "Help with my order");
    return await WaitForRunsAsync(callbackRuns, 1);
}

async Task<bool> SendTwoMailsBesideAFailingCallbackAsync()
{
    await SendFromTheAppAsync("ann@example.com", "First");
    await SendFromTheAppAsync("ann@example.com", "Second");
    return await WaitForRunsAsync(callbackRuns, 2);
}

// No callback is expected here, so the case passes either way and the line shows what happened.
async Task<bool> SendToAnAddressWithNoMailboxAsync()
{
    await SendFromTheAppAsync("nobody@example.com", "To nobody");
    bool didCallbackRun = await callbackRuns.WaitAsync(TimeSpan.FromSeconds(2));
    Console.WriteLine($"a callback within 2 s: {didCallbackRun}");
    return true;
}
