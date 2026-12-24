// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test collects every delivery the app makes over SMTP with an OnEvent callback filtered to
// SMTP's mail store changes, so a welcome message the test seeds itself stays out of the list.
// Run: dotnet run collect-deliveries.cs [-- <case>]
//   (no argument)  three orders, to Ann, Bob and Ann; the deliveries collected
//   unfiltered     the same, with a query that leaves out Scheme
//   sizes          the same, and each event's ByteCount beside the stored size
//   two            one order to Ann and Bob in one send
//   unknown        one order to an address with no mailbox
//   replies        the three orders and one to the address with no mailbox; each send's reply
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Collections.Concurrent;
using System.Text;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

string mode = args.Length > 0 ? args[0] : "orders";

// SMTP on a free port for example.com: the shop app's mailbox, Ann's and Bob's.
var options = new SurlServerOptions { ListenUrls = { "smtp://127.0.0.1:0" } };
options.MailDomains.Add("example.com");
options.Mailboxes.Add("shop@example.com:shoppass");
options.Mailboxes.Add("ann@example.com:annpass");
options.Mailboxes.Add("bob@example.com:bobpass");
await using SurlServer server = await SurlServer.StartAsync(options);

// The collector. It runs on the server's event stream, not the test's thread, so it only enqueues.
bool isFilteredToSmtp = mode != "unfiltered";
var collected = new ConcurrentQueue<StoreChangedEvent>();
using IDisposable registration = server.OnEvent(CreateDeliveryQuery(isFilteredToSmtp), (serverEvent, cancellation) =>
{
    collected.Enqueue((StoreChangedEvent)serverEvent);
    return ValueTask.CompletedTask;
});

// The test's own seed, with the collector already listening: a welcome message in Ann's INBOX.
byte[] welcome = Encoding.ASCII.GetBytes("From: shop@example.com\r\nSubject: Welcome\r\n\r\nWelcome to the shop.\r\n");
await server.Mail.DeliverAsync("ann@example.com", welcome, CancellationToken.None);

// The app: one order confirmation per send, each send to its own list of recipients.
string[][] sends = mode switch
{
    "two" => [["ann@example.com", "bob@example.com"]],
    "unknown" => [["cy@example.com"]],
    "replies" => [["ann@example.com"], ["bob@example.com"], ["ann@example.com"], ["cy@example.com"]],
    _ => [["ann@example.com"], ["bob@example.com"], ["ann@example.com"]],
};
await SendOrderConfirmationsAsync(sends);

int expectedDeliveryCount = mode switch
{
    "two" => 2,
    "unknown" => 1,
    "unfiltered" => 4,
    _ => 3,
};
TimeSpan longestWait = mode == "unknown" ? TimeSpan.FromSeconds(2) : TimeSpan.FromSeconds(10);
await WaitForDeliveriesAsync(expectedDeliveryCount, longestWait);

Console.WriteLine($"collected {collected.Count}");
foreach (StoreChangedEvent delivery in collected)
{
    Console.WriteLine(await DescribeDeliveryAsync(delivery));
}

return collected.Count == expectedDeliveryCount ? 0 : 1;

// Every mail store change; filtered, only those that came through an smtp:// listen URL.
static SurlEventQuery CreateDeliveryQuery(bool isFilteredToSmtp)
{
    if (!isFilteredToSmtp)
    {
        return new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail };
    }

    return new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail, Scheme = "smtp" };
}

// Over SMTP with the app's own login, numbering the orders from 1042.
async Task SendOrderConfirmationsAsync(string[][] sends)
{
    await using CurlClient client = CurlClient.Create();
    int orderNumber = 1041;
    foreach (string[] recipients in sends)
    {
        orderNumber++;
        var send = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}shop.example.com")
        {
            Authentication = new CurlAuthenticationOptions { UserName = "shop@example.com", Password = "shoppass" },
            Mail = new CurlMailOptions { MailFrom = "shop@example.com", MailRecipients = recipients },
            Body = Encoding.ASCII.GetBytes($"From: shop@example.com\r\nSubject: Order {orderNumber} confirmed\r\n\r\nThank you.\r\n"),
        };
        CurlResponse sent = await client.SendAsync(send, CancellationToken.None);
        await sent.Body.DisposeAsync();
        if (mode == "replies")
        {
            Console.WriteLine($"reply {sent.StatusCode} to {recipients[0]}");
        }
    }
}

async Task WaitForDeliveriesAsync(int expectedCount, TimeSpan longestWait)
{
    DateTime deadline = DateTime.UtcNow.Add(longestWait);
    while (collected.Count < expectedCount && DateTime.UtcNow < deadline)
    {
        await Task.Delay(50);
    }
}

async Task<string> DescribeDeliveryAsync(StoreChangedEvent delivery)
{
    string description = $"{delivery.Change} {delivery.Name}";
    if (mode == "two")
    {
        return description + $" exchange {delivery.ExchangeId}";
    }

    if (mode == "sizes")
    {
        return description + await CompareWithStoredSizeAsync(delivery);
    }

    return description;
}

// The event's Name holds the owner, the mailbox and the UID, which find the stored message.
async Task<string> CompareWithStoredSizeAsync(StoreChangedEvent delivery)
{
    string[] nameParts = delivery.Name.Split('/');
    string owner = nameParts[0];
    string mailbox = nameParts[1];
    uint uid = uint.Parse(nameParts[2].Split('=')[1]);

    SurlMessagePage page = await server.Mail.ListMessagesAsync(owner, mailbox, uid - 1, 1, CancellationToken.None);
    bool isSameSize = delivery.ByteCount == page.Messages[0].Size;
    string comparison = isSameSize ? "equals" : "differs from";
    return $" ByteCount {comparison} the stored size";
}
