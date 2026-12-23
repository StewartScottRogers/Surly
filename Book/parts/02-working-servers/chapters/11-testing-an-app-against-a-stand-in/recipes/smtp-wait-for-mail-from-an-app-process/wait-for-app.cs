// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of an app that runs as its own process: the test hosts an SMTP server in-process, starts
// the app with the server's URL, and awaits the app's mail with WaitForEventAsync, failing fast if
// the app exits with an error first. The app here is curl, sending order.eml as a mail app would.
// Run: dotnet run wait-for-app.cs [-- <case>]
//   (no argument)  the app sends the notice to Ann; the test waits for it
//   astray         the app's settings name another recipient; the wait times out
//   bad-login      the app's password is wrong; the app exits first
//   late           the test waits only after the app has exited
//   no-record      the server was started without RecordExchanges
#:package Surly.Surl.Api@0.4.0-preview.30

using System.Diagnostics;
using System.Text;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "test";

// SMTP on a free port for example.com, keeping events so the test can wait on them.
var options = new SurlServerOptions
{
    ListenUrls = { "smtp://127.0.0.1:0" },
    RecordExchanges = scenario != "no-record",
};
options.MailDomains.Add("example.com");
options.Mailboxes.Add("app@example.com:apppass");
options.Mailboxes.Add("ann@example.com:annpass");
options.Mailboxes.Add("test@example.com:testpass");
await using SurlServer server = await SurlServer.StartAsync(options);

// The app, a process of its own, told where the server is as its settings would tell it.
string recipient = scenario == "astray" ? "test@example.com" : "ann@example.com";
string password = scenario == "bad-login" ? "wrong" : "apppass";
var appStart = new ProcessStartInfo("curl")
{
    ArgumentList =
    {
        "-sS", "--crlf",
        "-u", $"app@example.com:{password}",
        "--mail-from", "app@example.com",
        "--mail-rcpt", recipient,
        "-T", "order.eml",
        $"{server.BoundUrl}shop.example.com",
    },
    RedirectStandardError = true,
};
using Process app = Process.Start(appStart)!;
Task<string> appErrors = app.StandardError.ReadToEndAsync();
var deliveryToAnn = new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail, Name = "ann@example.com" };

if (scenario == "late")
{
    await app.WaitForExitAsync();
    var kept = (StoreChangedEvent)await server.WaitForEventAsync(deliveryToAnn, TimeSpan.FromSeconds(10), CancellationToken.None);
    Console.WriteLine($"app exited {app.ExitCode}; then the wait answered {kept.Name}");
    return 0;
}

// The test: the mail, or the app's exit, whichever comes first; at most 10 seconds for the mail.
// Without RecordExchanges the server keeps no events, and the call throws at once.
Task<SurlEvent> mailArrival;
try
{
    mailArrival = server.WaitForEventAsync(deliveryToAnn, TimeSpan.FromSeconds(10), CancellationToken.None);
}
catch (InvalidOperationException refused)
{
    Console.WriteLine($"cannot wait: {refused.Message}");
    await app.WaitForExitAsync();
    return 1;
}

Task appExit = app.WaitForExitAsync();
Task firstToFinish = await Task.WhenAny(mailArrival, appExit);
bool didAppFailBeforeAnyMail = firstToFinish == appExit && app.ExitCode != 0;
if (didAppFailBeforeAnyMail)
{
    string appError = (await appErrors).Trim();
    Console.WriteLine($"FAIL: the app exited {app.ExitCode} before any mail: {appError}");
    return 1;
}

try
{
    var arrived = (StoreChangedEvent)await mailArrival;
    Console.WriteLine($"{arrived.Change} {arrived.Name}");
    Console.WriteLine(await SubjectOfAnnsFirstMailAsync());
}
catch (TimeoutException)
{
    Console.WriteLine("FAIL: no mail for ann@example.com within 10 s");
    await appExit;
    Console.WriteLine($"the app exited {app.ExitCode}");
    return 1;
}

await appExit;
Console.WriteLine($"PASS; the app exited {app.ExitCode}");
return 0;

async Task<string> SubjectOfAnnsFirstMailAsync()
{
    SurlMailMessage copy = await server.Mail.ReadMessageAsync("ann@example.com", "INBOX", 1);
    string message = Encoding.ASCII.GetString(copy.Bytes.Span);
    return message
        .Split("\r\n")
        .First(line => line.StartsWith("Subject: "));
}
