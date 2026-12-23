// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A CI test run against an in-process server: start HTTP and SMTP on free ports, report the
// bound URLs, run the tests, stop the server, and exit with a code the job can act on.
// Run: dotnet run run-in-ci.cs [-- pass|wrong-password|port-taken]
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string mode = args.Length > 0 ? args[0] : "pass";

// port-taken: something else already holds the HTTP port the run asks for.
using var portHolder = new TcpListener(IPAddress.Loopback, 0);
portHolder.Start();
int heldPort = ((IPEndPoint)portHolder.LocalEndpoint).Port;
string httpListenUrl = mode == "port-taken" ? $"http://127.0.0.1:{heldPort}" : "http://127.0.0.1:0";

var options = new SurlServerOptions { ListenUrls = { httpListenUrl, "smtp://127.0.0.1:0" } };
options.Files["greeting.txt"] = "Welcome aboard.\n"u8.ToArray();
options.MailDomains.Add("example.com");
options.Mailboxes.Add("app@example.com:secret");

// A server that cannot start fails the run with surl's own exit code.
SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refused)
{
    Console.WriteLine($"server did not start: {refused.ExitCode} ({(int)refused.ExitCode})");
    return (int)refused.ExitCode;
}

int runExitCode;
try
{
    // Report the bound URLs, in the order of ListenUrls, for the job's log.
    Uri httpUrl = server.BoundUrls[0];
    Uri smtpUrl = server.BoundUrls[1];
    Console.WriteLine($"HTTP_URL={httpUrl}");
    Console.WriteLine($"SMTP_URL={smtpUrl}");

    string password = mode == "wrong-password" ? "wrong" : "secret";
    runExitCode = await RunTestsAsync(httpUrl, smtpUrl, password);

    SurlMessagePage inbox = await ReadInboxAsync(server, shouldWaitForDelivery: runExitCode == 0);
    Console.WriteLine($"server stored {inbox.Messages.Count} message(s)");
}
finally
{
    // Stop the server whatever happened, and fail the run if it did not stop cleanly.
    SurlExitCode stopped = await server.StopAsync();
    Console.WriteLine($"server stopped: {stopped} ({(int)stopped})");
    if (stopped != SurlExitCode.Ok)
    {
        runExitCode = (int)stopped;
    }
}

return runExitCode;

// What the server recorded: the messages in the mailbox the tests mailed. Delivery follows the
// accepted send a moment later, so after a passing run read again until the message is in, for up to 10 s.
static async Task<SurlMessagePage> ReadInboxAsync(SurlServer server, bool shouldWaitForDelivery)
{
    SurlMessagePage inbox = await server.Mail.ListMessagesAsync("app@example.com", "INBOX");
    var waited = Stopwatch.StartNew();
    while (shouldWaitForDelivery && inbox.Messages.Count == 0 && waited.Elapsed.TotalSeconds < 10)
    {
        await Task.Delay(100);
        inbox = await server.Mail.ListMessagesAsync("app@example.com", "INBOX");
    }

    return inbox;
}

// The tests: fetch the greeting over HTTP, mail it over SMTP. Returns 0, or curl's exit code.
static async Task<int> RunTestsAsync(Uri httpUrl, Uri smtpUrl, string password)
{
    await using CurlClient client = CurlClient.Create();
    try
    {
        string greeting = await FetchGreetingAsync(client, httpUrl);
        int smtpStatus = await MailGreetingAsync(client, smtpUrl, password, greeting);
        Console.WriteLine($"mailed: {greeting} (SMTP {smtpStatus})");
        return 0;
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"test failed: {(int)failure.Code} {failure.Code}");
        return (int)failure.Code;
    }
}

static async Task<string> FetchGreetingAsync(CurlClient client, Uri httpUrl)
{
    CurlResponse page = await client.SendAsync(new CurlRequest(HttpMethod.Get, $"{httpUrl}greeting.txt"), CancellationToken.None);
    await using Stream body = page.Body;
    string pageText = await new StreamReader(body).ReadToEndAsync();
    return pageText.TrimEnd();
}

static async Task<int> MailGreetingAsync(CurlClient client, Uri smtpUrl, string password, string greeting)
{
    byte[] message = Encoding.UTF8.GetBytes($"Subject: Greeting\r\n\r\n{greeting}\r\n");
    var mail = new CurlRequest(HttpMethod.Put, $"{smtpUrl}example.com")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "app@example.com", Password = password },
        Mail = new CurlMailOptions { MailFrom = "app@example.com", MailRecipients = ["app@example.com"] },
        Body = CurlContent.FromStream(new MemoryStream(message)),
    };
    CurlResponse sent = await client.SendAsync(mail, CancellationToken.None);
    await sent.Body.DisposeAsync();
    return sent.StatusCode;
}
