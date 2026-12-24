// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that the app's sender retries a temporary refusal: an in-process Surl server answers the
// first RCPT 451, the app's SmtpClient tries again, and the test counts what the server stored.
// Run: dotnet run retry-send.cs [-- <case>]
//   (no argument)  the first RCPT is answered 451; the sender retries temporary refusals
//   no-retry       the same server; the sender gives up on the first refusal
//   permanent      every RCPT is answered 550; the sender retries temporary refusals only
//   no-plaintext   the first case, with the server's default: no password in clear without TLS
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Net;
using System.Net.Mail;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "temporary";

// The server: SMTP on a free port for example.com, and one fault rule on RCPT.
var options = new SurlServerOptions
{
    ListenUrls = { "smtp://127.0.0.1:0" },
    RecordExchanges = true,
    AllowPlaintextAuthentication = scenario != "no-plaintext",
};
options.MailDomains.Add("example.com");
options.Mailboxes.Add("app@example.com:apppass");
options.Mailboxes.Add("ann@example.com:annpass");
options.Faults.Add(RcptFaultFor(scenario));
await using SurlServer server = await SurlServer.StartAsync(options);
Uri smtpUrl = server.BoundUrls[0];

int allowedTries = scenario == "no-retry" ? 1 : 3;
bool wasSent = await SendWithRetriesAsync(allowedTries);

// What the server did and stored, read with no client.
SurlFaultRule rule = server.Faults.List()[0];
string remaining = rule.Remaining?.ToString() ?? "no limit";
Console.WriteLine($"rule {rule.Id} remaining: {remaining}");
int appliedCount = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.FaultApplied }).Count;
Console.WriteLine($"fault applied: {appliedCount}");
SurlMailboxInfo inbox = (await server.Mail.ListMailboxesAsync("ann@example.com")).Single();
Console.WriteLine($"messages for ann: {inbox.MessageCount}");

bool holdsTheOneMessage = inbox.MessageCount == 1;
return wasSent && holdsTheOneMessage ? 0 : 1;

SurlFault RcptFaultFor(string scenarioName)
{
    if (scenarioName == "permanent")
    {
        return SurlFault.ProtocolError("550 5.1.1 mailbox unavailable") with { Scheme = "smtp", Command = "RCPT" };
    }

    return SurlFault.ProtocolError("451 4.3.0 try later") with { Scheme = "smtp", Command = "RCPT", Times = 1 };
}

// The app's sender: up to the allowed tries, the next one only after a temporary (4xx) refusal.
async Task<bool> SendWithRetriesAsync(int maximumTries)
{
    using var app = new SmtpClient(smtpUrl.Host, smtpUrl.Port)
    {
        Credentials = new NetworkCredential("app@example.com", "apppass"),
    };
    for (int attempt = 1; attempt <= maximumTries; attempt++)
    {
        int? refusalCode = TrySendOnce(app, attempt);
        if (refusalCode is null)
        {
            return true;
        }

        bool isPermanentRefusal = refusalCode >= 500;
        if (isPermanentRefusal)
        {
            return false;
        }

        await Task.Delay(TimeSpan.FromSeconds(1));
    }

    return false;
}

// One try: no reply code when the mail was sent, or the code the server refused it with.
int? TrySendOnce(SmtpClient app, int attempt)
{
    try
    {
        app.Send("app@example.com", "ann@example.com", "Order 1042 has shipped", "Your order is on its way.");
        Console.WriteLine($"try {attempt}: sent");
        return null;
    }
    catch (SmtpException refused)
    {
        int replyCode = (int)refused.StatusCode;
        Console.WriteLine($"try {attempt}: {refused.GetType().Name}, {replyCode} {refused.StatusCode}: {refused.Message}");
        return replyCode;
    }
}
