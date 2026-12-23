// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A mail client logs in to an in-process Surl SMTP server and sends one mail with Curl.Api; the
// program then reads back, from the server, which mechanism was judged and what crossed the wire.
// Run: dotnet run log-in.cs [-- <case>]
//   (no argument)  curl's default choice, CRAM-MD5, with the right password
//   wrong          CRAM-MD5 with a wrong password
//   plain          the client insists on PLAIN (LoginOptions AUTH=PLAIN)
//   raw            a client that sends AUTH PLAIN and AUTH LOGIN whatever the server offers
//   loose          AUTH=PLAIN against a server with AllowPlaintextAuthentication
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Net.Sockets;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string caseName = args.Length > 0 ? args[0] : "cram";
bool shouldAllowPlaintextLogin = caseName == "loose";
bool shouldSendWrongPassword = caseName == "wrong";
bool shouldInsistOnPlain = caseName is "plain" or "loose";

// SMTP for example.com, two mailboxes; the server records every exchange so the test can read it.
var options = new SurlServerOptions
{
    ListenUrls = { "smtp://127.0.0.1:0" },
    AllowPlaintextAuthentication = shouldAllowPlaintextLogin,
    RecordExchanges = true,
};
options.MailDomains.Add("example.com");
options.Mailboxes.Add("ann@example.com:annpass");
options.Mailboxes.Add("bob@example.com:bobpass");
await using SurlServer server = await SurlServer.StartAsync(options);
Uri smtpUrl = server.BoundUrl;

if (caseName == "raw")
{
    await LogInByHandWhateverIsOfferedAsync();
    return 0;
}

bool wasSent = await SendOneMailAsync();
await WaitForEveryExchangeToEndAsync();
ShowWhatTheServerJudged();
ShowWhatTheClientPutOnTheWire();
return wasSent ? 0 : 1;

// EHLO, PLAIN with the right password, PLAIN with a wrong one, LOGIN, QUIT; then the replies that matter.
async Task LogInByHandWhateverIsOfferedAsync()
{
    using var connection = new TcpClient(smtpUrl.Host, smtpUrl.Port);
    using NetworkStream wire = connection.GetStream();
    await wire.WriteAsync("EHLO client\r\nAUTH PLAIN AGFubkBleGFtcGxlLmNvbQBhbm5wYXNz\r\nAUTH PLAIN AGFubkBleGFtcGxlLmNvbQB3cm9uZw==\r\nAUTH LOGIN\r\nQUIT\r\n"u8.ToArray());
    string replies = await new StreamReader(wire, Encoding.ASCII).ReadToEndAsync();
    IEnumerable<string> offersAndVerdicts = replies
        .Split("\r\n")
        .Where(line => line.StartsWith("250 ") || line.StartsWith("235") || line.StartsWith("538"));
    foreach (string line in offersAndVerdicts)
    {
        Console.WriteLine(line);
    }
}

// The client: Curl.Api sends SMTP with a stream body. Without LoginOptions it picks the
// strongest mechanism the server offers.
async Task<bool> SendOneMailAsync()
{
    var mail = new CurlRequest(HttpMethod.Put, $"{smtpUrl}example.com")
    {
        Authentication = new CurlAuthenticationOptions
        {
            UserName = "ann@example.com",
            Password = shouldSendWrongPassword ? "wrong" : "annpass",
            LoginOptions = shouldInsistOnPlain ? "AUTH=PLAIN" : null,
        },
        Mail = new CurlMailOptions { MailFrom = "ann@example.com", MailRecipients = ["bob@example.com"] },
        Body = CurlContent.FromStream(new MemoryStream("Subject: Lunch\r\n\r\nNoon at the usual place.\r\n"u8.ToArray())),
    };
    await using CurlClient client = CurlClient.Create();
    try
    {
        CurlResponse sent = await client.SendAsync(mail, CancellationToken.None);
        await sent.Body.DisposeAsync();
        Console.WriteLine($"sent: SMTP {sent.StatusCode}");
        return true;
    }
    catch (CurlException failed)
    {
        Console.WriteLine($"not sent: curl error {(int)failed.Code}: {failed.Message}");
        return false;
    }
}

// The server records an exchange's last bytes and its end a moment after the client has gone: wait,
// for at most 10 s, until every exchange that started has ended.
async Task WaitForEveryExchangeToEndAsync()
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (DateTime.UtcNow < deadline)
    {
        int startedCount = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.ExchangeStarted }).Count;
        int endedCount = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded }).Count;
        if (startedCount == endedCount)
        {
            return;
        }

        await Task.Delay(100);
    }
}

void ShowWhatTheServerJudged()
{
    IEnumerable<LoginJudgedEvent> logins = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged })
        .Cast<LoginJudgedEvent>();
    foreach (LoginJudgedEvent login in logins)
    {
        string verdict = login.IsAccepted ? "accepted" : "refused";
        Console.WriteLine($"login judged: {login.Mechanism} {login.Account} {verdict}");
    }
}

// The AUTH line the client sent, and whether the password crossed the wire as is or in the base64 PLAIN carries.
void ShowWhatTheClientPutOnTheWire()
{
    IEnumerable<string> receivedPerExchange = server.FindExchanges(new SurlEventQuery { Scheme = "smtp" })
        .Select(exchange => Encoding.ASCII.GetString(exchange.Received));
    string sentByClient = string.Concat(receivedPerExchange);
    string authLine = sentByClient.Split("\r\n").FirstOrDefault(line => line.StartsWith("AUTH ")) ?? "(no AUTH)";
    string passwordAsPlainCarriesIt = Convert.ToBase64String("\0ann@example.com\0annpass"u8);
    bool isPasswordOnTheWire = sentByClient.Contains("annpass") || sentByClient.Contains(passwordAsPlainCarriesIt);
    Console.WriteLine($"client sent: {authLine}");
    Console.WriteLine($"password on the wire, as is or in base64: {isPasswordOnTheWire}");
}
