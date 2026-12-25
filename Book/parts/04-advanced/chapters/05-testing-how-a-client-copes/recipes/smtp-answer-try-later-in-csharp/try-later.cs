// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of what a mailer does when the server answers a recipient command 451, try later: an
// in-process Surl server answers the first RCPT, or the first two, with that temporary error, the
// app sends with Curl.Api, and the test reads what the store holds.
// Run: dotnet run try-later.cs [-- <case>]
//   (no argument)  the first RCPT is answered 451; the same send again is accepted
//   received       the same, and the EHLO name in the stored message's Received line
//   log            the same, and the server's log lines for the refusal and the stored message
//   abandon        two recipients, the first RCPT refused (one of two answers): the message is abandoned
//   allowfails     the same send with MailRecipientAllowFails (the second answer): bob alone gets it
//   spent          then a plain send to ann, the rule spent
//   bad-reply      a rule whose reply is a code with no text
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

string scenario = args.Length > 0 ? args[0] : "retry";
bool isRefusedTwice = scenario is "abandon" or "allowfails" or "spent";

// SMTP on a free port for example.com, the app's mailbox and one each for ann and bob, and one fault rule on RCPT.
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "smtp://127.0.0.1:0" },
    Log = serverLog,
    LogLevel = LogLevel.Verbose,
};
options.MailDomains.Add("example.com");
options.Mailboxes.Add("app@example.com:apppass");
options.Mailboxes.Add("ann@example.com:annpass");
options.Mailboxes.Add("bob@example.com:bobpass");
string tryLaterReply = scenario == "bad-reply" ? "451" : "451 4.3.0 try later";
int refusalCount = isRefusedTwice ? 2 : 1;
options.Faults.Add(SurlFault.ProtocolError(tryLaterReply) with { Scheme = "smtp", Command = "RCPT", Times = refusalCount });

try
{
    await using SurlServer server = await SurlServer.StartAsync(options);
    return await RunTheTestAsync(server);
}
catch (SurlServerStartException refused)
{
    Console.WriteLine($"start refused: {refused.ExitCode}: {refused.Lines[0]}");
    return 0;
}

async Task<int> RunTheTestAsync(SurlServer server)
{
    // Delivery is asynchronous: every delivery is an event, and a wait for the next one has a bound.
    var deliveries = new ConcurrentQueue<string>();
    SemaphoreSlim deliveryArrived = new(0);
    using IDisposable watching = server.OnEvent(
        new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail },
        (serverEvent, cancellationToken) =>
        {
            deliveries.Enqueue(((StoreChangedEvent)serverEvent).Name);
            deliveryArrived.Release();
            return ValueTask.CompletedTask;
        });

    await using CurlClient client = CurlClient.Create();

    string[] annOnly = ["ann@example.com"];
    string[] annAndBob = ["ann@example.com", "bob@example.com"];
    bool wasDelivered = true;
    switch (scenario)
    {
        case "abandon":
            await SendAsync("first", annAndBob);
            break;
        case "allowfails":
            await SendAsync("first", annAndBob);
            wasDelivered = await SendAsync("second", annAndBob, shouldAllowFailedRecipients: true);
            break;
        case "spent":
            await SendAsync("first", annAndBob);
            await SendAsync("second", annAndBob, shouldAllowFailedRecipients: true);
            wasDelivered = await SendAsync("third", annOnly);
            break;
        default:
            await SendAsync("first", annOnly);
            wasDelivered = await SendAsync("second", annOnly);
            break;
    }

    if (!wasDelivered)
    {
        Console.WriteLine("no delivery within 10 s");
        return 1;
    }

    await PrintTheRuleAndTheStoreAsync();

    if (scenario == "received")
    {
        await PrintTheReceivedLineAsync();
    }

    if (scenario == "log")
    {
        await PrintWhatTheServerLoggedAsync();
    }

    return 0;

    // The app: one message, logged in as app@example.com; the EHLO name is the URL's path.
    async Task<bool> SendAsync(string ehloName, string[] recipients, bool shouldAllowFailedRecipients = false)
    {
        byte[] message = Encoding.ASCII.GetBytes(
            "From: app@example.com\r\nTo: ann@example.com\r\nSubject: Order 1042 has shipped\r\n\r\nYour order is on its way.\r\n");
        var send = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}{ehloName}")
        {
            Authentication = new CurlAuthenticationOptions { UserName = "app@example.com", Password = "apppass" },
            Mail = new CurlMailOptions
            {
                MailFrom = "app@example.com",
                MailRecipients = recipients,
                MailRecipientAllowFails = shouldAllowFailedRecipients,
            },
            Body = CurlContent.FromStream(new MemoryStream(message)),
        };

        try
        {
            CurlResponse sent = await client.SendAsync(send, CancellationToken.None);
            await sent.Body.DisposeAsync();
            Console.WriteLine($"{ehloName}: SMTP {sent.StatusCode}");
            return await deliveryArrived.WaitAsync(TimeSpan.FromSeconds(10));
        }
        catch (CurlException refused)
        {
            Console.WriteLine($"{ehloName}: refused, curl error {(int)refused.Code} {refused.Code}: {refused.Message}");
            return true;
        }
    }

    // The test: the rule and the store, read with no client.
    async Task PrintTheRuleAndTheStoreAsync()
    {
        SurlFaultRule rule = server.Faults.List()[0];
        Console.WriteLine($"rule {rule.Id} remaining: {rule.Remaining}");
        Console.WriteLine($"ann@example.com holds {await CountMessagesAsync("ann@example.com")}");
        if (isRefusedTwice)
        {
            Console.WriteLine($"bob@example.com holds {await CountMessagesAsync("bob@example.com")}");
        }
    }

    async Task<int> CountMessagesAsync(string owner)
    {
        SurlMessagePage inbox = await server.Mail.ListMessagesAsync(owner, "INBOX");
        return inbox.Messages.Count;
    }

    async Task PrintTheReceivedLineAsync()
    {
        SurlMailMessage storedCopy = await server.Mail.ReadMessageAsync("ann@example.com", "INBOX", 1);
        string receivedLine = Encoding.ASCII
            .GetString(storedCopy.Bytes.Span)
            .Split("\r\n")
            .First(line => line.StartsWith("Received: "));
        int commentStart = receivedLine.IndexOf(" (");
        Console.WriteLine(receivedLine[..commentStart]);
    }

    async Task PrintWhatTheServerLoggedAsync()
    {
        // The log line can trail the delivery by a moment: look again until there is one per delivery, for up to 10 s.
        DateTime deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            bool hasOneLineEachDelivery = CountInLog("Message stored: ") >= deliveries.Count;
            if (hasOneLineEachDelivery)
            {
                break;
            }

            await Task.Delay(100);
        }

        int refusalsLogged = CountInLog("RCPT answered with the chosen error of fault rule f1; nothing was stored.");
        Console.WriteLine($"refusals logged: {refusalsLogged}");
        Console.WriteLine($"stored logged: {CountInLog("Message stored: ")}");
    }
}

int CountInLog(string pattern) => Regex.Matches(serverLog.ToString(), pattern).Count;
