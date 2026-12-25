// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Starts HTTP and SMTP on free ports with Surl.Api, hands the bound URLs to the app under test,
// and checks what the server recorded.
// Run: dotnet run hand-ports.cs [-- app|twice|fixed-port]
//   app         one server, handed to the app (the default)
//   twice       two servers at once, as two parallel test runs would start them
//   fixed-port  a second server asking for the port the first one bound
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "app";

await using SurlServer server = await StartTestServerAsync("http://127.0.0.1:0", "smtp://127.0.0.1:0");

switch (scenario)
{
    case "twice":
        await StartASecondServerBesideTheFirstAsync();
        return 0;
    case "fixed-port":
        return await AskForTheFirstServersPortAsync();
}

// BoundUrls is in the order of ListenUrls, port 0 replaced by the port each listener got.
Uri httpUrl = server.BoundUrls[0];
Uri smtpUrl = server.BoundUrls[1];
Console.WriteLine($"the app gets {httpUrl} and {smtpUrl}");
await RunAppAsync(httpUrl, smtpUrl);

// What the server recorded, read from its mail store without a client.
SurlMessagePage inbox = await server.Mail.ListMessagesAsync("app@example.com", "INBOX");
foreach (SurlMessageSummary message in inbox.Messages)
{
    Console.WriteLine($"stored: UID {message.Uid}, {message.Size} bytes");
}

Console.WriteLine($"server stopped: {await server.StopAsync()}");
return 0;

async Task StartASecondServerBesideTheFirstAsync()
{
    await using SurlServer secondServer = await StartTestServerAsync("http://127.0.0.1:0", "smtp://127.0.0.1:0");
    Console.WriteLine($"first:  {string.Join(" ", server.BoundUrls)}");
    Console.WriteLine($"second: {string.Join(" ", secondServer.BoundUrls)}");

    bool isAPortShared = server.BoundUrls.Intersect(secondServer.BoundUrls).Any();
    Console.WriteLine(isAPortShared ? "a port is shared" : "no port is shared");
}

async Task<int> AskForTheFirstServersPortAsync()
{
    try
    {
        await StartTestServerAsync(server.BoundUrls[0].ToString(), "smtp://127.0.0.1:0");
        return 0;
    }
    catch (SurlServerStartException refused)
    {
        Console.WriteLine($"refused: {refused.ExitCode} ({(int)refused.ExitCode})");
        Console.WriteLine(refused.Message);
        return (int)refused.ExitCode;
    }
}

// The test environment: a greeting over HTTP and one mailbox over SMTP, held in memory.
static async Task<SurlServer> StartTestServerAsync(string httpListenUrl, string smtpListenUrl)
{
    var options = new SurlServerOptions { ListenUrls = { httpListenUrl, smtpListenUrl } };
    options.Files["greeting.txt"] = "Welcome aboard.\n"u8.ToArray();
    options.MailDomains.Add("example.com");
    options.Mailboxes.Add("app@example.com:secret");
    return await SurlServer.StartAsync(options);
}

// Stands in for the app under test: it knows its two servers only by the URLs it is handed.
static async Task RunAppAsync(Uri httpUrl, Uri smtpUrl)
{
    await using CurlClient client = CurlClient.Create();
    string greeting = await FetchGreetingAsync(client, httpUrl);

    string message = $"Subject: Welcome\r\n\r\n{greeting}\r\n";
    var mail = new CurlRequest(HttpMethod.Put, $"{smtpUrl}example.com")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "app@example.com", Password = "secret" },
        Mail = new CurlMailOptions { MailFrom = "app@example.com", MailRecipients = ["app@example.com"] },
        Body = CurlContent.FromStream(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(message))),
    };
    CurlResponse sent = await client.SendAsync(mail, CancellationToken.None);
    await sent.Body.DisposeAsync();
    Console.WriteLine($"the app mailed: {greeting} (SMTP {sent.StatusCode})");
}

static async Task<string> FetchGreetingAsync(CurlClient client, Uri httpUrl)
{
    var request = new CurlRequest(HttpMethod.Get, $"{httpUrl}greeting.txt");
    CurlResponse page = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = page.Body;
    string greeting = await new StreamReader(body).ReadToEndAsync();
    return greeting.TrimEnd();
}
