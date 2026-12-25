// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of a shop app's shipping notice: the app sends it with Curl.Api to an in-process Surl
// server, the test waits for it in Ann's mailbox, and when it never comes the test prints the SMTP
// dialogue the server recorded, so the failure says where the mail went.
// Run: dotnet run see-dialogue.cs [-- <case>]
//   (no argument)  the app names the test address left in its settings; the test fails and prints the dialogue
//   landed         the same failure, then what each mailbox holds
//   login          the same failure, then the client's lines before MAIL FROM, from the record
//   log            the same failure, then the login lines of the server's verbose log
//   stored         the same failure, then the top of the copy the server stored
//   fixed          the app names Ann; the test passes
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "astray";
string recipient = scenario == "fixed" ? "ann@example.com" : "test@example.com";

// SMTP on a free port for example.com, recording every exchange byte for byte.
var log = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "smtp://127.0.0.1:0" },
    RecordExchanges = true,
    Log = log,
    LogLevel = LogLevel.Verbose,
};
options.MailDomains.Add("example.com");
options.Mailboxes.Add("app@example.com:apppass");
options.Mailboxes.Add("ann@example.com:annpass");
options.Mailboxes.Add("test@example.com:testpass");
await using SurlServer server = await SurlServer.StartAsync(options);

await SendTheNoticeAsync();

// The client is disposed, so it has sent QUIT; wait for the server to end the exchange, with a bound.
var smtpExchangeEnded = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded, Scheme = "smtp" };
await server.WaitForEventAsync(smtpExchangeEnded, TimeSpan.FromSeconds(10), CancellationToken.None);

// The test's assertion: the notice reaches Ann's mailbox within 2 seconds.
bool hasAnnsMailArrived = await WaitForAnnsMailAsync();
if (hasAnnsMailArrived)
{
    Console.WriteLine("PASS: ann@example.com has the notice");
    Dialogue(startingAt: "")
        .Where(line => line.StartsWith("C: RCPT TO"))
        .ToList()
        .ForEach(Console.WriteLine);
    return 0;
}

Console.WriteLine("FAIL: no mail for ann@example.com within 2 s");
switch (scenario)
{
    case "astray":
        Console.WriteLine("the dialogue from MAIL FROM:");
        Dialogue(startingAt: "MAIL FROM").ForEach(Console.WriteLine);
        break;
    case "landed":
        await PrintMessageCountOfAsync("test@example.com");
        await PrintMessageCountOfAsync("ann@example.com");
        break;
    case "login":
        PrintClientLinesBeforeMailFrom();
        break;
    case "log":
        PrintLoginLinesOfTheLog();
        break;
    case "stored":
        await PrintTopOfStoredCopyAsync();
        break;
}

return 1;

// The app: one notice to Ann, whose envelope names the address in the app's settings.
async Task SendTheNoticeAsync()
{
    await using CurlClient client = CurlClient.Create();
    var notice = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}shop.example.com")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "app@example.com", Password = "apppass" },
        Mail = new CurlMailOptions { MailFrom = "app@example.com", MailRecipients = [recipient] },
        Body = Encoding.ASCII.GetBytes(
            "From: app@example.com\r\nTo: ann@example.com\r\nSubject: Your order has shipped\r\n\r\nOrder 1042 left the warehouse today.\r\n"),
    };
    CurlResponse sent = await client.SendAsync(notice, CancellationToken.None);
    await sent.Body.DisposeAsync();
    Console.WriteLine($"SMTP {sent.StatusCode}");
}

async Task<bool> WaitForAnnsMailAsync()
{
    var annsMailStored = new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail, Name = "ann@example.com" };
    try
    {
        await server.WaitForEventAsync(annsMailStored, TimeSpan.FromSeconds(2), CancellationToken.None);
        return true;
    }
    catch (TimeoutException)
    {
        return false;
    }
}

async Task PrintMessageCountOfAsync(string owner)
{
    SurlMessagePage inbox = await server.Mail.ListMessagesAsync(owner, "INBOX");
    Console.WriteLine($"{owner} holds {inbox.Messages.Count}");
}

void PrintClientLinesBeforeMailFrom()
{
    Console.WriteLine("before MAIL FROM:");
    Dialogue(startingAt: "")
        .TakeWhile(line => !line.StartsWith("C: MAIL FROM"))
        .Where(line => line.StartsWith("C: "))
        .ToList()
        .ForEach(Console.WriteLine);
}

void PrintLoginLinesOfTheLog()
{
    Console.WriteLine("the log:");
    log.ToString()
        .Split('\n')
        .Where(IsLoginLine)
        .Select(WithoutLeadingField)
        .ToList()
        .ForEach(Console.WriteLine);
}

bool IsLoginLine(string logLine)
{
    return logLine.Contains("< AUTH CRAM-MD5")
        || logLine.Contains("< ****")
        || logLine.Contains("Login accepted");
}

string WithoutLeadingField(string logLine)
{
    int firstSpace = logLine.IndexOf(' ');
    return logLine.Substring(firstSpace + 1).TrimEnd('\r');
}

async Task PrintTopOfStoredCopyAsync()
{
    SurlMailMessage storedCopy = await server.Mail.ReadMessageAsync("test@example.com", "INBOX", 1);
    Console.WriteLine("stored:");
    Encoding.ASCII.GetString(storedCopy.Bytes.Span)
        .Split("\r\n")
        .Take(3)
        .ToList()
        .ForEach(Console.WriteLine);
}

// The recorded SMTP exchange, a line per protocol line: C: what the client sent, S: what the server
// answered. With startingAt, it starts at the first client line that begins with it.
List<string> Dialogue(string startingAt)
{
    SurlExchangeRecord exchange = server.Exchanges.Last(recordedExchange => recordedExchange.Scheme == "smtp");
    bool hasReachedStart = startingAt == "";
    var lines = new List<string>();
    foreach (SpeakerRun run in RunsBySpeaker(exchange))
    {
        string text = run.Text.ToString();
        string withoutFinalLineEnd = text.EndsWith("\r\n") ? text[..^2] : text;
        foreach (string line in withoutFinalLineEnd.Split("\r\n"))
        {
            bool isStartLine = run.Speaker == "C" && line.StartsWith(startingAt);
            hasReachedStart = hasReachedStart || isStartLine;
            if (hasReachedStart)
            {
                lines.Add($"{run.Speaker}: {line}");
            }
        }
    }

    return lines;
}

// A chunk is one read or write and can end part way through a line, so join each side's run of them.
List<SpeakerRun> RunsBySpeaker(SurlExchangeRecord exchange)
{
    var runs = new List<SpeakerRun>();
    foreach (SurlExchangeChunk chunk in exchange.Chunks)
    {
        string speaker = chunk.Direction == SurlExchangeDirection.Received ? "C" : "S";
        bool isNewSpeaker = runs.Count == 0 || runs[^1].Speaker != speaker;
        if (isNewSpeaker)
        {
            runs.Add(new SpeakerRun(speaker, new StringBuilder()));
        }

        runs[^1].Text.Append(Encoding.ASCII.GetString(chunk.Bytes.Span));
    }

    return runs;
}

// One side's consecutive chunks: C for the client, S for the server.
record SpeakerRun(string Speaker, StringBuilder Text);
