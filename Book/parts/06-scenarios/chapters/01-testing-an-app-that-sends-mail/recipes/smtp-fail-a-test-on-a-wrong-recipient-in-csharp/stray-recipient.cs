// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that fails when the app mails outside its own domain: an in-process Surl server for
// example.com refuses every other recipient, and the app's SmtpClient throws.
// Run: dotnet run stray-recipient.cs [-- <case>]
//   (no argument)  the app mails carol@elsewhere.org
//   own-domain     the app mails ann@example.com
//   mixed          one mail to ann@example.com and carol@elsewhere.org
//   no-domain      the app mails carol@elsewhere.org, and the server has no mail domain
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Net;
using System.Net.Mail;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "stray";
bool hasMailDomain = scenario != "no-domain";

SurlServerOptions options = ServerOptions();
await using SurlServer server = await SurlServer.StartAsync(options);
Uri smtpUrl = server.BoundUrls[0];

string recipients = RecipientsFor(scenario);
bool wasRefused = SendWelcomeMailAsTheApp(recipients);

// What the server stored for ann, read with no client.
if (hasMailDomain)
{
    IEnumerable<SurlMailboxInfo> annsMailboxes = await server.Mail.ListMailboxesAsync("ann@example.com");
    SurlMailboxInfo inbox = annsMailboxes.Single();
    Console.WriteLine($"messages for ann: {inbox.MessageCount}");
}

return wasRefused ? 1 : 0;

// The server: SMTP on a free port, mail for example.com only, a mailbox for the app and one for ann.
// no-domain shows the same test against a server with no mail domain, only an account.
SurlServerOptions ServerOptions()
{
    var serverOptions = new SurlServerOptions
    {
        ListenUrls = { "smtp://127.0.0.1:0" },
        AllowPlaintextAuthentication = true,
    };
    if (!hasMailDomain)
    {
        serverOptions.Accounts.Add(new SurlAccount("app@example.com", "apppass"));
        return serverOptions;
    }

    serverOptions.MailDomains.Add("example.com");
    serverOptions.Mailboxes.Add("app@example.com:apppass");
    serverOptions.Mailboxes.Add("ann@example.com:annpass");
    return serverOptions;
}

string RecipientsFor(string scenarioName)
{
    return scenarioName switch
    {
        "own-domain" => "ann@example.com",
        "mixed" => "ann@example.com,carol@elsewhere.org",
        _ => "carol@elsewhere.org",
    };
}

// The app under test: SmtpClient, logged in, mailing the recipients the scenario chooses.
bool SendWelcomeMailAsTheApp(string recipientList)
{
    using var app = new SmtpClient(smtpUrl.Host, smtpUrl.Port)
    {
        Credentials = new NetworkCredential("app@example.com", "apppass"),
    };
    try
    {
        app.Send("app@example.com", recipientList, "Welcome", "Thanks for signing up.");
        Console.WriteLine($"sent to {recipientList}");
        return false;
    }
    catch (SmtpFailedRecipientException refused)
    {
        // The test fails here: the server named the recipient it would not take.
        Console.WriteLine($"FAIL: refused {refused.FailedRecipient}: {refused.Message}");
        return true;
    }
}
