// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of an app that mails support@ and alerts@: an in-process Surl server forwards both
// through aliases, the app sends with Curl.Api, and the test reads each target mailbox's store.
// Run: dotnet run route-mail.cs [-- <case>]
//   (no argument)  the app mails support@ and alerts@; the test passes
//   wrong-address  the app mails alert@ instead of alerts@
//   seed           the test delivers through the alias itself, with no SMTP
//   typo-target    the alerts@ alias names opps@, which has no mailbox
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "right";

// SMTP for the app, serving example.com: four mailboxes and two aliases.
var options = new SurlServerOptions { ListenUrls = { "smtp://127.0.0.1:0" } };
options.MailDomains.Add("example.com");
string[] accountNames = ["app", "ann", "bob", "ops"];
foreach (string accountName in accountNames)
{
    options.Mailboxes.Add($"{accountName}@example.com:{accountName}pass");
}

string alertsAliasTarget = scenario == "typo-target" ? "opps@example.com" : "ops@example.com";
options.MailAliases.Add("support@example.com=ann@example.com,bob@example.com");
options.MailAliases.Add($"alerts@example.com={alertsAliasTarget}");

SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refused)
{
    Console.WriteLine($"refused: {refused.ExitCode}: {refused.Lines[0]}");
    return 2;
}

await using (server)
{
    string alertsAddress = scenario == "wrong-address" ? "alert@example.com" : "alerts@example.com";
    if (scenario == "seed")
    {
        await SeedThroughTheAliasesAsync(alertsAddress);
    }
    else
    {
        await SendAsTheAppAsync(alertsAddress);
    }

    return await CountWrongMailboxesAsync() == 0 ? 0 : 1;
}

// The test puts both mails in the store through the aliases, with no SMTP.
async Task SeedThroughTheAliasesAsync(string alertsAddress)
{
    await server.Mail.DeliverAsync("support@example.com", Message("support@example.com", "Cannot log in"), CancellationToken.None);
    await server.Mail.DeliverAsync(alertsAddress, Message(alertsAddress, "Disk full"), CancellationToken.None);
}

async Task SendAsTheAppAsync(string alertsAddress)
{
    await using CurlClient app = CurlClient.Create();
    int supportStatus = await SendMailAsync(app, "support@example.com", "Cannot log in");
    Console.WriteLine($"support@: SMTP {supportStatus}");

    string alertsLocalPart = alertsAddress.Split('@')[0];
    int alertsStatus = await SendMailAsync(app, alertsAddress, "Disk full");
    Console.WriteLine($"{alertsLocalPart}@: SMTP {alertsStatus}");
}

// The test: the subjects in each target mailbox's INBOX, read from the store.
async Task<int> CountWrongMailboxesAsync()
{
    var expectedSubjects = new Dictionary<string, string>
    {
        ["ann@example.com"] = "Cannot log in",
        ["bob@example.com"] = "Cannot log in",
        ["ops@example.com"] = "Disk full",
    };
    int wrongMailboxCount = 0;
    foreach ((string owner, string expectedSubject) in expectedSubjects)
    {
        List<string> actualSubjects = await SubjectsAsync(owner);
        bool holdsOnlyTheExpectedMail = actualSubjects is [string onlySubject] && onlySubject == expectedSubject;
        if (holdsOnlyTheExpectedMail)
        {
            Console.WriteLine($"{owner}: {expectedSubject}");
            continue;
        }

        Console.WriteLine($"FAIL: {owner} has [{string.Join(", ", actualSubjects)}], want [{expectedSubject}]");
        wrongMailboxCount++;
    }

    return wrongMailboxCount;
}

// One mail from the app: Curl.Api sends SMTP with a stream body, logging in with CRAM-MD5.
async Task<int> SendMailAsync(CurlClient client, string recipient, string subject)
{
    var mail = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}example.com")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "app@example.com", Password = "apppass" },
        Mail = new CurlMailOptions { MailFrom = "app@example.com", MailRecipients = [recipient] },
        Body = CurlContent.FromStream(new MemoryStream(Message(recipient, subject).ToArray())),
    };
    CurlResponse sent = await client.SendAsync(mail, CancellationToken.None);
    await sent.Body.DisposeAsync();
    return sent.StatusCode;
}

ReadOnlyMemory<byte> Message(string recipient, string subject)
{
    string messageText = $"From: app@example.com\r\nTo: {recipient}\r\nSubject: {subject}\r\n\r\nSent by the app.\r\n";
    return Encoding.UTF8.GetBytes(messageText);
}

// Every message's Subject field in an account's INBOX, without a client and without setting \Seen.
async Task<List<string>> SubjectsAsync(string owner)
{
    var subjects = new List<string>();
    SurlMessagePage page = await server.Mail.ListMessagesAsync(owner, "INBOX", 0, 100, CancellationToken.None);
    foreach (SurlMessageSummary summary in page.Messages)
    {
        SurlMailMessage message = await server.Mail.ReadMessageAsync(owner, "INBOX", summary.Uid, CancellationToken.None);
        string messageText = Encoding.UTF8.GetString(message.Bytes.Span);
        string subjectLine = messageText
            .Split("\r\n")
            .First(line => line.StartsWith("Subject: "));
        subjects.Add(subjectLine["Subject: ".Length..]);
    }

    return subjects;
}
