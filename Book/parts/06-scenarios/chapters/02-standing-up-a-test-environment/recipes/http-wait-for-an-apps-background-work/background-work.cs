// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An app places an order and returns at once; in the background it uploads a receipt over HTTP and
// mails it over SMTP. The test awaits both events on an in-process Surl.Api server, with no sleep,
// then checks what the server recorded.
// Run: dotnet run background-work.cs [-- no-mail]
//   (no argument)  the app uploads and mails, 1 s after the order
//   no-mail        the app has a bug: it uploads but never mails
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "right";
bool doesTheAppMail = scenario != "no-mail";

// HTTP for receipts and SMTP for mail, on free ports; the event record on.
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0", "smtp://127.0.0.1:0" },
    AllowUploads = true,
    RecordExchanges = true,
};
options.MailDomains.Add("example.com");
options.Mailboxes.Add("app@example.com:apppass;protocols=smtp,http");
options.Mailboxes.Add("ann@example.com:annpass");
await using var server = await SurlServer.StartAsync(options);
Uri httpUrl = server.BoundUrls[0];
Uri smtpUrl = server.BoundUrls[1];

await WarmUpCurlAsync(httpUrl);

// The test: place the order, then wait for the receipt file and the receipt mail together.
await using var app = new OrderApp(httpUrl, smtpUrl, doesTheAppMail);
var clock = Stopwatch.StartNew();
app.PlaceOrder(7, "ann@example.com");
bool didPlaceOrderReturnAtOnce = clock.ElapsedMilliseconds < 500;
Console.WriteLine($"PlaceOrder returned at once: {didPlaceOrderReturnAtOnce}");

// A wait returns as soon as its event comes; the timeout only bounds a failure.
TimeSpan timeout = doesTheAppMail ? TimeSpan.FromSeconds(30) : TimeSpan.FromSeconds(3);
var receiptFileQuery = new SurlEventQuery { Store = StoreKind.Content, Name = "/receipt-7.txt" };
var receiptMailQuery = new SurlEventQuery { Store = StoreKind.Mail, Name = "ann@example.com" };
Task<SurlEvent> uploaded = server.WaitForEventAsync(receiptFileQuery, timeout);
Task<SurlEvent> mailed = server.WaitForEventAsync(receiptMailQuery, timeout);
await WaitForBothAsync(uploaded, mailed);

ReportHowTheWaitEnded("upload", uploaded);
ReportHowTheWaitEnded("mail", mailed);

bool didBothEventsCome = uploaded.IsCompletedSuccessfully && mailed.IsCompletedSuccessfully;
if (!didBothEventsCome)
{
    return 1;
}

long elapsedMilliseconds = clock.ElapsedMilliseconds;
bool cameAfterTheDelayAndInsideTheTimeout = elapsedMilliseconds >= 1000 && elapsedMilliseconds < 30000;
Console.WriteLine($"both came after the app's 1 s delay and well inside the timeout: {cameAfterTheDelayAndInsideTheTimeout}");

await ShowWhatTheServerRecordedAsync();
return 0;

// One untimed request first: the first Curl.Api request in a process is slow to start.
async Task WarmUpCurlAsync(Uri url)
{
    await using CurlClient warmUpClient = CurlClient.Create();
    var headRequest = new CurlRequest(HttpMethod.Head, $"{url}");
    CurlResponse warmUpResponse = await warmUpClient.SendAsync(headRequest, CancellationToken.None);
    await warmUpResponse.Body.DisposeAsync();
}

async Task WaitForBothAsync(Task<SurlEvent> firstWait, Task<SurlEvent> secondWait)
{
    try
    {
        await Task.WhenAll(firstWait, secondWait);
    }
    catch (TimeoutException)
    {
        // WhenAll throws the first failure; each task says how it ended.
    }
}

void ReportHowTheWaitEnded(string whatWasAwaited, Task<SurlEvent> wait)
{
    if (!wait.IsCompletedSuccessfully)
    {
        string failureMessage = wait.Exception!.InnerException!.Message;
        Console.WriteLine($"{whatWasAwaited} event: {failureMessage}");
        return;
    }

    var storeChange = (StoreChangedEvent)wait.Result;
    Console.WriteLine($"{whatWasAwaited} event: {storeChange.Change} {storeChange.Name}");
}

// What the server recorded, read without a client.
async Task ShowWhatTheServerRecordedAsync()
{
    SurlFileContents receipt = await server.Files.ReadAsync("/receipt-7.txt");
    Console.Write($"receipt file: {Encoding.UTF8.GetString(receipt.Bytes.Span)}");

    SurlMessagePage inbox = await server.Mail.ListMessagesAsync("ann@example.com", "INBOX");
    SurlMailMessage mail = await server.Mail.ReadMessageAsync("ann@example.com", "INBOX", inbox.Messages[0].Uid);
    string subjectLine = Encoding.UTF8.GetString(mail.Bytes.Span)
        .Split("\r\n")
        .First(line => line.StartsWith("Subject: "));
    Console.WriteLine($"mail: {subjectLine}");
}

// The app under test. PlaceOrder starts the work and returns; the work runs on its own.
sealed class OrderApp(Uri httpUrl, Uri smtpUrl, bool sendsMail) : IAsyncDisposable
{
    private readonly CurlClient client = CurlClient.Create();
    private Task backgroundWork = Task.CompletedTask;

    public void PlaceOrder(int orderNumber, string customer)
    {
        backgroundWork = Task.Run(() => SendReceiptAsync(orderNumber, customer));
    }

    private async Task SendReceiptAsync(int orderNumber, string customer)
    {
        await Task.Delay(TimeSpan.FromSeconds(1));
        string receipt = $"Receipt for order {orderNumber}: 3 widgets, 42.00\n";
        await UploadReceiptAsync(orderNumber, receipt);
        if (!sendsMail)
        {
            return;
        }

        await MailReceiptAsync(orderNumber, customer, receipt);
    }

    private async Task UploadReceiptAsync(int orderNumber, string receipt)
    {
        var upload = new CurlRequest(HttpMethod.Put, $"{httpUrl}receipt-{orderNumber}.txt")
        {
            Authentication = new CurlAuthenticationOptions
            {
                UserName = "app@example.com",
                Password = "apppass",
                HttpAuthentication = HttpAuthenticationMethods.Digest,
            },
            Body = Encoding.UTF8.GetBytes(receipt),
        };
        CurlResponse uploadResponse = await client.SendAsync(upload, CancellationToken.None);
        await uploadResponse.Body.DisposeAsync();
    }

    private async Task MailReceiptAsync(int orderNumber, string customer, string receipt)
    {
        string message =
            $"From: app@example.com\r\nTo: {customer}\r\nSubject: Your receipt for order {orderNumber}\r\n\r\n" +
            receipt.Replace("\n", "\r\n");
        var mail = new CurlRequest(HttpMethod.Put, $"{smtpUrl}example.com")
        {
            Authentication = new CurlAuthenticationOptions { UserName = "app@example.com", Password = "apppass" },
            Mail = new CurlMailOptions { MailFrom = "app@example.com", MailRecipients = [customer] },
            Body = CurlContent.FromStream(new MemoryStream(Encoding.UTF8.GetBytes(message))),
        };
        CurlResponse mailResponse = await client.SendAsync(mail, CancellationToken.None);
        await mailResponse.Body.DisposeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await backgroundWork;
        await client.DisposeAsync();
    }
}
