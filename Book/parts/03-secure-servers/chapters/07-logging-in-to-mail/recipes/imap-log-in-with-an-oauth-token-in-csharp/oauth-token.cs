// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A mail client that logs in to IMAP with an OAuth 2.0 token: an in-process Surl server that holds the token
// as an account, and Curl.Api clients that present it over TLS and over plain IMAP.
// Run: dotnet run oauth-token.cs [-- <case>]
//   (no argument)  the token over imaps and over plain imap, then what the server advertised and judged
//   loose          the same token over plain imap on a server with AllowPlaintextAuthentication
//   one            a server that offers OAUTHBEARER alone, and a client that insists on XOAUTH2
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Net.Sockets;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

const string FirstMessage = "INBOX;UID=1;SECTION=TEXT";

string caseName = args.Length > 0 ? args[0] : "default";
bool shouldAllowPlaintextLogin = caseName == "loose";
bool shouldOfferOauthBearerAlone = caseName == "one";

// imaps (TLS, a self-signed certificate) and imap on one mail store. The token is an account with an
// empty user name; ann and bob are the mailboxes.
var options = new SurlServerOptions
{
    ListenUrls = { "imaps://127.0.0.1:0", "imap://127.0.0.1:0" },
    SelfSigned = true,
    AllowPlaintextAuthentication = shouldAllowPlaintextLogin,
    RecordExchanges = true,
};
options.Accounts.Add(new SurlAccount("", "tok-abc123"));
if (shouldOfferOauthBearerAlone)
{
    options.AuthenticationMethods = ["oauthbearer"];
}

options.MailDomains.Add("example.com");
options.Mailboxes.Add("ann@example.com:annpass");
options.Mailboxes.Add("bob@example.com:bobpass");
await using SurlServer server = await SurlServer.StartAsync(options);
await server.Mail.DeliverAsync("ann@example.com", "From: ann@example.com\r\nTo: ann@example.com\r\nSubject: Lunch\r\n\r\nNoon at the usual place.\r\n"u8.ToArray());
string imapsUrl = $"{server.BoundUrls[0]}";
string imapUrl = $"{server.BoundUrls[1]}";

var trustTheServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = Encoding.ASCII.GetBytes(server.SelfSignedCertificatePem!) },
};

switch (caseName)
{
    case "loose":
        await TryTheTokenOverPlainImapAsync();
        break;
    case "one":
        await TryXoauth2AgainstOauthBearerAloneAsync();
        break;
    default:
        await TryEveryLoginAsync();
        break;
}

ShowWhatTheServerJudged();
return 0;

async Task TryTheTokenOverPlainImapAsync()
{
    Console.WriteLine(await FetchAsync("imap, token", imapUrl + FirstMessage, "ann@example.com", "tok-abc123"));
    Console.WriteLine(await FetchAsync("imap, wrong token", imapUrl + FirstMessage, "ann@example.com", "wrong-token"));
    Console.WriteLine(await AuthenticateByHandAsync("imap, raw XOAUTH2, right token", imapUrl, "tok-abc123"));
}

async Task TryXoauth2AgainstOauthBearerAloneAsync()
{
    Console.WriteLine(await FetchAsync("imaps, default mechanism", imapsUrl + FirstMessage, "ann@example.com", "tok-abc123"));
    Console.WriteLine(await FetchAsync("imaps, XOAUTH2 insisted on", imapsUrl + FirstMessage, "ann@example.com", "tok-abc123", "AUTH=XOAUTH2"));
    Console.WriteLine($"imaps advertises: {Advertised("imaps")}");
}

async Task TryEveryLoginAsync()
{
    Console.WriteLine(await FetchAsync("imaps, token", imapsUrl + FirstMessage, "ann@example.com", "tok-abc123"));
    Console.WriteLine(await FetchAsync("imaps, XOAUTH2", imapsUrl + FirstMessage, "ann@example.com", "tok-abc123", "AUTH=XOAUTH2"));
    Console.WriteLine(await FetchAsync("imaps, wrong token", imapsUrl + FirstMessage, "ann@example.com", "wrong-token"));
    Console.WriteLine(await FetchAsync("imaps, bob with the token", imapsUrl + FirstMessage, "bob@example.com", "tok-abc123"));
    Console.WriteLine(await FetchAsync("imap, token", imapUrl + FirstMessage, "ann@example.com", "tok-abc123"));
    Console.WriteLine(await AuthenticateByHandAsync("imap, raw XOAUTH2, right token", imapUrl, "tok-abc123"));
    Console.WriteLine(await AuthenticateByHandAsync("imap, raw XOAUTH2, wrong token", imapUrl, "wrong-token"));
    Console.WriteLine($"imaps advertises: {Advertised("imaps")}");
    Console.WriteLine($"imap advertises: {Advertised("imap")}");
}

// One request on a client of its own, since a client reuses a connection that is already logged in and would
// skip the login: the body, or the curl error. userName is the name the client gives; token what it sends.
async Task<string> FetchAsync(string label, string url, string userName, string token, string? mechanism = null)
{
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, url)
    {
        Authentication = new CurlAuthenticationOptions { UserName = userName, XOAuth2Bearer = token, LoginOptions = mechanism },
        Tls = trustTheServerCertificate,
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body, Encoding.ASCII).ReadToEndAsync();
        return $"{label}: ok: {text.Trim()}";
    }
    catch (CurlException failed)
    {
        return $"{label}: curl error {(int)failed.Code}: {failed.Message}";
    }
}

// Raw IMAP: AUTHENTICATE XOAUTH2 written by hand, whatever the server advertises; prints the tagged reply.
static async Task<string> AuthenticateByHandAsync(string label, string url, string token)
{
    var serverUri = new Uri(url);
    using var connection = new TcpClient(serverUri.Host, serverUri.Port);
    using NetworkStream wire = connection.GetStream();
    string credentials = $"user=ann@example.com\u0001auth=Bearer {token}\u0001\u0001";
    string payload = Convert.ToBase64String(Encoding.ASCII.GetBytes(credentials));
    await wire.WriteAsync(Encoding.ASCII.GetBytes($"a1 AUTHENTICATE XOAUTH2 {payload}\r\na2 LOGOUT\r\n"));
    string replies = await new StreamReader(wire, Encoding.ASCII).ReadToEndAsync();
    string taggedReply = replies.Split("\r\n").First(line => line.StartsWith("a1 "));
    return $"{label}: {taggedReply}";
}

// The mechanisms a listener advertised, read from the first line the server sent in the first exchange it recorded.
string Advertised(string scheme)
{
    SurlExchangeRecord firstExchange = server.FindExchanges(new SurlEventQuery { Scheme = scheme }).First();
    string greeting = Encoding.ASCII.GetString(firstExchange.Sent).Split("\r\n")[0];
    IEnumerable<string> mechanisms = greeting
        .Split(' ', ']')
        .Where(word => word.StartsWith("AUTH="));
    return string.Join(" ", mechanisms);
}

// What the server judged, in order, and on which scheme.
void ShowWhatTheServerJudged()
{
    IEnumerable<LoginJudgedEvent> logins = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged })
        .Cast<LoginJudgedEvent>();
    foreach (LoginJudgedEvent login in logins)
    {
        string verdict = login.IsAccepted ? "accepted" : "refused";
        Console.WriteLine($"login judged: {login.Scheme} {login.Mechanism} {login.Account} {verdict}");
    }
}
