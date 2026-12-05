// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of an app that mails a role address: an in-process Surl server forwards support@ to two
// mailboxes with an alias given through MailAliases, the app sends with Curl.Api, and the test waits
// for the delivery events and reads both mailboxes from the store.
// Run: dotnet run forward-mail.cs [-- <case>]
//   (no argument)  the app mails support@; Ann and Bob each get it
//   arguments      the same alias, given through AdditionalArguments
//   to-field       the To field of the stored copy
//   trace          the lines the server puts above Bob's stored copy
//   seen           the \Seen flag after a store read, then after Ann's own IMAP fetch
//   sender         the sending account's own mailbox
//   one-copy       one message to support@ and ann@ together
//   stored         what the mailboxes hold as soon as the app has its 250, with no wait
//   unknown        a second mail, to an address of the domain that is neither mailbox nor alias
//   elsewhere      a second mail, to an address outside the domain
//   login          IMAP login as the alias
//   also-mailbox   an alias that is also a mailbox
//   no-mailbox     an alias whose target is no mailbox
//   outside        an alias whose target is outside the domain
//   catch-all      an alias with a mistyped target, in a domain whose catch-all is Bob
#:package Surly.Surl.Api@0.1.16
#:package Surly.Curl.Api@0.4.0-preview.11

using System.Collections.Concurrent;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string mode = args.Length > 0 ? args[0] : "solution";

// SMTP for the app and IMAP for the login tests, serving example.com: the form's mailbox, Ann's and Bob's.
var options = new SurlServerOptions { ListenUrls = { "smtp://127.0.0.1:0", "imap://127.0.0.1:0" } };
options.MailDomains.Add("example.com");
foreach (string name in new[] { "form", "ann", "bob" })
{
    options.Mailboxes.Add($"{name}@example.com:{name}pass");
}

string alias = mode switch
{
    "also-mailbox" => "ann@example.com=bob@example.com",
    "no-mailbox" => "support@example.com=anne@example.com",
    "outside" => "support@example.com=ann@elsewhere.org",
    "catch-all" => "support@example.com=ann@example.com,anne@example.com",
    _ => "support@example.com=ann@example.com,bob@example.com",
};
if (mode == "catch-all")
{
    options.MailCatchAlls.Add("example.com=bob@example.com");
}

if (mode == "arguments")
{
    options.AdditionalArguments.Add("--mail-alias");
    options.AdditionalArguments.Add(alias);
}
else
{
    options.MailAliases.Add(alias);
}

SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refused)
{
    Console.WriteLine($"refused: {refused.ExitCode}: {refused.Lines[0]}");
    return 2;
}

await using (server)
{
    string imap = $"{server.BoundUrls[1]}";
    var deliveries = new ConcurrentQueue<string>();
    var waiters = new ConcurrentQueue<(int Count, TaskCompletionSource Done)>();
    using IDisposable watching = server.OnEvent(
        new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail },
        (e, cancellationToken) =>
        {
            deliveries.Enqueue(((StoreChangedEvent)e).Name);
            foreach ((int count, TaskCompletionSource done) in waiters)
            {
                if (deliveries.Count >= count)
                {
                    done.TrySetResult();
                }
            }

            return ValueTask.CompletedTask;
        });

    await using CurlClient client = CurlClient.Create();

    if (mode == "login")
    {
        // An alias is an address, not an account: the server has no login for it.
        try
        {
            var read = new CurlRequest(HttpMethod.Get, $"{imap}INBOX?ALL")
            {
                Authentication = new CurlAuthenticationOptions { UserName = "support@example.com", Password = "annpass" },
            };
            await client.SendAsync(read, CancellationToken.None);
            Console.WriteLine("login as support@example.com: accepted");
            return 1;
        }
        catch (CurlException denied)
        {
            Console.WriteLine($"login as support@example.com: curl error {(int)denied.Code} {denied.Code}");
            return 0;
        }
    }

    // The app: one mail to support@, as the form, then (in one-copy) a second to support@ and ann@ together.
    Console.WriteLine($"support@: SMTP {await Send(["support@example.com"])}");
    if (mode is "stored" or "catch-all")
    {
        // No wait: the server stores a message before it answers 250.
        await PrintCounts("ann@example.com", "bob@example.com");
        return 0;
    }

    if (!await Delivered(2))
    {
        return 1;
    }

    if (mode == "one-copy")
    {
        Console.WriteLine($"support@ and ann@: SMTP {await Send(["support@example.com", "ann@example.com"])}");
    }

    Console.WriteLine($"delivered: {string.Join(", ", deliveries.Take(2).OrderBy(n => n))}");

    // The test: what each mailbox holds, read from the store with no client.
    switch (mode)
    {
        case "to-field":
            SurlMailMessage copy = await server.Mail.ReadMessageAsync("ann@example.com", "INBOX", 1);
            Console.WriteLine(Header(copy, "To: "));
            Console.WriteLine($"mentions ann or bob: {Encoding.ASCII.GetString(copy.Bytes.Span).Contains("ann@example.com") || Encoding.ASCII.GetString(copy.Bytes.Span).Contains("bob@example.com")}");
            break;
        case "trace":
            string stored = Encoding.ASCII.GetString((await server.Mail.ReadMessageAsync("bob@example.com", "INBOX", 1)).Bytes.Span);
            string[] added = stored.Split("\r\n").Take(2).ToArray();
            Console.WriteLine(added[0]);
            Console.WriteLine($"then a Received line: {added[1].StartsWith("Received: ")}");
            Console.WriteLine($"the rest is as sent: {stored[(string.Join("\r\n", added).Length + 2)..] == Text("support@example.com")}");
            break;
        case "seen":
            await server.Mail.ReadMessageAsync("ann@example.com", "INBOX", 1);
            Console.WriteLine($"after ReadMessageAsync, seen: {await Seen()}");
            var fetch = new CurlRequest(HttpMethod.Get, $"{imap}INBOX;UID=1")
            {
                Authentication = new CurlAuthenticationOptions { UserName = "ann@example.com", Password = "annpass" },
            };
            CurlResponse fetched = await client.SendAsync(fetch, CancellationToken.None);
            await fetched.Body.DisposeAsync();
            Console.WriteLine($"after Ann's IMAP fetch, seen: {await Seen()}");
            break;
        case "sender":
            Console.WriteLine($"form@example.com holds {await Count("form@example.com")}");
            break;
        case "one-copy":
            await PrintCounts("ann@example.com", "bob@example.com");
            break;
        case "unknown":
            Console.WriteLine($"anne@: SMTP {await Send(["anne@example.com"])}");
            await PrintCounts("ann@example.com", "bob@example.com", "form@example.com");
            break;
        case "elsewhere":
            try
            {
                Console.WriteLine($"ann@elsewhere.org: SMTP {await Send(["ann@elsewhere.org"])}");
                return 1;
            }
            catch (CurlException refused)
            {
                Console.WriteLine($"ann@elsewhere.org: curl error {(int)refused.Code} {refused.Code}");
                Console.WriteLine($"names reply 550: {refused.Message.Contains("550")}");
            }

            break;
        default:
            foreach (string owner in new[] { "ann@example.com", "bob@example.com" })
            {
                Console.WriteLine($"{owner}: {Header(await server.Mail.ReadMessageAsync(owner, "INBOX", 1), "Subject: ")["Subject: ".Length..]}");
            }

            break;
    }

    return 0;

    // Waits, with a bound, until the store has had this many deliveries in all.
    async Task<bool> Delivered(int count)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        waiters.Enqueue((count, done));
        if (deliveries.Count >= count)
        {
            done.TrySetResult();
        }

        if (await Task.WhenAny(done.Task, Task.Delay(TimeSpan.FromSeconds(10))) == done.Task)
        {
            return true;
        }

        Console.WriteLine($"only {deliveries.Count} of {count} deliveries within 10 s");
        return false;
    }
}

// One mail from the form: Curl.Api sends SMTP with a stream body, logging in with CRAM-MD5.
async Task<int> Send(string[] to)
{
    await using CurlClient app = CurlClient.Create();
    var mail = new CurlRequest(HttpMethod.Put, $"{server.BoundUrls[0]}example.com")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "form@example.com", Password = "formpass" },
        Mail = new CurlMailOptions { MailFrom = "form@example.com", MailRecipients = to },
        Body = CurlContent.FromStream(new MemoryStream(Encoding.ASCII.GetBytes(Text(to[0])))),
    };
    CurlResponse sent = await app.SendAsync(mail, CancellationToken.None);
    await sent.Body.DisposeAsync();
    return sent.StatusCode;
}

// The message the form sends.
string Text(string to) => $"From: form@example.com\r\nTo: {to}\r\nSubject: Cannot log in\r\n\r\nPlease reset my password.\r\n";

// Whether Ann's message has the \Seen flag.
async Task<bool> Seen() => (await server.Mail.ListMessagesAsync("ann@example.com", "INBOX")).Messages[0].Flags.Contains("\\Seen");

// How many messages each mailbox's INBOX holds, one line each.
async Task PrintCounts(params string[] owners)
{
    foreach (string owner in owners)
    {
        Console.WriteLine($"{owner} holds {await Count(owner)}");
    }
}

async Task<int> Count(string owner) => (await server.Mail.ListMessagesAsync(owner, "INBOX")).Messages.Count;

// The value of one header field of a stored message.
string Header(SurlMailMessage message, string name) =>
    Encoding.ASCII.GetString(message.Bytes.Span).Split("\r\n").First(line => line.StartsWith(name));
