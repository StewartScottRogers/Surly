// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that an app cannot mail outside its domains: an in-process surl serves example.com and
// example.org, the app's sends go through Curl.Api, and the refusal is found in the recorded exchange.
// Run: dotnet run foreign-mail.cs
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

const string Billing = "billing@example.com";
const string Invoice = "From: billing@example.com\r\nTo: ann@example.com\r\nSubject: Your invoice\r\n\r\nInvoice 1042 is attached.\r\n";
const string InvoiceCopiedOutside = "From: billing@example.com\r\nTo: ann@example.com\r\nCc: carol@elsewhere.org\r\nSubject: Your invoice\r\n\r\nInvoice 1043 is attached.\r\n";

// SMTP on a free port for two domains; exchanges recorded, a verbose log kept in memory.
var log = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "smtp://127.0.0.1:0" },
    RecordExchanges = true,
    Log = TextWriter.Synchronized(log),
    LogLevel = LogLevel.Verbose,
};
options.MailDomains.Add("example.com");
options.MailDomains.Add("example.org");
options.Mailboxes.Add("billing@example.com:billpass");
options.Mailboxes.Add("ann@example.com:annpass");
options.Mailboxes.Add("sales@example.org:salespass");

await using SurlServer server = await SurlServer.StartAsync(options);
string smtpUrl = $"{server.BoundUrls[0]}";
long lastSequence = 0;

// The app's send to an outside address; then what the server answered its RCPT TO, from the record.
Console.WriteLine($"carol@elsewhere.org: {await SendAsync(Billing, "carol@elsewhere.org", Invoice)}");
Console.WriteLine($"recorded: {RecipientReply(server.Exchanges[^1])}");

Console.WriteLine($"sales@example.org: {await SendAsync(Billing, "sales@example.org", Invoice)}");
Console.WriteLine($"ann@mail.example.com: {await SendAsync(Billing, "ann@mail.example.com", Invoice)}");
Console.WriteLine($"ann@example.com.evil.org: {await SendAsync(Billing, "ann@example.com.evil.org", Invoice)}");

// Letter case: accepted, and the delivery into ann's mailbox comes within ten seconds.
Console.WriteLine($"ANN@EXAMPLE.COM: {await SendAsync(Billing, "ANN@EXAMPLE.COM", Invoice)}");
var deliveryToAnn = new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail, Name = "ann@example.com" };
var delivered = (StoreChangedEvent)await server.WaitForEventAsync(deliveryToAnn, TimeSpan.FromSeconds(10));
Console.WriteLine($"delivered: {delivered.Name}");

// Only the envelope's recipients are judged: not the sender, not the header fields.
Console.WriteLine($"from noreply@elsewhere.org: {await SendAsync("noreply@elsewhere.org", "ann@example.com", Invoice)}");
Console.WriteLine($"Cc carol@elsewhere.org, sent to ann: {await SendAsync(Billing, "ann@example.com", InvoiceCopiedOutside)}");

// The log names each refusal and its reason; StopAsync ends every exchange first.
await server.StopAsync();
IEnumerable<string> refusals = log.ToString()
    .Split('\n')
    .Select(line => line.TrimEnd())
    .Where(line => line.Contains(" refused: "));
foreach (string refusal in refusals)
{
    string withoutTimestamp = refusal[(refusal.IndexOf(' ') + 1)..];
    Console.WriteLine($"log: {withoutTimestamp}");
}

return 0;

// The app's send, on a fresh CurlClient; then a bounded wait until surl has ended the exchange,
// so the record is complete before anyone reads it.
async Task<string> SendAsync(string sender, string recipient, string message)
{
    string outcome = await TrySendAsync(sender, recipient, message);

    var nextSmtpExchangeEnded = new SurlEventQuery
    {
        Kind = SurlEventKind.ExchangeEnded,
        Scheme = "smtp",
        AfterSequence = lastSequence,
    };
    SurlEvent ended = await server.WaitForEventAsync(nextSmtpExchangeEnded, TimeSpan.FromSeconds(10));
    lastSequence = ended.Sequence;
    return outcome;
}

// The status of a sent mail, or the refusal Curl.Api threw for it.
async Task<string> TrySendAsync(string sender, string recipient, string message)
{
    var request = new CurlRequest(HttpMethod.Put, smtpUrl + "app.example.com")
    {
        Mail = new CurlMailOptions { MailFrom = sender, MailRecipients = [recipient] },
        Authentication = new CurlAuthenticationOptions { UserName = Billing, Password = "billpass" },
        Body = Encoding.ASCII.GetBytes(message),
    };

    await using CurlClient client = CurlClient.Create();
    try
    {
        CurlResponse sent = await client.SendAsync(request, CancellationToken.None);
        return $"{sent.StatusCode}";
    }
    catch (CurlException refused)
    {
        return $"CurlException {refused.Code} ({(int)refused.Code}): {refused.Message}";
    }
}

// The client's RCPT TO line and the server's line after it.
static string RecipientReply(SurlExchangeRecord exchange)
{
    string[] lines = exchange.Chunks
        .Select(chunk => Encoding.ASCII.GetString(chunk.Bytes.Span).TrimEnd())
        .ToArray();
    int recipientLineIndex = Array.FindIndex(lines, line => line.StartsWith("RCPT TO:"));
    return $"{lines[recipientLineIndex]} -> {lines[recipientLineIndex + 1]}";
}
