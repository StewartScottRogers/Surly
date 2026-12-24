// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that an app reports the one recipient whose address the server refuses, and still delivers to
// the others: an in-process Surl server fails the RCPT for one address, the app sends one notice to
// three people with SmtpClient, and the test reads what was reported and what each mailbox holds.
// Run: dotnet run fail-one.cs [-- <case>]
//   (no argument)  bob's address is refused 550; ann and cy are accepted
//   two            bob's and cy's are refused
//   temporary      bob's is refused 451, try later
//   only           the notice goes to bob alone
//   unaffected     the notice goes to ann and cy, and the rule never acts
//   log            the server's log lines for the refusal and the stored message
//   curl           the same notice sent with Curl.Api, which abandons it, then with MailRecipientAllowFails
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "one";

// SMTP on a free port for example.com, a mailbox for the app and one for each person.
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "smtp://127.0.0.1:0" },
    AllowPlaintextAuthentication = true,
    RecordExchanges = true,
    Log = serverLog,
    LogLevel = LogLevel.Verbose,
};
options.MailDomains.Add("example.com");
string[] mailboxNames = ["app", "ann", "bob", "cy"];
foreach (string name in mailboxNames)
{
    options.Mailboxes.Add($"{name}@example.com:{name}pass");
}

// The fault: RCPT for bob's address (the path key of the rule is the recipient) answered with an error.
string refusalReply = scenario == "temporary" ? "451 4.3.0 try later" : "550 5.1.1 mailbox unavailable";
string[] refusedAddresses = scenario == "two" ? ["bob@example.com", "cy@example.com"] : ["bob@example.com"];
foreach (string refusedAddress in refusedAddresses)
{
    options.Faults.Add(SurlFault.ProtocolError(refusalReply) with { Scheme = "smtp", Command = "RCPT", Path = refusedAddress });
}

await using SurlServer server = await SurlServer.StartAsync(options);

// Who the notice goes to, and how many deliveries the test waits for.
string[] recipients = scenario switch
{
    "only" => ["bob@example.com"],
    "unaffected" => ["ann@example.com", "cy@example.com"],
    _ => ["ann@example.com", "bob@example.com", "cy@example.com"],
};
int expectedDeliveries = scenario switch
{
    "only" or "temporary" or "curl" => 0,
    "two" => 1,
    _ => recipients.Count(address => address != "bob@example.com"),
};

// Delivery is asynchronous: every delivery is an event, and the wait for them has a bound.
SemaphoreSlim deliveryArrived = new(0);
using IDisposable watching = server.OnEvent(
    new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail },
    (storeChanged, cancellationToken) =>
    {
        deliveryArrived.Release();
        return ValueTask.CompletedTask;
    });

if (scenario == "curl")
{
    return await SendWithCurlApiAsync();
}

// The app: SmtpClient with the notice for everyone, logged in as app@example.com.
using var app = new SmtpClient(server.BoundUrls[0].Host, server.BoundUrls[0].Port)
{
    Credentials = new NetworkCredential("app@example.com", "apppass"),
};
var notice = new MailMessage
{
    From = new MailAddress("app@example.com"),
    Subject = "Maintenance on Saturday",
    Body = "The system is down from 02:00 to 04:00.",
};
foreach (string address in recipients)
{
    notice.To.Add(address);
}

SendAndPrintWhatWasReported(app, notice);

bool haveDeliveriesArrived = await HaveDeliveriesArrivedAsync(expectedDeliveries);
if (!haveDeliveriesArrived)
{
    Console.WriteLine("no delivery within 10 s");
    return 1;
}

await PrintWhatEachMailboxHoldsAsync();
if (scenario == "log")
{
    PrintLoggedRefusalsAndStores();
}

if (scenario == "unaffected")
{
    int faultEventCount = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.FaultApplied }).Count;
    Console.WriteLine($"fault events: {faultEventCount}");
}

return 0;

static void SendAndPrintWhatWasReported(SmtpClient smtpClient, MailMessage message)
{
    try
    {
        smtpClient.Send(message);
        Console.WriteLine("sent to everyone");
    }
    catch (SmtpFailedRecipientsException failedRecipients)
    {
        foreach (SmtpFailedRecipientException failed in failedRecipients.InnerExceptions)
        {
            Console.WriteLine($"reported: {failed.FailedRecipient} {failed.StatusCode}");
        }
    }
    catch (SmtpFailedRecipientException failed)
    {
        Console.WriteLine($"reported: {failed.FailedRecipient} {failed.StatusCode}: {failed.Message}");
    }
    catch (SmtpException failed)
    {
        Console.WriteLine($"reported: {failed.GetType().Name} {failed.StatusCode}: {failed.Message}");
    }
}

// The same notice as one envelope with Curl.Api: first as curl sends it, then with MailRecipientAllowFails.
async Task<int> SendWithCurlApiAsync()
{
    await using CurlClient client = CurlClient.Create();
    bool[] allowFailsSettings = [false, true];
    foreach (bool shouldAllowFails in allowFailsSettings)
    {
        var request = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}example.com")
        {
            Authentication = new CurlAuthenticationOptions { UserName = "app@example.com", Password = "apppass" },
            Mail = new CurlMailOptions { MailFrom = "app@example.com", MailRecipients = recipients, MailRecipientAllowFails = shouldAllowFails },
            Body = CurlContent.FromStream(new MemoryStream(Encoding.ASCII.GetBytes(NoticeText(recipients)))),
        };
        bool wasDeliveredInTime = await SendOnceWithCurlApiAsync(client, request, shouldAllowFails);
        if (!wasDeliveredInTime)
        {
            Console.WriteLine("no delivery within 10 s");
            return 1;
        }
    }

    await PrintWhatEachMailboxHoldsAsync();
    return 0;
}

// Answers false only when an accepted send's two deliveries do not arrive in time.
async Task<bool> SendOnceWithCurlApiAsync(CurlClient client, CurlRequest request, bool shouldAllowFails)
{
    try
    {
        CurlResponse sent = await client.SendAsync(request, CancellationToken.None);
        await sent.Body.DisposeAsync();
        Console.WriteLine($"allow fails {shouldAllowFails}: SMTP {sent.StatusCode}");
        return await HaveDeliveriesArrivedAsync(2);
    }
    catch (CurlException refused)
    {
        Console.WriteLine($"allow fails {shouldAllowFails}: curl error {(int)refused.Code} {refused.Code}: {refused.Message}");
        await PrintWhatEachMailboxHoldsAsync();
        return true;
    }
}

async Task<bool> HaveDeliveriesArrivedAsync(int count)
{
    for (int delivery = 0; delivery < count; delivery++)
    {
        bool hasArrived = await deliveryArrived.WaitAsync(TimeSpan.FromSeconds(10));
        if (!hasArrived)
        {
            return false;
        }
    }

    return true;
}

// What each person's mailbox holds, read from the store with no client.
async Task PrintWhatEachMailboxHoldsAsync()
{
    string[] owners = ["ann@example.com", "bob@example.com", "cy@example.com"];
    foreach (string owner in owners)
    {
        SurlMessagePage inbox = await server.Mail.ListMessagesAsync(owner, "INBOX");
        Console.WriteLine($"{owner} holds {inbox.Messages.Count}");
    }
}

void PrintLoggedRefusalsAndStores()
{
    string logText = serverLog.ToString();
    int refusalCount = Regex.Matches(logText, "RCPT answered with the chosen error of fault rule f\\d; nothing was stored.").Count;
    Console.WriteLine($"refusals logged: {refusalCount}");
    int storedCount = Regex.Matches(logText, "Message stored: \\d+ bytes for 2 recipients").Count;
    Console.WriteLine($"stored logged: {storedCount}");
}

static string NoticeText(string[] addresses) =>
    $"From: app@example.com\r\nTo: {string.Join(", ", addresses)}\r\nSubject: Maintenance on Saturday\r\n\r\nThe system is down from 02:00 to 04:00.\r\n";
