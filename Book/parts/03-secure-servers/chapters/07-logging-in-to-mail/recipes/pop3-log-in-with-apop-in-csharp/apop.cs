// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A POP3 client that logs in with APOP: an in-process Surl server that either names APOP or does not, and
// Curl.Api clients that log in to it, with what the server judged and what crossed the wire read back.
// Run: dotnet run apop.cs [-- <case>]
//   (no argument)  a server that names APOP with AuthenticationMethods: login, digest, wrong password, USER and PASS
//   default        the default server: no timestamp, APOP refused, Curl.Api logs in with CRAM-MD5
//   both           APOP and CRAM-MD5 named together
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string caseName = args.Length > 0 ? args[0] : "apop";
bool isDefaultServer = caseName == "default";
bool isApopAlone = caseName == "apop";

// POP3 for example.com with one mailbox. APOP is not in the default methods: it is named, alone or beside CRAM-MD5.
var options = new SurlServerOptions { ListenUrls = { "pop3://127.0.0.1:0" }, RecordExchanges = true };
options.MailDomains.Add("example.com");
options.Mailboxes.Add("ann@example.com:annpass");
if (!isDefaultServer)
{
    options.AuthenticationMethods = caseName == "both" ? ["apop", "cram-md5"] : ["apop"];
}

await using SurlServer server = await SurlServer.StartAsync(options);
Uri pop3Url = server.BoundUrl;

// The greeting, and a raw APOP with a made-up digest.
string[] rawReplies = await TalkAsync("APOP ann@example.com 0123456789abcdef0123456789abcdef\r\n");
string greeting = rawReplies[0];
bool doesGreetingEndInTimestamp = Regex.IsMatch(greeting, @"^\+OK surl ready <[0-9a-f]+\.\d+@surl>$");
Console.WriteLine($"greeting: {(doesGreetingEndInTimestamp ? "ends in a timestamp" : greeting)}");
Console.WriteLine($"raw APOP: {rawReplies[1]}");

Console.WriteLine($"Curl.Api login: {await LogInAsync("annpass")}");
ShowWhatTheServerJudged();

if (isApopAlone)
{
    await WaitForEveryExchangeToEndAsync();
    CheckTheDigestOnTheWire();
    Console.WriteLine($"wrong password: {await LogInAsync("wrong")}");

    string[] userPassReplies = await TalkAsync("USER ann@example.com\r\nPASS annpass\r\n");
    Console.WriteLine($"USER: {userPassReplies[1]}");
    string[] capabilities = await TalkAsync("CAPA\r\n");
    Console.WriteLine($"CAPA lists SASL: {capabilities.Any(line => line.StartsWith("SASL"))}");
}

return 0;

// Raw POP3: the commands written by hand, every reply read back as lines.
async Task<string[]> TalkAsync(string commands)
{
    using var connection = new TcpClient(pop3Url.Host, pop3Url.Port);
    using NetworkStream wire = connection.GetStream();
    await wire.WriteAsync(Encoding.ASCII.GetBytes(commands + "QUIT\r\n"));
    string replies = await new StreamReader(wire, Encoding.ASCII).ReadToEndAsync();
    return replies.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
}

// One login on a client of its own, since a client reuses a connection that is already logged in.
async Task<string> LogInAsync(string password)
{
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, pop3Url.ToString())
    {
        Authentication = new CurlAuthenticationOptions { UserName = "ann@example.com", Password = password },
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await response.Body.DisposeAsync();
        return "ok";
    }
    catch (CurlException failed)
    {
        return $"curl error {(int)failed.Code}";
    }
}

// What the server judged, and what the client sent.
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

// The exchange of that login: the server's timestamp is in what it sent, the APOP line in what the client sent.
void CheckTheDigestOnTheWire()
{
    SurlExchangeRecord loginExchange = server.FindExchanges(new SurlEventQuery { Scheme = "pop3" })
        .Last(exchange => Encoding.ASCII.GetString(exchange.Received).Contains("APOP ann@"));
    string sentByServer = Encoding.ASCII.GetString(loginExchange.Sent);
    string sentByClient = Encoding.ASCII.GetString(loginExchange.Received);

    string timestamp = Regex.Match(sentByServer, @"<[^>]+>").Value;
    string digest = Regex.Match(sentByClient, @"APOP ann@example\.com ([0-9a-f]{32})").Groups[1].Value;
    string expectedDigest = Convert.ToHexStringLower(MD5.HashData(Encoding.ASCII.GetBytes(timestamp + "annpass")));
    Console.WriteLine($"digest is MD5 of timestamp and password: {digest == expectedDigest}");
    Console.WriteLine($"password on the wire: {sentByClient.Contains("annpass")}");
}
