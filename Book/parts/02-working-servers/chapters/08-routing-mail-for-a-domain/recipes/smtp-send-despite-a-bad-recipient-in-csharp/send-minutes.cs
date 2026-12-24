// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An app mails the minutes to a list in which one address is outside the server's domain. An
// in-process Surl server takes the mail; the app sends with Curl.Api and reports what was refused.
// Run: dotnet run send-minutes.cs [-- <case>]
//   (no argument)  one request per recipient: three are sent, the refused one is reported
//   allowfails     one request for all four, with MailRecipientAllowFails
//   which          the same, then the server's answer to each RCPT TO, from its record
//   log            the same, then the server's log lines for the refusal and the stored message
//   headers        the same, then the To header of Ann's copy
//   trace          as allowfails, then the login and RCPT TO answers the client heard (Debug)
//   without        one request for Dee and Carol, without MailRecipientAllowFails
//   without-trace  the same, then what the client heard, and whether it sent DATA
//   all-refused    one request for two outside addresses, with MailRecipientAllowFails
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Collections.Concurrent;
using System.Text;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Callbacks;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "report";
bool shouldTrace = scenario.EndsWith("trace");

var serverLog = new StringWriter();
SurlServerOptions options = BuildServerOptions(serverLog);
await using SurlServer server = await SurlServer.StartAsync(options);

// Every delivery is an event; the program waits for the one it expects last, with a bound.
var deliveries = new ConcurrentQueue<string>();
var cyDelivered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
using IDisposable watching = server.OnEvent(
    new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail },
    (surlEvent, cancellationToken) =>
    {
        string deliveredName = ((StoreChangedEvent)surlEvent).Name;
        deliveries.Enqueue(deliveredName);
        bool isDeliveryToCy = deliveredName.StartsWith("cy@example.com/");
        if (isDeliveryToCy)
        {
            cyDelivered.TrySetResult();
        }

        return ValueTask.CompletedTask;
    });

string[] mailingList = ["ann@example.com", "carol@elsewhere.org", "bob@example.com", "cy@example.com"];
byte[] minutes = Encoding.ASCII.GetBytes(
    "From: app@example.com\r\nTo: ann@example.com, carol@elsewhere.org, bob@example.com, cy@example.com\r\n" +
    "Subject: Minutes of Tuesday's meeting\r\n\r\nThe minutes are on the team site.\r\n");
await using CurlClient client = CurlClient.Create();
var trace = new SmtpTrace();

switch (scenario)
{
    case "report":
        // One request per recipient: each answer is that recipient's own.
        foreach (string recipient in mailingList)
        {
            Console.WriteLine($"{recipient}: {await SendMinutesAsync([recipient], shouldAllowFails: false)}");
        }

        break;
    case "without":
        Console.WriteLine(await SendMinutesAsync(["dee@example.com", "carol@elsewhere.org"], shouldAllowFails: false));
        SurlMessagePage deeInbox = await server.Mail.ListMessagesAsync("dee@example.com", "INBOX");
        Console.WriteLine($"dee@example.com holds {deeInbox.Messages.Count}");
        return 0;
    case "without-trace":
        Console.WriteLine(await SendMinutesAsync(["dee@example.com", "carol@elsewhere.org"], shouldAllowFails: false));
        trace.HeardLines.ForEach(Console.WriteLine);
        Console.WriteLine($"DATA sent: {(trace.WasDataSent ? "yes" : "no")}");
        return 0;
    case "all-refused":
        Console.WriteLine(await SendMinutesAsync(["carol@elsewhere.org", "dan@elsewhere.org"], shouldAllowFails: true));
        return 0;
    default:
        Console.WriteLine(await SendMinutesAsync(mailingList, shouldAllowFails: true));
        break;
}

Task finishedFirst = await Task.WhenAny(cyDelivered.Task, Task.Delay(TimeSpan.FromSeconds(10)));
bool hasTimedOut = finishedFirst != cyDelivered.Task;
if (hasTimedOut)
{
    Console.WriteLine("no delivery to cy@example.com within 10 s");
    return 1;
}

Console.WriteLine($"delivered: {string.Join(", ", deliveries.Order())}");
switch (scenario)
{
    case "which":
        // The record is read once the client has said QUIT and the server has ended the exchange.
        await client.DisposeAsync();
        await PrintRecipientRepliesAsync(server);
        break;
    case "log":
        await PrintRefusalLogLinesAsync(serverLog);
        break;
    case "trace":
        trace.HeardLines.ForEach(Console.WriteLine);
        break;
    case "headers":
        Console.WriteLine(await ReadAnnToHeaderAsync(server));
        break;
}

return 0;

// One send: the server's last reply, or what the CurlException says.
async Task<string> SendMinutesAsync(string[] recipients, bool shouldAllowFails)
{
    var request = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}example.com")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "app@example.com", Password = "apppass" },
        Mail = new CurlMailOptions { MailFrom = "app@example.com", MailRecipients = recipients, MailRecipientAllowFails = shouldAllowFails },
        Body = minutes,
        Debug = shouldTrace ? trace.Hear : null,
    };
    try
    {
        CurlResponse sent = await client.SendAsync(request, CancellationToken.None);
        await sent.Body.DisposeAsync();
        return $"{sent.StatusCode}";
    }
    catch (CurlException refused)
    {
        return $"refused, curl error {(int)refused.Code} {refused.Code}: {refused.Message}";
    }
}

// SMTP on a free port for example.com only, recording each exchange and logging verbosely.
static SurlServerOptions BuildServerOptions(StringWriter serverLog)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "smtp://127.0.0.1:0" },
        RecordExchanges = true,
        Log = serverLog,
        LogLevel = LogLevel.Verbose,
    };
    options.MailDomains.Add("example.com");
    foreach (string owner in new[] { "app", "ann", "bob", "cy", "dee" })
    {
        options.Mailboxes.Add($"{owner}@example.com:{owner}pass");
    }

    return options;
}

// The server's record of the exchange: the reply that follows each RCPT TO.
static async Task PrintRecipientRepliesAsync(SurlServer server)
{
    var smtpExchangeEnded = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded, Scheme = "smtp" };
    await server.WaitForEventAsync(smtpExchangeEnded, TimeSpan.FromSeconds(10), CancellationToken.None);
    string[] exchangeLines = server.Exchanges
        .Last(exchange => exchange.Scheme == "smtp")
        .Chunks
        .SelectMany(chunk => Encoding.ASCII.GetString(chunk.Bytes.Span).Split("\r\n", StringSplitOptions.RemoveEmptyEntries))
        .ToArray();
    for (int lineIndex = 0; lineIndex < exchangeLines.Length - 1; lineIndex++)
    {
        bool isRecipientCommand = exchangeLines[lineIndex].StartsWith("RCPT TO:");
        if (isRecipientCommand)
        {
            Console.WriteLine($"{exchangeLines[lineIndex]} -> {exchangeLines[lineIndex + 1]}");
        }
    }
}

static async Task PrintRefusalLogLinesAsync(StringWriter serverLog)
{
    // The log line can trail the delivery by a moment: look again until it is there, for up to 10 s.
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (!serverLog.ToString().Contains("for 3 recipients") && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
    }

    MatchCollection logMatches = Regex.Matches(serverLog.ToString(), @"\* (RCPT \S+ refused: .*|Message stored: \d+ bytes for 3 recipients)");
    foreach (Match logMatch in logMatches)
    {
        Console.WriteLine(logMatch.Groups[1].Value.TrimEnd('\r'));
    }
}

static async Task<string> ReadAnnToHeaderAsync(SurlServer server)
{
    SurlMailMessage annCopy = await server.Mail.ReadMessageAsync("ann@example.com", "INBOX", 1);
    return Encoding.ASCII.GetString(annCopy.Bytes.Span)
        .Split("\r\n")
        .First(header => header.StartsWith("To: "));
}

// curl -v as a callback: one call per piece, commands as HeaderOut and replies as HeaderIn.
// It keeps the server's answers to the login and to each RCPT TO, and whether DATA was ever sent.
sealed class SmtpTrace
{
    private string lastCommand = "";

    public List<string> HeardLines { get; } = [];

    public bool WasDataSent { get; private set; }

    public int Hear(CurlInfoType infoType, ReadOnlySpan<byte> data)
    {
        string line = Encoding.ASCII.GetString(data).TrimEnd();
        if (infoType == CurlInfoType.HeaderOut)
        {
            lastCommand = line;
            WasDataSent |= line == "DATA";
            return 0;
        }

        if (infoType != CurlInfoType.HeaderIn)
        {
            return 0;
        }

        bool isLoginAccepted = line.StartsWith("235 ");
        bool isRecipientReply = lastCommand.StartsWith("RCPT TO:");
        if (isLoginAccepted)
        {
            HeardLines.Add(line);
        }
        else if (isRecipientReply)
        {
            HeardLines.Add($"{lastCommand} -> {line}");
        }

        return 0;
    }
}
