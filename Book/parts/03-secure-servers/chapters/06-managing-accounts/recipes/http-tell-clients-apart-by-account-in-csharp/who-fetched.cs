// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Two services share one in-process server, each with its own account; the test reads back,
// from the server's recorded events and exchanges and from its log, which account fetched what.
// Run: dotnet run who-fetched.cs [-- events|one-client|not-recorded]
//   events        each service fetches its file, one guesses wrong; read who fetched what (the default)
//   one-client    the same fetches, both made through one client and so one connection
//   not-recorded  the same server with RecordExchanges left off
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

string mode = args.Length > 0 ? args[0] : "events";

// One server, two accounts; the log is kept in memory at the verbose level.
var log = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    Accounts = { new SurlAccount("billing", "b1-secret"), new SurlAccount("search", "s1-secret") },
    RecordExchanges = mode != "not-recorded",
    Log = log,
    LogLevel = LogLevel.Verbose,
};
options.Files["invoices.csv"] = "id,total\n1,40\n"u8.ToArray();
options.Files["index.html"] = "<p>search index</p>\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

await FetchAsEachServiceAsync();

if (options.RecordExchanges)
{
    await WaitForEveryExchangeToEndAsync();
}

IReadOnlyList<SurlEvent> logins;
try
{
    logins = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged });
}
catch (InvalidOperationException recordingIsOff)
{
    Console.WriteLine($"FindEvents: {recordingIsOff.GetType().Name}");
    return 1;
}

List<LoginJudgedEvent> judgedLogins = logins.Cast<LoginJudgedEvent>().ToList();
PrintJudgedLogins();
PrintWhatEachAccountFetched("billing");
PrintWhatEachAccountFetched("search");
PrintWhatTheLogSays();
return 0;

// Each service has its own client, so its own connection, and so has a caller with a wrong
// password; one-client sends all three through one client.
async Task FetchAsEachServiceAsync()
{
    await using CurlClient billing = CurlClient.Create();
    await using CurlClient search = CurlClient.Create();
    await using CurlClient stranger = CurlClient.Create();
    bool isOneClient = mode == "one-client";
    CurlClient searchClient = isOneClient ? billing : search;
    CurlClient strangerClient = isOneClient ? billing : stranger;
    Console.WriteLine($"billing GET /invoices.csv: {await GetAsync(billing, "invoices.csv", "billing", "b1-secret")}");
    Console.WriteLine($"search GET /index.html: {await GetAsync(searchClient, "index.html", "search", "s1-secret")}");
    Console.WriteLine($"search, wrong password, GET /invoices.csv: {await GetAsync(strangerClient, "invoices.csv", "search", "guess")}");
}

// The server records an exchange's end a moment after the client has gone: wait, for at most 10 s,
// until every exchange that started has ended, before reading the record.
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

// Every login the server judged: the exchange it was in, the method and the account.
void PrintJudgedLogins()
{
    foreach (LoginJudgedEvent login in judgedLogins)
    {
        string verdict = login.IsAccepted ? "accepted" : "refused";
        Console.WriteLine($"exchange {login.ExchangeId}: {login.Mechanism} {login.Account} {verdict}");
    }
}

// What an account fetched: the request lines of the exchanges in which its login was accepted.
void PrintWhatEachAccountFetched(string account)
{
    HashSet<long?> acceptedExchangeIds = judgedLogins
        .Where(login => login.Account == account && login.IsAccepted)
        .Select(login => login.ExchangeId)
        .ToHashSet();
    IEnumerable<string> fetchedPaths = server
        .FindExchanges(new SurlEventQuery { Account = account })
        .Where(exchange => acceptedExchangeIds.Contains(exchange.ExchangeId))
        .SelectMany(exchange => Encoding.ASCII.GetString(exchange.Received).Split("\r\n"))
        .Where(line => line.StartsWith("GET "))
        .Select(requestLine => requestLine.Split(' ')[1])
        .Distinct();
    Console.WriteLine($"{account} fetched: {string.Join(", ", fetchedPaths)}");
}

// The log says the same in words, and never holds a password.
void PrintWhatTheLogSays()
{
    string logText = log.ToString();
    int acceptedLines = logText
        .Split('\n')
        .Count(line => line.Contains("Login accepted: Digest billing"));
    Console.WriteLine($"log: {acceptedLines} line(s) Login accepted: Digest billing");
    bool doesLogHoldAPassword = logText.Contains("b1-secret") || logText.Contains("s1-secret") || logText.Contains("guess");
    string answer = doesLogHoldAPassword ? "yes" : "no";
    Console.WriteLine($"log holds a password: {answer}");
}

// One GET as a service makes it, logged in with Digest: the status code.
async Task<int> GetAsync(CurlClient client, string path, string user, string password)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}")
    {
        Authentication = new CurlAuthenticationOptions
        {
            UserName = user,
            Password = password,
            HttpAuthentication = HttpAuthenticationMethods.Digest,
        },
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
    return response.StatusCode;
}
