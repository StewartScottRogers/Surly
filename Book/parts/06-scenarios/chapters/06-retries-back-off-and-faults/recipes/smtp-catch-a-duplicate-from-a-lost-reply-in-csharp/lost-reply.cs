// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of a mail sender that tries once more when a send fails: the in-process server cuts the
// connection one byte into the reply that confirms the message, and the test counts the copies of
// the order's Message-ID in Ann's mailbox. One copy passes; any other count fails, exit 1.
// Run: dotnet run lost-reply.cs [-- <case>]
//   (none)       the sender with one retry (the default)
//   tries        the same, then what the server sent from its 354 on in each try, and its deliveries
//   no-retry     the sender without a retry
//   cut-before   the cut one byte sooner, at the end of the 354
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "retry";
const string OrderMessageId = "<order-1042@shop.example.com>";

// SMTP on a free port for example.com, recording every exchange. The rule cuts the next SMTP
// connection cleanly once the server has sent 320 bytes: the 319 up to the end of its 354, and one more.
int cutAfterBytes = scenario == "cut-before" ? 319 : 320;
var options = new SurlServerOptions
{
    ListenUrls = { "smtp://127.0.0.1:0" },
    RecordExchanges = true,
};
options.MailDomains.Add("example.com");
options.Mailboxes.Add("shop@example.com:shoppass");
options.Mailboxes.Add("ann@example.com:annpass");
options.Faults.Add(SurlFault.DropConnection() with
{
    Scheme = "smtp",
    AfterBytes = cutAfterBytes,
    Close = FaultClose.Graceful,
    Times = 1,
});
await using SurlServer server = await SurlServer.StartAsync(options);

// The sender under test: one send, and one more if it fails.
int allowedTries = scenario == "no-retry" ? 1 : 2;
await using (CurlClient client = CurlClient.Create(new CurlClientOptions { Timeout = TimeSpan.FromSeconds(10) }))
{
    await SendOrderConfirmationAsync(client, allowedTries);
}

// The test: how many messages in Ann's INBOX carry the order's Message-ID.
int copies = await CountCopiesOfTheOrderAsync();
Console.WriteLine($"{OrderMessageId} stored {copies} time(s)");
bool wasStoredOnce = copies == 1;
Console.WriteLine(wasStoredOnce ? "PASS" : "FAIL: the order was not stored exactly once");

if (scenario == "tries")
{
    await WaitForBothExchangesToEndAsync();
    PrintWhatEachExchangeSentAfterThe354();
    PrintDeliveringExchanges();
}

return wasStoredOnce ? 0 : 1;

async Task SendOrderConfirmationAsync(CurlClient client, int triesAllowed)
{
    for (int attempt = 1; attempt <= triesAllowed; attempt++)
    {
        try
        {
            CurlResponse sent = await client.SendAsync(BuildOrderConfirmation(), CancellationToken.None);
            await sent.Body.DisposeAsync();
            Console.WriteLine($"try {attempt}: SMTP {sent.StatusCode}");
            return;
        }
        catch (CurlException failure)
        {
            Console.WriteLine($"try {attempt}: CurlException {failure.Code}");
        }
    }
}

CurlRequest BuildOrderConfirmation()
{
    string message = "From: shop@example.com\r\nTo: ann@example.com\r\nSubject: Order 1042 confirmed\r\n"
        + $"Message-ID: {OrderMessageId}\r\n\r\nThank you for order 1042.\r\n";
    return new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}shop.example.com")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "shop@example.com", Password = "shoppass" },
        Mail = new CurlMailOptions { MailFrom = "shop@example.com", MailRecipients = ["ann@example.com"] },
        Body = Encoding.ASCII.GetBytes(message),
    };
}

async Task<int> CountCopiesOfTheOrderAsync()
{
    SurlMessagePage inbox = await server.Mail.ListMessagesAsync("ann@example.com", "INBOX");
    int copiesFound = 0;
    foreach (SurlMessageSummary summary in inbox.Messages)
    {
        SurlMailMessage message = await server.Mail.ReadMessageAsync("ann@example.com", "INBOX", summary.Uid);
        string text = Encoding.ASCII.GetString(message.Bytes.Span);
        copiesFound += text.Split("\r\n").Count(line => line == $"Message-ID: {OrderMessageId}");
    }

    return copiesFound;
}

// The client is disposed and has sent QUIT; wait, with a bound, until both exchanges have ended.
async Task WaitForBothExchangesToEndAsync()
{
    var endedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded, Scheme = "smtp" };
    for (int poll = 0; poll < 100; poll++)
    {
        bool haveBothEnded = server.FindEvents(endedQuery).Count >= 2;
        if (haveBothEnded)
        {
            return;
        }

        await Task.Delay(100);
    }
}

void PrintWhatEachExchangeSentAfterThe354()
{
    IEnumerable<SurlExchangeRecord> smtpExchanges = server.Exchanges.Where(exchange => exchange.Scheme == "smtp");
    foreach (SurlExchangeRecord exchange in smtpExchanges)
    {
        PrintSentAfterThe354(exchange);
    }
}

// What the server sent, a reply line at a time, with the bytes it had sent by the end of each.
static void PrintSentAfterThe354(SurlExchangeRecord exchange)
{
    IEnumerable<SurlExchangeChunk> sentChunks = exchange.Chunks.Where(chunk => chunk.Direction == SurlExchangeDirection.Sent);

    long bytesSent = 0;
    long bytesSentByThe354 = -1;
    var repliesAfterThe354 = new List<string>();
    foreach (SurlExchangeChunk chunk in sentChunks)
    {
        bytesSent += chunk.Bytes.Length;
        string reply = Encoding.ASCII.GetString(chunk.Bytes.Span).TrimEnd('\r', '\n');
        bool hasThe354BeenSent = bytesSentByThe354 >= 0;
        if (hasThe354BeenSent)
        {
            repliesAfterThe354.Add(reply);
            continue;
        }

        if (reply.StartsWith("354 "))
        {
            bytesSentByThe354 = bytesSent;
        }
    }

    Console.WriteLine($"exchange {exchange.ExchangeId}: {bytesSentByThe354} bytes to the end of the 354, then {string.Join(" | ", repliesAfterThe354)}");
}

void PrintDeliveringExchanges()
{
    var deliveryQuery = new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail, Scheme = "smtp" };
    IEnumerable<string> deliveringExchangeIds = server.FindEvents(deliveryQuery)
        .Cast<StoreChangedEvent>()
        .Select(delivery => $"{delivery.ExchangeId}");
    Console.WriteLine($"deliveries from exchanges {string.Join(", ", deliveringExchangeIds)}");
}
