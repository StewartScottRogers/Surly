// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that collects every mail delivered while the app runs: a callback on the in-process Surl
// server's delivery events reads each new message into a list, and the test asserts on the list.
// Run: dotnet run collect-mail.cs [-- <case>]
//   (no argument)  the app sends three order confirmations, to ann, bob and ann
//   alias          the app sends one mail to team@example.com, an alias for ann and bob
//   unknown        the app sends one mail to nobody@example.com, an address with no mailbox
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "orders";

// SMTP for example.com: the app's mailbox, two customers, and team@ as an alias for both.
var options = new SurlServerOptions { ListenUrls = { "smtp://127.0.0.1:0" } };
options.MailDomains.Add("example.com");
options.Mailboxes.Add("app@example.com:apppass");
options.Mailboxes.Add("ann@example.com:annpass");
options.Mailboxes.Add("bob@example.com:bobpass");
options.MailAliases.Add("team@example.com=ann@example.com,bob@example.com");
await using SurlServer server = await SurlServer.StartAsync(options);

(string Recipient, string Subject)[] mailsToSend = MailsTheAppSends(scenario);
int expectedDeliveryCount = scenario == "alias" ? 2 : mailsToSend.Length;

// The collector: one entry per delivery, read from the store as it happens.
var collectedDeliveries = new List<string>();
var allDelivered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
using IDisposable collecting = server.OnEvent(
    new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail },
    CollectDeliveryAsync);

await SendMailsAsTheAppAsync();

// The test: wait, at most two seconds, for the collector to hold what it expects, then assert on it.
Task firstToFinish = await Task.WhenAny(allDelivered.Task, Task.Delay(TimeSpan.FromSeconds(2)));
bool isComplete = firstToFinish == allDelivered.Task;
lock (collectedDeliveries)
{
    string lateNote = isComplete ? "" : " within 2 s";
    Console.WriteLine($"collected {collectedDeliveries.Count} of {expectedDeliveryCount}{lateNote}:");
    foreach (string delivery in collectedDeliveries)
    {
        Console.WriteLine($"  {delivery}");
    }
}

return isComplete ? 0 : 1;

// What the app will send in each scenario.
(string Recipient, string Subject)[] MailsTheAppSends(string scenarioName)
{
    return scenarioName switch
    {
        "alias" => [("team@example.com", "Stock count on Friday")],
        "unknown" => [("nobody@example.com", "Order 1004 confirmed")],
        _ =>
        [
            ("ann@example.com", "Order 1001 confirmed"),
            ("bob@example.com", "Order 1002 confirmed"),
            ("ann@example.com", "Order 1003 confirmed"),
        ],
    };
}

async ValueTask CollectDeliveryAsync(SurlEvent surlEvent, CancellationToken cancellationToken)
{
    var change = (StoreChangedEvent)surlEvent;
    if (change.Change != StoreChangeName.Delivered)
    {
        return;
    }

    (string owner, string mailbox, uint uid) = ParseMessageName(change.Name);
    SurlMailMessage message = await server.Mail.ReadMessageAsync(owner, mailbox, uid, cancellationToken);
    string subjectLine = Encoding.ASCII.GetString(message.Bytes.Span)
        .Split("\r\n")
        .First(line => line.StartsWith("Subject: "));
    lock (collectedDeliveries)
    {
        collectedDeliveries.Add($"{owner} {mailbox} UID {uid}: {subjectLine}");
        if (collectedDeliveries.Count == expectedDeliveryCount)
        {
            allDelivered.TrySetResult();
        }
    }
}

// A delivered message's name reads owner/mailbox/;UID=n, e.g. ann@example.com/INBOX/;UID=1.
(string Owner, string Mailbox, uint Uid) ParseMessageName(string messageName)
{
    int ownerEnd = messageName.IndexOf('/');
    int mailboxEnd = messageName.IndexOf("/;UID=", StringComparison.Ordinal);
    int uidStart = messageName.LastIndexOf('=') + 1;

    string owner = messageName[..ownerEnd];
    string mailbox = messageName[(ownerEnd + 1)..mailboxEnd];
    uint uid = uint.Parse(messageName[uidStart..]);
    return (owner, mailbox, uid);
}

// The app runs: it sends each mail over SMTP with Curl.Api.
async Task SendMailsAsTheAppAsync()
{
    await using CurlClient client = CurlClient.Create();
    foreach ((string recipient, string subject) in mailsToSend)
    {
        string messageText = $"From: app@example.com\r\nTo: {recipient}\r\nSubject: {subject}\r\n\r\nThank you.\r\n";
        var send = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}example.com")
        {
            Authentication = new CurlAuthenticationOptions { UserName = "app@example.com", Password = "apppass" },
            Mail = new CurlMailOptions { MailFrom = "app@example.com", MailRecipients = [recipient] },
            Body = CurlContent.FromStream(new MemoryStream(Encoding.ASCII.GetBytes(messageText))),
        };
        CurlResponse sent = await client.SendAsync(send, CancellationToken.None);
        await sent.Body.DisposeAsync();
        Console.WriteLine($"app sent to {recipient}: SMTP {sent.StatusCode}");
    }
}
