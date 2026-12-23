// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A mail flow with an OAuth 2.0 token, end to end: an in-process Surl server that accepts only OAUTHBEARER and
// XOAUTH2, a send and a read with the token, what the server stored and judged, and every way in that stays shut.
// Run: dotnet run token-mail.cs [-- why]   (why: ordinary mailboxes, to show what protocols=http closes)
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

const string Token = "tok-abc123";
const int SendFailedCurlCode = 55;

// smtps and imaps over TLS, smtp and imap without, over one mail store. The token is an account with an empty
// user name; the mailboxes take mail but log in on no mail protocol (protocols=http), so a password is no way in.
var options = new SurlServerOptions
{
    ListenUrls = { "smtps://127.0.0.1:0", "imaps://127.0.0.1:0", "smtp://127.0.0.1:0", "imap://127.0.0.1:0" },
    SelfSigned = true,
    AuthenticationMethods = ["oauthbearer", "xoauth2"],
    RecordExchanges = true,
};
options.Accounts.Add(new SurlAccount("", Token));
options.MailDomains.Add("example.com");
// With the argument "why" the mailboxes are ordinary ones, to show what protocols=http closes.
bool shouldShowWhy = args.Length > 0 && args[0] == "why";
string mailboxRestriction = shouldShowWhy ? "" : ";protocols=http";
options.Mailboxes.Add("ann@example.com:annpass" + mailboxRestriction);
options.Mailboxes.Add("bob@example.com:bobpass" + mailboxRestriction);
await using SurlServer server = await SurlServer.StartAsync(options);
string smtpsUrl = $"{server.BoundUrls[0]}";
string imapsUrl = $"{server.BoundUrls[1]}";
string smtpUrl = $"{server.BoundUrls[2]}";
string imapUrl = $"{server.BoundUrls[3]}";

// Deliveries are events. The program counts them as they come and waits for a number, for a bounded time.
var deliveredNames = new List<string>();
var deliverySignal = new SemaphoreSlim(0);
using IDisposable watchingDeliveries = server.OnEvent(
    new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail },
    RecordDeliveryAsync);

var trustTheServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = Encoding.ASCII.GetBytes(server.SelfSignedCertificatePem!) },
};
byte[] lunchMessage = "From: bob@example.com\r\nTo: ann@example.com\r\nSubject: Lunch\r\n\r\nNoon at the usual place.\r\n"u8.ToArray();

if (shouldShowWhy)
{
    CurlRequest passwordLogin = new(HttpMethod.Get, imapsUrl)
    {
        Authentication = new CurlAuthenticationOptions { UserName = "ann@example.com", Password = "annpass" },
    };
    Console.WriteLine($"ann's password over imaps, no protocols=http: {await RunAsync(passwordLogin)}");
    return 0;
}

// The happy path: bob sends with the token, the program waits up to ten seconds for the delivery, ann reads.
Console.WriteLine($"bob sends over smtps with the token: {await RunAsync(Send(smtpsUrl, "bob@example.com", password: null, Token))}");
bool hasArrived = await deliverySignal.WaitAsync(TimeSpan.FromSeconds(10));
string deliveredName = hasArrived ? deliveredNames[0] : "no delivery event within 10 s";
Console.WriteLine($"delivered: {deliveredName}");
Console.WriteLine($"ann reads over imaps with the token: {await RunAsync(Read(imapsUrl, "ann@example.com", password: null, Token))}");

await PrintHowTheMessageWasStoredAsync();

// XOAUTH2 on request, then every way in that stays shut.
Console.WriteLine($"bob sends with XOAUTH2: {await RunAsync(Send(smtpsUrl, "bob@example.com", password: null, Token, mechanism: "AUTH=XOAUTH2"))}");
await deliverySignal.WaitAsync(TimeSpan.FromSeconds(10));
Console.WriteLine($"bob's password over smtps: {await RunAsync(Send(smtpsUrl, "bob@example.com", "bobpass", token: null))}");
Console.WriteLine($"ann's password over imaps: {await RunAsync(Read(imapsUrl, "ann@example.com", "annpass", token: null))}");
Console.WriteLine($"wrong token over smtps: {await RunAsync(Send(smtpsUrl, "bob@example.com", password: null, "wrong-token"))}");
Console.WriteLine($"token over plain smtp: {await RunAsync(Send(smtpUrl, "bob@example.com", password: null, Token))}");
Console.WriteLine($"token over plain imap: {await RunAsync(Read(imapUrl, "ann@example.com", password: null, Token))}");
Console.WriteLine($"token to a recipient outside the domain: {await RunAsync(Send(smtpsUrl, "bob@example.com", password: null, Token, recipient: "carol@elsewhere.org"))}");

// What the server recorded: how many messages are in ann's INBOX, and every login it judged.
await PrintAnnsInboxCountAsync();
PrintJudgedLogins();
return 0;

ValueTask RecordDeliveryAsync(SurlEvent storeEvent, CancellationToken cancellation)
{
    lock (deliveredNames)
    {
        deliveredNames.Add(((StoreChangedEvent)storeEvent).Name);
    }

    deliverySignal.Release();
    return ValueTask.CompletedTask;
}

// What the server stored: the message as it holds it, read straight from the store.
async Task PrintHowTheMessageWasStoredAsync()
{
    SurlMailMessage stored = await server.Mail.ReadMessageAsync("ann@example.com", "INBOX", 1);
    string storedText = Encoding.ASCII.GetString(stored.Bytes.Span);
    bool wasSentWithALogin = storedText.Contains("with ESMTPSA;");
    bool isFromBob = storedText.StartsWith("Return-Path: <bob@example.com>");
    Console.WriteLine($"stored with ESMTPSA, from bob: {wasSentWithALogin && isFromBob}");
}

async Task PrintAnnsInboxCountAsync()
{
    IReadOnlyList<SurlMailboxInfo> annsMailboxes = await server.Mail.ListMailboxesAsync("ann@example.com");
    SurlMailboxInfo inbox = annsMailboxes.Single(mailbox => mailbox.Name == "INBOX");
    Console.WriteLine($"messages in ann's INBOX: {inbox.MessageCount}");
}

void PrintJudgedLogins()
{
    IEnumerable<LoginJudgedEvent> judgedLogins = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged })
        .Cast<LoginJudgedEvent>();
    foreach (LoginJudgedEvent login in judgedLogins)
    {
        string verdict = login.IsAccepted ? "accepted" : "refused";
        Console.WriteLine($"login judged: {login.Scheme} {login.Mechanism} {login.Account} {verdict}");
    }
}

// One request on a client of its own, because a client reuses a connection that is already logged in.
// Returns what the server answered, or the curl error.
async Task<string> RunAsync(CurlRequest request)
{
    await using CurlClient client = CurlClient.Create();
    try
    {
        CurlResponse response = await client.SendAsync(request with { Tls = trustTheServerCertificate }, CancellationToken.None);
        await using Stream body = response.Body;
        string bodyText = await new StreamReader(body, Encoding.ASCII).ReadToEndAsync();
        bool isSend = request.Method == HttpMethod.Put;
        return isSend ? $"SMTP {response.StatusCode}" : bodyText.Trim();
    }
    catch (CurlException failed)
    {
        // A refused login is just its code. A refused MAIL or RCPT keeps the server's reply, which says which.
        int curlCode = (int)failed.Code;
        return curlCode == SendFailedCurlCode ? $"curl error {curlCode}: {failed.Message}" : $"curl error {curlCode}";
    }
}

CurlRequest Send(string url, string user, string? password, string? token, string recipient = "ann@example.com", string? mechanism = null)
{
    return new CurlRequest(HttpMethod.Put, url + "example.com")
    {
        Authentication = new CurlAuthenticationOptions
        {
            UserName = user,
            Password = password,
            XOAuth2Bearer = token,
            LoginOptions = mechanism,
        },
        Mail = new CurlMailOptions { MailFrom = "bob@example.com", MailRecipients = [recipient] },
        Body = CurlContent.FromStream(new MemoryStream(lunchMessage)),
    };
}

CurlRequest Read(string url, string user, string? password, string? token)
{
    return new CurlRequest(HttpMethod.Get, url + "INBOX;UID=1;SECTION=TEXT")
    {
        Authentication = new CurlAuthenticationOptions
        {
            UserName = user,
            Password = password,
            XOAuth2Bearer = token,
        },
    };
}
