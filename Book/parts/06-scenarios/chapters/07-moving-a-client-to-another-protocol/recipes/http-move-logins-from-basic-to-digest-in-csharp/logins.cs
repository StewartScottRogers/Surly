// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of moving HTTP logins from Basic to Digest: an in-process server accepts both during the move,
// each client logs in its own way, and the server's recorded logins name the clients still on Basic.
// Run: dotnet run logins.cs [-- challenge|wrong|any|cutover]
//   (no argument) the old client with Basic, the new one with Digest, and what the server recorded
//   challenge     what a request with no login is offered during the move
//   wrong         a Basic login with the wrong password during the move
//   any           a client that lets curl pick the method from the challenge
//   cutover       a server that takes Digest only, which is surl's default over plain HTTP
#:package Surly.Surl.Api@0.1.17
#:package Surly.Curl.Api@0.4.0-preview.13

using System.Text;
using Curl.Api;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

const string BillingPassword = "b1lling";
const string SearchPassword = "s3arch";

string scenario = args.Length > 0 ? args[0] : "move";

// The server: one account per client. Basic over plain HTTP is refused unless
// AllowPlaintextAuthentication says otherwise, so the move is the loosened server and "cutover" is not.
bool shouldAllowPlaintextPasswords = scenario != "cutover";
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    Accounts = { new SurlAccount("billing", BillingPassword), new SurlAccount("search", SearchPassword) },
    AllowPlaintextAuthentication = shouldAllowPlaintextPasswords,
    RecordExchanges = true,
    Log = serverLog,
    LogLevel = LogLevel.Verbose,
};
options.Files["report.txt"] = "quarterly report\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

switch (scenario)
{
    case "move":
        await LogInAndReport("billing, Basic", "billing", BillingPassword, HttpAuthenticationMethods.Basic);
        await LogInAndReport("search, Digest", "search", SearchPassword, HttpAuthenticationMethods.Digest);
        ReportJudgedLogins();
        Console.WriteLine($"still sending Basic: {string.Join(", ", AccountsAcceptedWith("Basic"))}");
        Console.WriteLine($"moved to Digest: {string.Join(", ", AccountsAcceptedWith("Digest"))}");
        Console.WriteLine($"log holds a password: {(DoesLogHoldAPassword() ? "yes" : "no")}");
        break;
    case "challenge":
        await FetchWithoutLogin();
        break;
    case "wrong":
        await LogInAndReport("billing, Basic, wrong password", "billing", "wrong", HttpAuthenticationMethods.Basic);
        ReportJudgedLogins();
        break;
    case "any":
        await LogInAndReport("billing, any method", "billing", BillingPassword, HttpAuthenticationMethods.Any);
        ReportJudgedLogins();
        break;
    case "cutover":
        await LogInAndReport("billing, Basic", "billing", BillingPassword, HttpAuthenticationMethods.Basic);
        await FetchWithoutLogin();
        await LogInAndReport("search, Digest", "search", SearchPassword, HttpAuthenticationMethods.Digest);
        await LogInAndReport("billing, any method", "billing", BillingPassword, HttpAuthenticationMethods.Any);
        Console.WriteLine($"Basic logins judged: {AccountsAcceptedWith("Basic").Count()}");
        Console.WriteLine($"requests that arrived with Basic: {CountRequestsThatArrivedWithBasic()}");
        break;
}

return 0;

Task FetchWithoutLogin() => FetchAndReport("no login", login: null);

Task LogInAndReport(string label, string user, string password, HttpAuthenticationMethods method)
{
    var login = new CurlAuthenticationOptions
    {
        UserName = user,
        Password = password,
        HttpAuthentication = method,
    };
    return FetchAndReport(label, login);
}

// One GET through a client of its own, so a connection of its own: the status and what a 401 or 403 offers.
async Task FetchAndReport(string label, CurlAuthenticationOptions? login)
{
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}report.txt")
    {
        Authentication = login,
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
    Console.WriteLine($"{label}: {response.StatusCode}");

    bool isRefused = response.StatusCode is 401 or 403;
    if (!isRefused)
    {
        return;
    }

    List<string> offeredSchemes = response.Headers
        .Where(header => header.Key.Equals("WWW-Authenticate", StringComparison.OrdinalIgnoreCase))
        .Select(header => header.Value.Split(' ')[0])
        .ToList();
    string offered = offeredSchemes.Count == 0 ? "nothing" : string.Join(", ", offeredSchemes);
    Console.WriteLine($"{response.StatusCode} offers: {offered}");
}

IEnumerable<LoginJudgedEvent> JudgedLogins() =>
    server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged })
        .Cast<LoginJudgedEvent>();

// Every login the server judged: method, account, verdict.
void ReportJudgedLogins()
{
    foreach (LoginJudgedEvent login in JudgedLogins())
    {
        string verdict = login.IsAccepted ? "accepted" : "refused";
        Console.WriteLine($"login judged: {login.Mechanism} {login.Account} {verdict}");
    }
}

// The accounts whose logins with one method were accepted: the clients that use it.
IEnumerable<string> AccountsAcceptedWith(string mechanism) =>
    JudgedLogins()
        .Where(login => login.Mechanism == mechanism)
        .Where(login => login.IsAccepted)
        .Select(login => login.Account)
        .Distinct();

bool DoesLogHoldAPassword()
{
    string logText = serverLog.ToString();
    return logText.Contains(BillingPassword) || logText.Contains(SearchPassword);
}

int CountRequestsThatArrivedWithBasic() =>
    server.Exchanges.Count(exchange => Encoding.ASCII.GetString(exchange.Received).Contains("Authorization: Basic "));
