// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// One in-process Surl.Api server for a whole test class, as MSTest's [ClassInitialize] and [ClassCleanup] hold it: started
// once, reset before each test, stopped after the last. A small runner stands in for the framework.
// Run: dotnet run class-fixture.cs [-- reverse|no-reset]
//   (no argument)  the three tests in order, each after a reset
//   reverse        the same tests in the opposite order
//   no-reset       in order, with no reset between tests
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Options.Authentication;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "in-order";
bool shouldResetBeforeEachTest = scenario != "no-reset";

// The runner: the fixture once for the class, a reset before each test, a line per result.
await using ServerFixture fixture = await ServerFixture.StartAsync();
var tests = new ShopTests(fixture);
(string Name, Func<Task> Run)[] testsToRun =
[
    (nameof(ShopTests.Upload_adds_one_report), tests.Upload_adds_one_report),
    (nameof(ShopTests.Signup_sends_one_mail), tests.Signup_sends_one_mail),
    (nameof(ShopTests.Starts_from_the_seeded_state), tests.Starts_from_the_seeded_state),
];
if (scenario == "reverse")
{
    Array.Reverse(testsToRun);
}

var serverAddressesSeen = new HashSet<string>();
int failedCount = 0;
foreach ((string testName, Func<Task> runTest) in testsToRun)
{
    if (shouldResetBeforeEachTest)
    {
        await fixture.ResetAsync();
    }

    serverAddressesSeen.Add($"{fixture.Http} {fixture.Smtp}");
    bool hasPassed = await RunOneTestAsync(testName, runTest);
    if (!hasPassed)
    {
        failedCount++;
    }
}

Console.WriteLine($"server addresses the tests saw: {serverAddressesSeen.Count}");
return failedCount == 0 ? 0 : 1;

static async Task<bool> RunOneTestAsync(string testName, Func<Task> runTest)
{
    try
    {
        await runTest();
        Console.WriteLine($"PASS {testName}");
        return true;
    }
    catch (Exception failure)
    {
        Console.WriteLine($"FAIL {testName}: {failure.Message}");
        return false;
    }
}

// The test class: each test changes the server, then asserts on everything it holds.
sealed class ShopTests(ServerFixture fixture)
{
    public async Task Upload_adds_one_report()
    {
        await fixture.App.UploadReportAsync("report.csv", "id,total\n1,40\n");
        await fixture.AssertAsync(expectedFiles: "config.json, report.csv", expectedMailCount: 0);
    }

    public async Task Signup_sends_one_mail()
    {
        await fixture.App.SignUpAsync("ann@example.com");
        await fixture.AssertAsync(expectedFiles: "config.json", expectedMailCount: 1);
    }

    public async Task Starts_from_the_seeded_state()
    {
        await fixture.AssertAsync(expectedFiles: "config.json", expectedMailCount: 0);
    }
}

// The fixture: one server for the class. ResetAsync puts back what StartAsync gave it.
sealed class ServerFixture : IAsyncDisposable
{
    private readonly SurlServer server;

    private ServerFixture(SurlServer server)
    {
        this.server = server;
        App = new ShopApp(server.BoundUrls[0], server.BoundUrls[1]);
    }

    public Uri Http => server.BoundUrls[0];

    public Uri Smtp => server.BoundUrls[1];

    public ShopApp App { get; }

    public static async Task<ServerFixture> StartAsync()
    {
        var options = new SurlServerOptions
        {
            ListenUrls = { "http://127.0.0.1:0", "smtp://127.0.0.1:0" },
            AllowUploads = true,
        };
        options.Files["config.json"] = "{\"shop\":\"open\"}\n"u8.ToArray();
        options.MailDomains.Add("example.com");
        options.Mailboxes.Add("app@example.com:apppass;protocols=smtp,http");
        options.Mailboxes.Add("ann@example.com:annpass");
        SurlServer server = await SurlServer.StartAsync(options);
        return new ServerFixture(server);
    }

    // Files back to config.json alone, every mailbox empty, accounts as at start.
    public Task ResetAsync()
    {
        return server.ResetAsync();
    }

    // The served files, by name, and the number of messages in ann's inbox, must be as given.
    public async Task AssertAsync(string expectedFiles, int expectedMailCount)
    {
        SurlFolderPage rootListing = await server.Files.ListAsync("/");
        string actualFiles = string.Join(", ", rootListing.Entries.Select(entry => entry.Name));
        SurlMessagePage inbox = await server.Mail.ListMessagesAsync("ann@example.com", "INBOX");
        int actualMailCount = inbox.Messages.Count;

        bool isAsExpected = actualFiles == expectedFiles && actualMailCount == expectedMailCount;
        if (!isAsExpected)
        {
            throw new Exception($"server holds files [{actualFiles}] and {actualMailCount} mail, want [{expectedFiles}] and {expectedMailCount}");
        }
    }

    public async ValueTask DisposeAsync()
    {
        await App.DisposeAsync();
        await server.DisposeAsync();
    }
}

// The app under test: it uploads reports over HTTP and mails new customers over SMTP.
sealed class ShopApp(Uri httpUrl, Uri smtpUrl) : IAsyncDisposable
{
    private readonly CurlClient client = CurlClient.Create();
    private readonly CurlAuthenticationOptions login = new() { UserName = "app@example.com", Password = "apppass" };

    public Task UploadReportAsync(string fileName, string text)
    {
        var upload = new CurlRequest(HttpMethod.Put, $"{httpUrl}{fileName}")
        {
            Authentication = login with { HttpAuthentication = HttpAuthenticationMethods.Digest },
            Body = Encoding.UTF8.GetBytes(text),
        };
        return SendAsync(upload);
    }

    public Task SignUpAsync(string address)
    {
        string welcomeMessage = $"From: app@example.com\r\nTo: {address}\r\nSubject: Welcome\r\n\r\nThanks for signing up.\r\n";
        var welcomeMail = new CurlRequest(HttpMethod.Put, $"{smtpUrl}example.com")
        {
            Authentication = login,
            Mail = new CurlMailOptions { MailFrom = "app@example.com", MailRecipients = [address] },
            Body = CurlContent.FromStream(new MemoryStream(Encoding.UTF8.GetBytes(welcomeMessage))),
        };
        return SendAsync(welcomeMail);
    }

    private async Task SendAsync(CurlRequest request)
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await response.Body.DisposeAsync();
    }

    public ValueTask DisposeAsync()
    {
        return client.DisposeAsync();
    }
}
