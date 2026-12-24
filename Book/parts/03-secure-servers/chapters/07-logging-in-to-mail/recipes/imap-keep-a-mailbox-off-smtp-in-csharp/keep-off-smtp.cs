// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test mailbox that may be read over IMAP but never log in to send mail: an in-process Surl server
// with the mailbox restricted by protocols=imap, and Curl.Api clients that try it on each protocol.
// Run: dotnet run keep-off-smtp.cs [-- <case>]
//   (no argument)  the viewer on IMAP, SMTP and POP3; app, which has no restriction, on all three
//   wrong          the viewer's IMAP login with a wrong password
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string caseName = args.Length > 0 ? args[0] : "all";

// IMAP, SMTP and POP3 over one mail store. viewer is kept to IMAP; app has no protocols= list.
var options = new SurlServerOptions
{
    ListenUrls = { "imap://127.0.0.1:0", "smtp://127.0.0.1:0", "pop3://127.0.0.1:0" },
    RecordExchanges = true,
};
options.MailDomains.Add("example.com");
options.Mailboxes.Add("viewer@example.com:viewpass;protocols=imap");
options.Mailboxes.Add("app@example.com:apppass");
await using SurlServer server = await SurlServer.StartAsync(options);
string imapUrl = $"{server.BoundUrls[0]}";
string smtpUrl = $"{server.BoundUrls[1]}";
string pop3Url = $"{server.BoundUrls[2]}";

// Mail arrives asynchronously from the reader's point of view: a callback on delivery events lets the
// program wait for it, for a bounded time, before it reads.
var deliveredMessageName = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
var deliveryQuery = new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail };
using IDisposable watching = server.OnEvent(deliveryQuery, (deliveryEvent, cancellationToken) =>
{
    var storeChanged = (StoreChangedEvent)deliveryEvent;
    deliveredMessageName.TrySetResult(storeChanged.Name);
    return ValueTask.CompletedTask;
});

await using CurlClient appClient = CurlClient.Create();

if (caseName == "wrong")
{
    CurlRequest wrongPasswordRead = ReadOverImap("", "viewer@example.com", "wrong");
    Console.WriteLine($"viewer, wrong password, IMAP: {await AttemptAsync(wrongPasswordRead)}");
    return 0;
}

await SendTheViewerOneMessageAsync();
await ShowWhereTheViewerMayLogInAsync();
await ShowTheSmtpRefusalsAsync();
await ShowTheAppOnImapAndPop3Async();
await ShowWhatTheServerJudgedAsync();
return 0;

// app sends the viewer one message over SMTP, then the program waits up to ten seconds for it to land.
async Task SendTheViewerOneMessageAsync()
{
    byte[] message = "From: app@example.com\r\nTo: viewer@example.com\r\nSubject: Hello\r\n\r\nA test message.\r\n"u8.ToArray();
    var send = new CurlRequest(HttpMethod.Put, smtpUrl + "example.com")
    {
        Authentication = Login("app@example.com", "apppass"),
        Mail = new CurlMailOptions { MailFrom = "app@example.com", MailRecipients = ["viewer@example.com"] },
        Body = CurlContent.FromStream(new MemoryStream(message)),
    };
    CurlResponse sent = await appClient.SendAsync(send, CancellationToken.None);
    await sent.Body.DisposeAsync();
    Console.WriteLine($"app sent over SMTP: {sent.StatusCode}");

    Task timeout = Task.Delay(TimeSpan.FromSeconds(10));
    Task firstToFinish = await Task.WhenAny(deliveredMessageName.Task, timeout);
    bool hasArrived = firstToFinish == deliveredMessageName.Task;
    string delivery = hasArrived ? await deliveredMessageName.Task : "no delivery event within 10 s";
    Console.WriteLine($"delivered: {delivery}");
}

// The viewer on each protocol, with the right password.
async Task ShowWhereTheViewerMayLogInAsync()
{
    CurlRequest readOverImap = ReadOverImap("INBOX;UID=1;SECTION=TEXT", "viewer@example.com", "viewpass");
    CurlRequest sendOverSmtp = SendOverSmtp("viewer@example.com", "viewpass", "app@example.com");
    CurlRequest listOverPop3 = ListOverPop3("viewer@example.com", "viewpass");
    Console.WriteLine($"viewer over IMAP: {await AttemptAsync(readOverImap)}");
    Console.WriteLine($"viewer over SMTP: {await AttemptAsync(sendOverSmtp)}");
    Console.WriteLine($"viewer over POP3: {await AttemptAsync(listOverPop3)}");
}

// A wrong password for app, an account that may use SMTP, and the reply every SMTP refusal got on the wire.
async Task ShowTheSmtpRefusalsAsync()
{
    CurlRequest wrongPasswordSend = SendOverSmtp("app@example.com", "wrong", "viewer@example.com");
    Console.WriteLine($"app, wrong password, over SMTP: {await AttemptAsync(wrongPasswordSend)}");
    await WaitForTheLaterSmtpExchangesToEndAsync();

    string[] refusals = server.FindExchanges(new SurlEventQuery { Scheme = "smtp" })
        .Select(FindRefusalLine)
        .Where(line => line != "")
        .ToArray();
    string theOneRefusal = refusals.Distinct().Single();
    Console.WriteLine($"SMTP refusals on the wire: {refusals.Length}, all \"{theOneRefusal}\"");
}

// The server records an exchange's last bytes and its end a moment after the client has gone. The app's
// client still holds the first SMTP exchange open; wait, for at most 10 s, until every later one has ended.
async Task WaitForTheLaterSmtpExchangesToEndAsync()
{
    List<long> laterExchangeIds = server.FindExchanges(new SurlEventQuery { Scheme = "smtp" })
        .Skip(1)
        .Select(exchange => exchange.ExchangeId)
        .ToList();
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (DateTime.UtcNow < deadline)
    {
        HashSet<long?> endedExchangeIds = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded })
            .Cast<ExchangeEndedEvent>()
            .Select(ended => ended.ExchangeId)
            .ToHashSet();
        bool haveAllEnded = laterExchangeIds.All(id => endedExchangeIds.Contains(id));
        if (haveAllEnded)
        {
            return;
        }

        await Task.Delay(100);
    }
}

// app on IMAP and POP3: logged in, nothing to list in its own maildrop.
async Task ShowTheAppOnImapAndPop3Async()
{
    string imapOutcome = await AttemptAsync(ReadOverImap("", "app@example.com", "apppass"));
    string pop3Outcome = await AttemptAsync(ListOverPop3("app@example.com", "apppass"));
    Console.WriteLine($"app over IMAP: {WithoutDetail(imapOutcome)}");
    Console.WriteLine($"app over POP3: {WithoutDetail(pop3Outcome)}");
}

// The server's side: how it judged each of the viewer's logins, and what its mailbox holds.
async Task ShowWhatTheServerJudgedAsync()
{
    IEnumerable<LoginJudgedEvent> viewerLogins = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged })
        .Cast<LoginJudgedEvent>()
        .Where(login => login.Account == "viewer@example.com");
    foreach (LoginJudgedEvent login in viewerLogins)
    {
        string verdict = login.IsAccepted ? "accepted" : "refused";
        Console.WriteLine($"login judged: {login.Mechanism} {login.Account} {verdict}");
    }

    IReadOnlyList<SurlMailboxInfo> viewerMailboxes = await server.Mail.ListMailboxesAsync("viewer@example.com");
    SurlMailboxInfo inbox = viewerMailboxes.Single(mailbox => mailbox.Name == "INBOX");
    Console.WriteLine($"messages in the viewer's INBOX: {inbox.MessageCount}");
}

// One attempt, on a client of its own because a client reuses a connection that is already logged in
// and would skip the login: returns "ok" and the body, or the curl error.
static async Task<string> AttemptAsync(CurlRequest request)
{
    await using CurlClient attemptClient = CurlClient.Create();
    try
    {
        CurlResponse response = await attemptClient.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body, Encoding.ASCII).ReadToEndAsync();
        return "ok: " + text.Trim();
    }
    catch (CurlException failed)
    {
        return $"curl error {(int)failed.Code}: {failed.Message}";
    }
}

static CurlAuthenticationOptions Login(string userName, string password)
{
    return new CurlAuthenticationOptions { UserName = userName, Password = password };
}

CurlRequest ReadOverImap(string path, string userName, string password)
{
    return new CurlRequest(HttpMethod.Get, imapUrl + path) { Authentication = Login(userName, password) };
}

CurlRequest ListOverPop3(string userName, string password)
{
    return new CurlRequest(HttpMethod.Get, pop3Url) { Authentication = Login(userName, password) };
}

// A send over SMTP as the given account; the mail itself is of no interest.
CurlRequest SendOverSmtp(string userName, string password, string recipient)
{
    return new CurlRequest(HttpMethod.Put, smtpUrl + "example.com")
    {
        Authentication = Login(userName, password),
        Mail = new CurlMailOptions { MailFrom = userName, MailRecipients = [recipient] },
        Body = CurlContent.FromStream(new MemoryStream("Subject: x\r\n\r\nx\r\n"u8.ToArray())),
    };
}

// The first line of the server's 535 reply in one exchange, or "" when the login there was not refused.
static string FindRefusalLine(SurlExchangeRecord exchange)
{
    string sentByServer = Encoding.ASCII.GetString(exchange.Sent);
    return sentByServer.Split("\r\n").FirstOrDefault(line => line.StartsWith("535")) ?? "";
}

// "ok" or "curl error 67", without the body or the message after the first colon.
static string WithoutDetail(string outcome)
{
    return outcome.Split(':')[0];
}
