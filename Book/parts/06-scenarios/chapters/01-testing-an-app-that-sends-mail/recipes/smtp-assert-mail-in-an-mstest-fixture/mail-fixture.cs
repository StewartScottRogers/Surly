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
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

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
    public static async Task StartServerAsync(TestContext context)
    {
        bool wasModeGiven = context.Properties.TryGetValue("mode", out object? givenMode);
        mode = wasModeGiven ? (string)givenMode! : "right";
        fixture = new MailFixture();
        await fixture.StartAsync();
    }

    // Once after the last test: stop it.
    [ClassCleanup]
    public static async Task StopServerAsync()
    {
        await fixture.DisposeAsync();
    }

    // Before each test: every mailbox empty again (unless the case turns the reset off).
    [TestInitialize]
    public async Task ResetStoreAsync()
    {
        if (mode == "no-reset")
        {
            return;
        }

        await fixture.ResetAsync();
    }

    private SignupMailer App => new(
        fixture.Smtp,
        copies: mode == "sends-twice" ? 2 : 1,
        alsoMailsAStranger: mode == "stranger",
        mailsTheWrongPerson: mode == "wrong-person");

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
    public Task ResetAsync()
    {
        return server!.ResetAsync();
    }

    // Every message in every mailbox, as "owner: subject", must be exactly the ones given.
    public async Task AssertMailAsync(params string[] expectedMail)
    {
        var mailInTheStore = new List<string>();
        foreach (string owner in Owners)
        {
            mailInTheStore.AddRange(await MailOfAsync(owner));
        }

        if (mailInTheStore.SequenceEqual(expectedMail))
        {
            return;
        }

        Assert.Fail($"the server holds [{string.Join("; ", mailInTheStore)}], want [{string.Join("; ", expectedMail)}]");
    }

    // One owner's INBOX, page by page: each page starts after the last UID read.
    private async Task<List<string>> MailOfAsync(string owner)
    {
        var mail = new List<string>();
        long afterUid = 0;
        bool hasMorePages = true;
        while (hasMorePages)
        {
            SurlMessagePage page = await server!.Mail.ListMessagesAsync(owner, "INBOX", afterUid);
            foreach (SurlMessageSummary summary in page.Messages)
            {
                SurlMailMessage message = await server.Mail.ReadMessageAsync(owner, "INBOX", summary.Uid);
                mail.Add($"{owner}: {SubjectOf(message)}");
                afterUid = summary.Uid;
            }

            hasMorePages = page.HasMore;
        }

        return mail;
    }

    private static string SubjectOf(SurlMailMessage message)
    {
        const string SubjectPrefix = "Subject: ";
        string subjectLine = Encoding.ASCII.GetString(message.Bytes.Span)
            .Split("\r\n")
            .First(line => line.StartsWith(SubjectPrefix));
        return subjectLine[SubjectPrefix.Length..];
    }

    public ValueTask DisposeAsync()
    {
        if (server is null)
        {
            return ValueTask.CompletedTask;
        }

        return server.DisposeAsync();
    }
}

// The app under test: it sends a welcome mail on sign-up, over SMTP with Curl.Api.
sealed class SignupMailer(Uri smtp, int copies, bool alsoMailsAStranger, bool mailsTheWrongPerson)
{
    public async Task SignUpAsync(string signedUp)
    {
        string address = AddressToMail(signedUp);
        // The stranger bug adds a third address.
        string[] recipients = alsoMailsAStranger ? [address, "eve@example.com"] : [address];
        string welcomeMail = $"From: app@example.com\r\nTo: {address}\r\nSubject: Welcome to Example\r\n\r\nThanks for signing up.\r\n";

        await using CurlClient client = CurlClient.Create();
        for (int copy = 0; copy < copies; copy++)
        {
            var send = new CurlRequest(HttpMethod.Put, $"{smtp}example.com")
            {
                Authentication = new CurlAuthenticationOptions { UserName = "app@example.com", Password = "apppass" },
                Mail = new CurlMailOptions { MailFrom = "app@example.com", MailRecipients = recipients },
                Body = CurlContent.FromStream(new MemoryStream(Encoding.ASCII.GetBytes(welcomeMail))),
            };
            CurlResponse sent = await client.SendAsync(send, CancellationToken.None);
            await sent.Body.DisposeAsync();
        }
    }

    // The wrong-person bug mails the other of the two people.
    private string AddressToMail(string signedUp)
    {
        if (!mailsTheWrongPerson)
        {
            return signedUp;
        }

        return signedUp == "ann@example.com" ? "bob@example.com" : "ann@example.com";
    }
}
