// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An integration test's whole environment in one in-process Surl.Api server: HTTP, SMTP and IMAP,
// MQTT and Redis. The app talks to all of them with Curl.Api; the test seeds one store and checks
// the others, with no server process started.
// Run: dotnet run whole-environment.cs [-- <case>]
//   (no argument)  the app reads a flag from Redis, then ships order 7
//   flag-off       the test seeds the flag off: the app ships nothing
//   no-extensions  AreExtensionsTurnedOn = false
//   strict         without AllowPlaintextAuthentication
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "right";

// One server, five listeners on free ports; an account for the app and a mailbox for its customer.
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0", "smtp://127.0.0.1:0", "imap://127.0.0.1:0", "mqtt://127.0.0.1:0", "redis://127.0.0.1:0" },
    AllowUploads = true,
    AllowPlaintextAuthentication = scenario != "strict",
    AreExtensionsTurnedOn = scenario != "no-extensions",
};
options.Accounts.Add(new SurlAccount("app", "apppass"));
options.MailDomains.Add("example.com");
options.Mailboxes.Add("ann@example.com:annpass");
options.Topics.Add("orders/#;retain");

SurlServer? startedServer = await TryStartServerAsync(options);
if (startedServer is null)
{
    return 1;
}

await using SurlServer server = startedServer;
Uri httpUrl = server.BoundUrls[0];
Uri smtpUrl = server.BoundUrls[1];
Uri imapUrl = server.BoundUrls[2];
Uri mqttUrl = server.BoundUrls[3];
Uri redisUrl = server.BoundUrls[4];
IEnumerable<string> listeningSchemes = server.BoundUrls.Select(url => url.Scheme);
Console.WriteLine($"listening: {string.Join(" ", listeningSchemes)}");

// The test seeds the app's feature flag straight into the Redis keyspace.
string shippingFlag = scenario == "flag-off" ? "off" : "on";
await server.Keys.SetAsync("feature:shipping", shippingFlag);

bool hasShipped;
try
{
    hasShipped = await RunTheAppAsync();
}
catch (CurlException failed)
{
    Console.WriteLine($"app failed: CurlException {failed.Code}: {failed.Message}");
    return 1;
}

// The test: ann reads her mail over IMAP as a client would; the rest straight from the stores.
string searchResult = await SearchAnnsInboxForTheOrderMailAsync();
SurlRetainedMessage? retained = await WaitForTheRetainedMessageAsync(hasShipped);
string retainedText = retained is null ? "(none)" : Encoding.UTF8.GetString(retained.Payload.Span);

var checks = new (string What, string Actual, string Expected)[]
{
    ("IMAP search for ann's order mail", searchResult.Trim(), "* SEARCH 1"),
    ("file invoice-7.txt", await FileTextAsync("/invoice-7.txt"), "Invoice 7: 3 widgets, 42.00"),
    ("retained on orders/7", retainedText, "shipped"),
    ("redis order:7", await KeyTextAsync("order:7"), "shipped"),
};
foreach ((string what, string actual, string expected) in checks)
{
    bool isAsExpected = actual == expected;
    Console.WriteLine(isAsExpected ? $"{what}: {actual}" : $"FAIL {what}: {actual}, want {expected}");
}

bool didEveryCheckPass = checks.All(check => check.Actual == check.Expected);
return didEveryCheckPass ? 0 : 1;

static async Task<SurlServer?> TryStartServerAsync(SurlServerOptions serverOptions)
{
    try
    {
        return await SurlServer.StartAsync(serverOptions);
    }
    catch (SurlServerStartException refused)
    {
        Console.WriteLine($"start refused: {refused.ExitCode}: {refused.Message}");
        return null;
    }
}

// The app ships order 7 if the flag says so: a Redis read, an upload, a mail, an event, a Redis write.
async Task<bool> RunTheAppAsync()
{
    var login = new CurlAuthenticationOptions { UserName = "app", Password = "apppass" };
    await using CurlClient app = CurlClient.Create();

    string flag = await TextAsync(app, new CurlRequest(HttpMethod.Get, $"{redisUrl}GET/feature:shipping") { Authentication = login });
    string trimmedFlag = flag.Trim();
    Console.WriteLine($"app read feature:shipping = {trimmedFlag}");
    if (trimmedFlag != "on")
    {
        return false;
    }

    await TextAsync(app, new CurlRequest(HttpMethod.Put, $"{httpUrl}invoice-7.txt")
    {
        Authentication = login with { HttpAuthentication = HttpAuthenticationMethods.Digest },
        Body = "Invoice 7: 3 widgets, 42.00\n"u8.ToArray(),
    });
    byte[] shippedMail = "From: app@example.com\r\nTo: ann@example.com\r\nSubject: Order 7 shipped\r\n\r\nOrder 7 is on its way.\r\n"u8.ToArray();
    await TextAsync(app, new CurlRequest(HttpMethod.Put, $"{smtpUrl}example.com")
    {
        Authentication = login,
        Mail = new CurlMailOptions { MailFrom = "app@example.com", MailRecipients = ["ann@example.com"] },
        Body = CurlContent.FromStream(new MemoryStream(shippedMail)),
    });
    await TextAsync(app, new CurlRequest(HttpMethod.Post, $"{mqttUrl}orders/7") { Authentication = login, Body = "shipped"u8.ToArray() });
    await TextAsync(app, new CurlRequest(HttpMethod.Get, $"{redisUrl}SET/order:7/shipped") { Authentication = login });
    Console.WriteLine("app shipped order 7");
    return true;
}

async Task<string> SearchAnnsInboxForTheOrderMailAsync()
{
    await using CurlClient ann = CurlClient.Create();
    var search = new CurlRequest(HttpMethod.Get, $"{imapUrl}INBOX?SUBJECT%20%22Order%207%22")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "ann@example.com", Password = "annpass" },
    };
    return await TextAsync(ann, search);
}

// The MQTT publish is QoS 0, never acknowledged, so the broker may keep it a moment after the app
// is done: the test reads again until it is there, for at most 10 s.
async Task<SurlRetainedMessage?> WaitForTheRetainedMessageAsync(bool isExpected)
{
    SurlRetainedMessage? retainedMessage = await server.Messages.ReadRetainedAsync("orders/7");
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (isExpected && retainedMessage is null && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        retainedMessage = await server.Messages.ReadRetainedAsync("orders/7");
    }

    return retainedMessage;
}

// The body of one request as text.
static async Task<string> TextAsync(CurlClient client, CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
}

async Task<string> FileTextAsync(string path)
{
    try
    {
        SurlFileContents contents = await server.Files.ReadAsync(path);
        return Encoding.UTF8.GetString(contents.Bytes.Span).TrimEnd();
    }
    catch (SurlNotFoundException)
    {
        return "(none)";
    }
}

async Task<string> KeyTextAsync(string key)
{
    try
    {
        SurlKeyContents stored = await server.Keys.GetAsync(key);
        return stored.Text ?? "";
    }
    catch (SurlNotFoundException)
    {
        return "(none)";
    }
}
