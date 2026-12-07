// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of how a mail app copes with one IMAP command answered NO: an in-process Surl server fails a
// command on purpose, and the app's fetch, written with Curl.Api, meets the refusal.
// Run: dotnet run fail-a-fetch.cs [-- <case>]
//   (no argument)  the first fetch is answered NO; the same fetch again works
//   search         a SEARCH works while the rule for the fetch still waits
//   retry          the app tries again at once and gets the message on the second try
//   no-retry       the app gives up on the first refusal
//   select         the rule is for SELECT, so the failure comes before any fetch
//   log            the server's own log of the refusal
//   reply          the server's side of the refused fetch, from the recorded exchange
//   count          how often the rule acted, from the rule and from the events
//   missing        a fetch of a message that is not there, after the rule is spent
//   late-rule      no rule at start; one is added during the test, then removed
//   bad-shape      a rule whose reply is not in IMAP's shape
#:package Surly.Surl.Api@0.1.17
#:package Surly.Curl.Api@0.4.0-preview.13

using System.Text;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

const string FirstMessageText = "INBOX;UID=1;SECTION=TEXT";
string scenario = args.Length > 0 ? args[0] : "first-fails";

// The server: IMAP on a free port for example.com, one mailbox, and (unless the case says otherwise) one rule.
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "imap://127.0.0.1:0" },
    RecordExchanges = true,
    Log = serverLog,
    LogLevel = LogLevel.Verbose,
};
options.MailDomains.Add("example.com");
options.Mailboxes.Add("ann@example.com:annpass");
AddTheStartingRule(options);

SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refused)
{
    Console.WriteLine($"refused: {refused.ExitCode}: {refused.Lines[0]}");
    return 2;
}

await using (server)
{
    await DeliverTheShippingNotice();

    switch (scenario)
    {
        case "search":
            Console.WriteLine($"search: {await Read("INBOX?ALL")}");
            Console.WriteLine($"fetch: {await TryRead(FirstMessageText)}");
            break;
        case "retry":
            await FetchWithUpToThreeTries();
            break;
        case "no-retry":
            return await FetchOnceAndGiveUp();
        case "select":
            Console.WriteLine($"search: {await TryRead("INBOX?ALL")}");
            Console.WriteLine($"search again: {await TryRead("INBOX?ALL")}");
            break;
        case "reply":
            await PrintTheServersReplies();
            break;
        case "log":
            await PrintTheServersLogOfTheFault();
            break;
        case "count":
            await CountTheRulesUses();
            break;
        case "missing":
            Console.WriteLine($"refused fetch: {await TryRead(FirstMessageText)}");
            Console.WriteLine($"missing message: {await TryRead("INBOX;UID=99;SECTION=TEXT")}");
            break;
        case "late-rule":
            await AddAndRemoveARuleDuringTheTest();
            break;
        default:
            Console.WriteLine($"fetch 1: {await TryRead(FirstMessageText)}");
            Console.WriteLine($"fetch 2: {await TryRead(FirstMessageText)}");
            break;
    }

    return 0;
}

void AddTheStartingRule(SurlServerOptions serverOptions)
{
    if (scenario == "late-rule")
    {
        return;
    }

    if (scenario == "bad-shape")
    {
        serverOptions.Faults.Add(SurlFault.ProtocolError("250 OK") with { Scheme = "imap", Command = "FETCH" });
        return;
    }

    bool isForSelect = scenario == "select";
    string command = isForSelect ? "SELECT" : "FETCH";
    string reply = isForSelect ? "NO [UNAVAILABLE] store busy" : "NO [SERVERBUG] fetch failed";
    serverOptions.Faults.Add(SurlFault.ProtocolError(reply) with { Scheme = "imap", Command = command, Times = 1 });
}

// The mail the app will fetch, put in the store with no client.
async Task DeliverTheShippingNotice()
{
    byte[] shippingNotice =
        "From: shop@example.com\r\nTo: ann@example.com\r\nSubject: Order 1042 has shipped\r\n\r\nYour order is on its way.\r\n"u8.ToArray();
    await server.Mail.DeliverAsync("ann@example.com", shippingNotice, CancellationToken.None);
}

// The app's own loop: up to three tries, straight away.
async Task FetchWithUpToThreeTries()
{
    for (int attempt = 1; attempt <= 3; attempt++)
    {
        string outcome = await TryRead(FirstMessageText);
        Console.WriteLine($"try {attempt}: {outcome}");
        if (!IsFailure(outcome))
        {
            return;
        }
    }
}

async Task<int> FetchOnceAndGiveUp()
{
    string outcome = await TryRead(FirstMessageText);
    Console.WriteLine($"try 1: {outcome}");
    IReadOnlyList<SurlMailboxInfo> mailboxes = await server.Mail.ListMailboxesAsync("ann@example.com");
    Console.WriteLine($"messages: {mailboxes.Single().MessageCount}");
    return IsFailure(outcome) ? 1 : 0;
}

async Task PrintTheServersReplies()
{
    await TryRead(FirstMessageText);
    await WaitUntilEveryExchangeHasEnded();

    string sentText = string.Concat(server.Exchanges.Select(exchange => Encoding.ASCII.GetString(exchange.Sent)));
    IEnumerable<string> fetchReplies = sentText
        .Split("\r\n")
        .Where(line => Regex.IsMatch(line, "^A00[34] "));
    foreach (string line in fetchReplies)
    {
        Console.WriteLine(line);
    }
}

// The server records an exchange a moment after the client has its answer: look again until
// every exchange that started has ended, for up to 10 s.
async Task WaitUntilEveryExchangeHasEnded()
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

async Task PrintTheServersLogOfTheFault()
{
    await TryRead(FirstMessageText);
    IEnumerable<string> faultLines = serverLog
        .ToString()
        .Split('\n')
        .Where(line => line.Contains("fault"));
    foreach (string line in faultLines)
    {
        string withoutConnectionNumber = Regex.Replace(line.Trim(), @"^#\d+ ", "");
        Console.WriteLine(withoutConnectionNumber);
    }
}

async Task CountTheRulesUses()
{
    await TryRead(FirstMessageText);
    await TryRead(FirstMessageText);
    SurlFaultRule rule = server.Faults.List().Single();
    Console.WriteLine($"rule {rule.Id} remaining: {rule.Remaining}");
    int faultsApplied = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.FaultApplied }).Count;
    Console.WriteLine($"fault applied: {faultsApplied}");
}

async Task AddAndRemoveARuleDuringTheTest()
{
    Console.WriteLine($"before: {await TryRead(FirstMessageText)}");
    SurlFault fetchFailure = SurlFault.ProtocolError("NO [SERVERBUG] fetch failed") with { Scheme = "imap", Command = "FETCH" };
    string ruleId = server.Faults.Add(fetchFailure);
    Console.WriteLine($"with the rule: {await TryRead(FirstMessageText)}");
    Console.WriteLine($"with the rule again: {await TryRead(FirstMessageText)}");
    Console.WriteLine($"removed {ruleId}: {server.Faults.Remove(ruleId)}");
    Console.WriteLine($"after: {await TryRead(FirstMessageText)}");
}

static bool IsFailure(string outcome) => outcome.StartsWith("failed");

// One IMAP read as ann, on a client of its own: a CurlClient keeps its session and its selected folder.
async Task<string> Read(string path)
{
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "ann@example.com", Password = "annpass" },
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();
    return text.Trim();
}

// The same, with a refusal turned into text: the exception type, curl's code and the message.
async Task<string> TryRead(string path)
{
    try
    {
        return await Read(path);
    }
    catch (CurlException failure)
    {
        return $"failed {(int)failure.Code} {failure.Code}: {failure.Message}";
    }
}
