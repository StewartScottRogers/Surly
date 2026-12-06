// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An MSTest class for mail tests. The class's one in-process Surl server starts in [ClassInitialize] and
// stops in [ClassCleanup]; [TestInitialize] empties its store before each test; each test signs someone up
// and asserts on exactly the mail in the store.
// Run: dotnet run mail-fixture.cs [-- --test-parameter mode=<case>]
//   (no argument)  the app sends one welcome mail per sign-up; both tests pass
//   sends-twice    the app has a bug and sends each welcome mail twice
//   no-reset       the store is not emptied between tests
//   stranger       the app also mails eve@example.com, who has no mailbox
//   wrong-person   the app mails bob when ann signs up, and ann when bob signs up
#:sdk MSTest.Sdk@4.5.3
#:package Surly.Surl.Api@0.1.16
#:package Surly.Curl.Api@0.4.0-preview.11

using System.Text;
using Curl.Api;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Surl.Api;

[TestClass]
public sealed class SignupMailTests
{
    private static MailFixture fixture = null!;
    private static string mode = "right";

    // Once for the class: start the server.
    [ClassInitialize]
    public static async Task StartServer(TestContext context)
    {
        mode = context.Properties.TryGetValue("mode", out object? value) ? (string)value! : "right";
        fixture = new MailFixture();
        await fixture.StartAsync();
    }

    // Once after the last test: stop it.
    [ClassCleanup]
    public static async Task StopServer() => await fixture.DisposeAsync();

    // Before each test: every mailbox empty again (unless the case turns the reset off).
    [TestInitialize]
    public async Task ResetStore()
    {
        if (mode != "no-reset")
        {
            await fixture.ResetAsync();
        }
    }

    private SignupMailer App => new(fixture.Smtp, copies: mode == "sends-twice" ? 2 : 1, stranger: mode == "stranger", swap: mode == "wrong-person");

    [TestMethod]
    public async Task Signup_sends_one_welcome_mail()
    {
        await App.SignUpAsync("ann@example.com");
        await fixture.AssertMailAsync("ann@example.com: Welcome to Example");
    }

    [TestMethod]
    public async Task Second_signup_sees_only_its_own_mail()
    {
        await App.SignUpAsync("bob@example.com");
        await fixture.AssertMailAsync("bob@example.com: Welcome to Example");
    }
}

// The helper the class uses: one server, a reset, and an assertion over everything in the store.
public sealed class MailFixture : IAsyncDisposable
{
    // The mailboxes the fixture reads: the app's, the two people it mails, and the catch-all.
    private static readonly string[] Owners = ["app@example.com", "ann@example.com", "bob@example.com", "catchall@example.com"];

    private SurlServer? server;

    public Uri Smtp => server!.BoundUrl;

    public async ValueTask StartAsync()
    {
        var options = new SurlServerOptions { ListenUrls = { "smtp://127.0.0.1:0" } };
        options.MailDomains.Add("example.com");
        options.Mailboxes.Add("app@example.com:apppass");
        options.Mailboxes.Add("ann@example.com:annpass");
        options.Mailboxes.Add("bob@example.com:bobpass");
        // Mail for any other address in example.com lands here instead of being discarded.
        options.Mailboxes.Add("catchall@example.com:catchpass");
        options.MailCatchAlls.Add("example.com=catchall@example.com");
        server = await SurlServer.StartAsync(options);
    }

    // Mail, files and accounts back to how they were at start: every mailbox empty.
    public Task ResetAsync() => server!.ResetAsync();

    // Every message in every mailbox, as "owner: subject", must be exactly the ones given.
    public async Task AssertMailAsync(params string[] want)
    {
        var got = new List<string>();
        foreach (string owner in Owners)
        {
            long afterUid = 0;
            bool more = true;
            while (more)
            {
                SurlMessagePage page = await server!.Mail.ListMessagesAsync(owner, "INBOX", afterUid);
                foreach (SurlMessageSummary summary in page.Messages)
                {
                    SurlMailMessage message = await server.Mail.ReadMessageAsync(owner, "INBOX", summary.Uid);
                    string subject = Encoding.ASCII.GetString(message.Bytes.Span).Split("\r\n").First(line => line.StartsWith("Subject: "))["Subject: ".Length..];
                    got.Add($"{owner}: {subject}");
                    afterUid = summary.Uid;
                }

                more = page.HasMore;
            }
        }

        if (!got.SequenceEqual(want))
        {
            Assert.Fail($"the server holds [{string.Join("; ", got)}], want [{string.Join("; ", want)}]");
        }
    }

    public ValueTask DisposeAsync() => server?.DisposeAsync() ?? ValueTask.CompletedTask;
}

// The app under test: it sends a welcome mail on sign-up, over SMTP with Curl.Api.
sealed class SignupMailer(Uri smtp, int copies, bool stranger, bool swap)
{
    public async Task SignUpAsync(string signedUp)
    {
        // The wrong-person bug mails the other of the two people; the stranger bug adds a third address.
        string address = swap ? (signedUp == "ann@example.com" ? "bob@example.com" : "ann@example.com") : signedUp;
        string[] recipients = stranger ? [address, "eve@example.com"] : [address];
        await using CurlClient client = CurlClient.Create();
        for (int i = 0; i < copies; i++)
        {
            var send = new CurlRequest(HttpMethod.Put, $"{smtp}example.com")
            {
                Authentication = new CurlAuthenticationOptions { UserName = "app@example.com", Password = "apppass" },
                Mail = new CurlMailOptions { MailFrom = "app@example.com", MailRecipients = recipients },
                Body = CurlContent.FromStream(new MemoryStream(Encoding.ASCII.GetBytes($"From: app@example.com\r\nTo: {address}\r\nSubject: Welcome to Example\r\n\r\nThanks for signing up.\r\n"))),
            };
            CurlResponse sent = await client.SendAsync(send, CancellationToken.None);
            await sent.Body.DisposeAsync();
        }
    }
}
