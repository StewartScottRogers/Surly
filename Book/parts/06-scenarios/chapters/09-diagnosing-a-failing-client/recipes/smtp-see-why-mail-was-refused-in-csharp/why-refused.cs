// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that finds why an app's mail was refused: the app sends through Curl.Api and fails; the test
// waits for the SMTP exchange to end and reads the refused command and reply from Surl.Api's record,
// and surl's reason from its log.
// Run: dotnet run why-refused.cs
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

// SMTP on a free port; every exchange recorded, the verbose log kept. ops@example.com holds at most 200 bytes.
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "smtp://127.0.0.1:0" },
    RecordExchanges = true,
    Log = TextWriter.Synchronized(serverLog),
    LogLevel = LogLevel.Verbose,
};
options.MailDomains.Add("example.com");
options.Mailboxes.Add("ann@example.com:annpass");
options.Mailboxes.Add("ops@example.com:opspass;quota=200");
options.Mailboxes.Add("app@example.com:apppass");
await using SurlServer server = await SurlServer.StartAsync(options);
string smtpUrl = $"{server.BoundUrls[0]}";
byte[] report = Encoding.ASCII.GetBytes("From: app@example.com\r\nTo: ann@example.com\r\nSubject: Nightly report\r\n\r\nAll 42 jobs finished. None failed.\r\n");
long lastSequence = 0;

// The failure as the app's owner meets it, then the diagnosis.
Console.WriteLine($"app, to ann@example.org: {await SendAsTheAppAsync("ann@example.org")}");
Console.WriteLine($"ann's INBOX holds {await CountInboxMessagesAsync("ann@example.com")}");
Console.WriteLine($"refused: {await DescribeRefusalsAsync()}");

// The fix, and the report arriving: delivery is asynchronous, so wait for its event first.
Console.WriteLine($"app, to ann@example.com: {await SendAsTheAppAsync("ann@example.com")}; {await DescribeRefusalsAsync()}");
var deliveryToAnn = new SurlEventQuery { Store = StoreKind.Mail, Name = "ann@example.com/INBOX/;UID=1" };
await server.WaitForEventAsync(deliveryToAnn, TimeSpan.FromSeconds(10));
Console.WriteLine($"ann's INBOX holds {await CountInboxMessagesAsync("ann@example.com")}");

// The other ways a send fails.
Console.WriteLine($"no login: {await SendAsTheAppAsync("ann@example.com", password: null)}");
Console.WriteLine($"  refused: {await DescribeRefusalsAsync()}");
Console.WriteLine($"wrong password: {await SendAsTheAppAsync("ann@example.com", password: "wrongpass")}");
Console.WriteLine($"  refused: {await DescribeRefusalsAsync()}");
Console.WriteLine($"to a full mailbox: {await SendAsTheAppAsync("ops@example.com")}");
Console.WriteLine($"  refused: {await DescribeRefusalsAsync()}");
return 0;

// The app: one send on a fresh CurlClient. It would swallow the exception; the test prints it.
async Task<string> SendAsTheAppAsync(string recipient, string? password = "apppass")
{
    await using CurlClient client = CurlClient.Create();
    CurlAuthenticationOptions? authentication = password is null
        ? null
        : new CurlAuthenticationOptions { UserName = "app@example.com", Password = password };
    var request = new CurlRequest(HttpMethod.Put, smtpUrl + "app.example.com")
    {
        Mail = new CurlMailOptions { MailFrom = "app@example.com", MailRecipients = [recipient] },
        Authentication = authentication,
        Body = report,
    };
    try
    {
        CurlResponse sent = await client.SendAsync(request, CancellationToken.None);
        return $"{sent.StatusCode}";
    }
    catch (CurlException failed)
    {
        return $"CurlException {failed.Code} ({(int)failed.Code}): {failed.Message}";
    }
}

// The diagnosis: wait (at most 10 s) until the exchange has ended, then each reply of 4xx or 5xx with the
// client's line before it, from the record, and surl's reason, from the log lines of that exchange.
async Task<string> DescribeRefusalsAsync()
{
    var exchangeEnded = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded, AfterSequence = lastSequence };
    SurlEvent ended = await server.WaitForEventAsync(exchangeEnded, TimeSpan.FromSeconds(10));
    lastSequence = ended.Sequence;

    SurlExchangeRecord lastExchange = server.Exchanges[^1];
    List<string> refusals = FindRefusals(lastExchange);
    if (refusals.Count == 0)
    {
        return "no refusal";
    }

    string reasonLogLine = FindRefusalReasonInLog(lastExchange.ExchangeId);
    string reason = reasonLogLine[(reasonLogLine.IndexOf('*') + 2)..];
    return $"{string.Join("; ", refusals)}\n  reason: {reason}";
}

static List<string> FindRefusals(SurlExchangeRecord exchange)
{
    var refusals = new List<string>();
    string lastReceivedLine = "";
    foreach (SurlExchangeChunk chunk in exchange.Chunks)
    {
        string chunkText = Encoding.ASCII.GetString(chunk.Bytes.Span).TrimEnd();
        if (chunk.Direction == SurlExchangeDirection.Received)
        {
            lastReceivedLine = chunkText.Split("\r\n")[^1];
            continue;
        }

        bool isRefusal = chunkText.Length > 3 && chunkText[0] is '4' or '5';
        if (isRefusal)
        {
            refusals.Add($"{lastReceivedLine} -> {chunkText}");
        }
    }

    return refusals;
}

string FindRefusalReasonInLog(long exchangeId)
{
    string exchangePrefix = $"#{exchangeId} * ";
    string? reasonLine = serverLog.ToString()
        .Split('\n')
        .Select(logLine => logLine.TrimEnd())
        .LastOrDefault(logLine => logLine.StartsWith(exchangePrefix) && logLine.Contains(" refused"));
    return reasonLine ?? "";
}

async Task<int> CountInboxMessagesAsync(string owner)
{
    IReadOnlyList<SurlMailboxInfo> mailboxes = await server.Mail.ListMailboxesAsync(owner);
    return mailboxes.Single(mailbox => mailbox.Name == "INBOX").MessageCount;
}
