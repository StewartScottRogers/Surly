// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of an app that sends one notice to several people: an in-process Surl server takes it,
// the app sends with Curl.Api, and the test waits for the deliveries and checks each mailbox in the
// server's store with Mail.ListMessagesAsync.
// Run: dotnet run send-notice.cs [-- <case>]
//   (no argument)  one message to Ann, Bob and Cy
//   header         the To field of Bob's copy
//   log            the server's log line for the stored message
//   login          the server's log line for the app's login
//   refused        Dee and Carol, who is outside the domain
//   refused-none   the same, and what Dee holds afterwards
//   allowfails     Fay and Carol, with MailRecipientAllowFails
//   unknown        Gus and an address in the domain that is no mailbox
//   twice          Hal twice and Ivy once
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Collections.Concurrent;
using System.Text;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

string caseName = args.Length > 0 ? args[0] : "three";

// SMTP on a free port for example.com: the app's mailbox and one for each person who might be named.
var serverLog = new StringWriter();
await using SurlServer server = await SurlServer.StartAsync(CreateServerOptions(serverLog));

RecipientPlan plan = ChooseRecipients(caseName);

// Delivery is asynchronous: every delivery is an event, and the program waits for the last one, with a bound.
var deliveredMailboxes = new ConcurrentQueue<string>();
var lastDelivery = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
var mailDeliveries = new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail };
using IDisposable watching = server.OnEvent(mailDeliveries, (serverEvent, cancellationToken) =>
{
    string mailboxName = ((StoreChangedEvent)serverEvent).Name;
    deliveredMailboxes.Enqueue(mailboxName);
    if (IsMailboxOf(plan.LastToBeFilled, mailboxName))
    {
        lastDelivery.TrySetResult();
    }

    return ValueTask.CompletedTask;
});

await using CurlClient client = CurlClient.Create();
await SendNoticeAsync(client, server, plan);

bool isDeliveryExpected = plan.LastToBeFilled is not null;
if (isDeliveryExpected)
{
    bool hasLastArrived = await HasCompletedWithinAsync(lastDelivery.Task, TimeSpan.FromSeconds(10));
    if (!hasLastArrived)
    {
        Console.WriteLine($"no delivery to {plan.LastToBeFilled} within 10 s");
        return 1;
    }

    Console.WriteLine($"delivered: {string.Join(", ", deliveredMailboxes.Order())}");
}

// The test: what each mailbox holds, read from the store with no client.
switch (caseName)
{
    case "header":
        Console.WriteLine(await ReadToFieldAsync(server, "bob@example.com"));
        break;
    case "log":
        int storedLineCount = await CountStoredLinesAsync(serverLog);
        Console.WriteLine($"stored once for 3 recipients: {storedLineCount}");
        break;
    case "login":
        // The login is logged before the server answers it, so the line is there once the send is over.
        Console.WriteLine(Regex.Match(serverLog.ToString(), @"Login accepted: \S+ \S+").Value);
        break;
    case "refused":
        break;
    case "refused-none":
        await ReportWhatEachHoldsAsync(server, ["dee@example.com"]);
        break;
    case "allowfails" or "unknown":
        await ReportWhatEachHoldsAsync(server, [plan.Recipients[0]]);
        break;
    case "twice":
        await ReportWhatEachHoldsAsync(server, ["hal@example.com", "ivy@example.com"]);
        break;
    default:
        await ReportWhatEachHoldsAsync(server, plan.Recipients);
        break;
}

return 0;

static SurlServerOptions CreateServerOptions(StringWriter serverLog)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "smtp://127.0.0.1:0" },
        Log = serverLog,
        LogLevel = LogLevel.Verbose,
    };
    options.MailDomains.Add("example.com");
    string[] people = ["app", "ann", "bob", "cy", "dee", "fay", "gus", "hal", "ivy"];
    foreach (string name in people)
    {
        options.Mailboxes.Add($"{name}@example.com:{name}pass");
    }

    return options;
}

// Who the app names, and which mailbox is the last one to be filled (none, when the send is refused).
static RecipientPlan ChooseRecipients(string caseName) => caseName switch
{
    "refused" or "refused-none" => new(["dee@example.com", "carol@elsewhere.org"], LastToBeFilled: null, ShouldAllowRefusedRecipients: false),
    "allowfails" => new(["fay@example.com", "carol@elsewhere.org"], "fay@example.com", ShouldAllowRefusedRecipients: true),
    "unknown" => new(["gus@example.com", "nobody@example.com"], "gus@example.com", ShouldAllowRefusedRecipients: false),
    "twice" => new(["hal@example.com", "hal@example.com", "ivy@example.com"], "ivy@example.com", ShouldAllowRefusedRecipients: false),
    _ => new(["ann@example.com", "bob@example.com", "cy@example.com"], "cy@example.com", ShouldAllowRefusedRecipients: false),
};

// An event names the mailbox, then the folder and UID: ann@example.com/INBOX/;UID=1.
static bool IsMailboxOf(string? owner, string mailboxName)
{
    if (owner is null)
    {
        return false;
    }

    return mailboxName.StartsWith(owner + "/");
}

// The app: one message, one envelope with every recipient, logged in as app@example.com.
static async Task SendNoticeAsync(CurlClient client, SurlServer server, RecipientPlan plan)
{
    byte[] notice = Encoding.ASCII.GetBytes(
        "From: app@example.com\r\nTo: ann@example.com\r\nSubject: Maintenance on Saturday\r\n\r\nThe system is down from 02:00 to 04:00.\r\n");
    var send = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}example.com")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "app@example.com", Password = "apppass" },
        Mail = new CurlMailOptions
        {
            MailFrom = "app@example.com",
            MailRecipients = plan.Recipients,
            MailRecipientAllowFails = plan.ShouldAllowRefusedRecipients,
        },
        Body = CurlContent.FromStream(new MemoryStream(notice)),
    };

    try
    {
        CurlResponse sent = await client.SendAsync(send, CancellationToken.None);
        await sent.Body.DisposeAsync();
        Console.WriteLine($"SMTP {sent.StatusCode}");
    }
    catch (CurlException refused)
    {
        Console.WriteLine($"refused: curl error {(int)refused.Code} {refused.Code}: {refused.Message}");
    }
}

static async Task<bool> HasCompletedWithinAsync(Task task, TimeSpan bound)
{
    Task firstToFinish = await Task.WhenAny(task, Task.Delay(bound));
    return firstToFinish == task;
}

static async Task<string> ReadToFieldAsync(SurlServer server, string owner)
{
    SurlMailMessage copy = await server.Mail.ReadMessageAsync(owner, "INBOX", 1);
    string text = Encoding.ASCII.GetString(copy.Bytes.Span);
    return text
        .Split("\r\n")
        .First(line => line.StartsWith("To: "));
}

// The log line can trail the delivery by a moment: look again until it is there, for up to 10 s.
static async Task<int> CountStoredLinesAsync(StringWriter serverLog)
{
    const string storedLine = @"Message stored: \d+ bytes for 3 recipients";
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (!Regex.IsMatch(serverLog.ToString(), storedLine) && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
    }

    return Regex.Matches(serverLog.ToString(), storedLine).Count;
}

static async Task ReportWhatEachHoldsAsync(SurlServer server, IEnumerable<string> owners)
{
    foreach (string owner in owners)
    {
        SurlMessagePage inbox = await server.Mail.ListMessagesAsync(owner, "INBOX");
        Console.WriteLine($"{owner} holds {inbox.Messages.Count}");
    }
}

record RecipientPlan(string[] Recipients, string? LastToBeFilled, bool ShouldAllowRefusedRecipients);
