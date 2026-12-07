// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent forwards a role address: surl-mcp runs a mail server whose alias sends support@ to two
// mailboxes, curl-mcp's curl tool mails support@ as a form would, and surl-mcp's events and message
// tools show that both people got it.
// Run: dotnet run forward-mail.cs -- <case>
//   forward        the form mails support@; Ann and Bob each get it (the default)
//   to-field       the To field of the stored copy
//   sender         the sending account's own mailbox
//   one-copy       one message to support@ and ann@ together
//   seed           seed_mail to support@, with no SMTP
//   login          an IMAP login as the alias
//   also-mailbox   an alias that is also a mailbox
//   no-mailbox     an alias whose target is no mailbox
//   outside        an alias whose target is outside the domain
//   quiet          a wait for a third delivery, which never comes
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "forward";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

CallToolResult started = await StartMailServerAsync(surl, AliasFor(scenario));
if (started.IsError == true)
{
    JsonElement refusal = started.StructuredContent!.Value;
    Console.WriteLine($"start_server refused: {refusal.GetProperty("exit_code")} {refusal.GetProperty("exit_code_name")}: {refusal.GetProperty("lines")[0]}");
    return 2;
}

JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string smtpUrl = server.GetProperty("bound_urls")[0].GetString()!;
string imapUrl = server.GetProperty("bound_urls")[1].GetString()!;
long lastSequence = 0;

if (scenario == "login")
{
    // An alias is an address, not an account: the server has no login for it.
    JsonElement denied = await RunCurlAsync(curl, "-u", "support@example.com:annpass", imapUrl + "INBOX?ALL");
    Console.WriteLine($"login as support@example.com: curl exit {denied.GetProperty("exitCode")}");
    return 0;
}

// The form mails support@ (and, in one-copy, ann@ as well), or the test seeds the store through the alias.
if (scenario == "seed")
{
    await SeedHelpRequestAsync(surl, serverId);
}
else
{
    Console.WriteLine($"support@: curl exit {await SendAsFormAsync("support@example.com")}");
}

// Delivery is asynchronous: each delivery is a store_changed event, and the program waits for two, with a bound.
List<string> firstDeliveries = await WaitForDeliveriesAsync(2);
Console.WriteLine($"delivered: {string.Join(", ", firstDeliveries.Order())}");

if (scenario == "one-copy")
{
    Console.WriteLine($"support@ and ann@: curl exit {await SendAsFormAsync("support@example.com", "ann@example.com")}");

    // Deliveries happen in order. A marker for the form, delivered last, shows nothing is still on its way.
    Console.WriteLine($"marker: curl exit {await SendAsFormAsync("form@example.com")}");
    List<string> laterDeliveries = await WaitForDeliveriesAsync(3);
    string copiesToPeople = string.Join(", ", laterDeliveries.Take(2).Order());
    Console.WriteLine($"then delivered: {copiesToPeople}, {laterDeliveries[2]}");
}

if (scenario == "quiet")
{
    await PrintThirdDeliveryTimeoutAsync(surl, serverId, lastSequence);
    return 0;
}

// The test: what each mailbox holds, read with surl-mcp's message tools.
switch (scenario)
{
    case "to-field":
        await PrintStoredCopyRecipientAsync(surl, serverId);
        break;
    case "sender":
        Console.WriteLine($"form@example.com holds {await CountInboxMessagesAsync(surl, serverId, "form@example.com")}");
        break;
    case "one-copy":
        foreach (string owner in new[] { "ann@example.com", "bob@example.com", "form@example.com" })
        {
            Console.WriteLine($"{owner} holds {await CountInboxMessagesAsync(surl, serverId, owner)}");
        }

        break;
    default:
        foreach (string owner in new[] { "ann@example.com", "bob@example.com" })
        {
            string messageText = await ReadInboxMessageAsync(surl, serverId, owner, 1);
            Console.WriteLine($"{owner}: {SubjectOf(messageText)}");
        }

        break;
}

return 0;

async Task<int> SendAsFormAsync(params string[] recipients)
{
    string[] recipientArguments = recipients
        .SelectMany(recipient => new[] { "--mail-rcpt", recipient })
        .ToArray();
    JsonElement sent = await RunCurlAsync(curl, ["-u", "form@example.com:formpass", "--mail-from", "form@example.com", .. recipientArguments, "-T", "help.eml", smtpUrl + "example.com"]);
    return sent.GetProperty("exitCode").GetInt32();
}

// Waits, with a bound, for deliveries until this many have come in all, and returns their names in order.
async Task<List<string>> WaitForDeliveriesAsync(int expectedCount)
{
    var deliveredNames = new List<string>();
    while (deliveredNames.Count < expectedCount)
    {
        JsonElement answer = await WaitForStoreChangeAsync(surl, serverId, lastSequence, timeoutMilliseconds: 10000);
        bool hasTimedOut = answer.TryGetProperty("timed_out", out _);
        if (hasTimedOut)
        {
            Console.WriteLine($"only {deliveredNames.Count} of {expectedCount} deliveries within 10 s");
            Environment.Exit(1);
        }

        JsonElement delivery = answer.GetProperty("event");
        lastSequence = delivery.GetProperty("sequence").GetInt64();
        deliveredNames.Add(delivery.GetProperty("name").GetString()!);
    }

    return deliveredNames;
}

static async Task<McpClient> StartHostAsync(string command, string rootVariable, string rootFolder)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

static string AliasFor(string scenario)
{
    return scenario switch
    {
        "also-mailbox" => "ann@example.com=bob@example.com",
        "no-mailbox" => "support@example.com=anne@example.com",
        "outside" => "support@example.com=ann@elsewhere.org",
        _ => "support@example.com=ann@example.com,bob@example.com",
    };
}

// SMTP and IMAP over one mail store for example.com: the form's mailbox, Ann's and Bob's, and one alias.
static async Task<CallToolResult> StartMailServerAsync(McpClient surl, string alias)
{
    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "smtp://127.0.0.1:0", "imap://127.0.0.1:0" },
        ["arguments"] = new[]
        {
            "--mail-domain", "example.com",
            "--mailbox", "form@example.com:formpass",
            "--mailbox", "ann@example.com:annpass",
            "--mailbox", "bob@example.com:bobpass",
            "--mail-alias", alias,
        },
    });
}

static async Task SeedHelpRequestAsync(McpClient surl, string serverId)
{
    await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["to"] = "support@example.com",
        ["message"] = "From: form@example.com\r\nTo: support@example.com\r\nSubject: Cannot log in\r\n\r\nPlease reset my password.\r\n",
    });
}

static async Task<JsonElement> WaitForStoreChangeAsync(McpClient surl, string serverId, long afterSequence, int timeoutMilliseconds)
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["after_sequence"] = afterSequence,
        ["timeout_ms"] = timeoutMilliseconds,
    });
    return waited.StructuredContent!.Value;
}

// Nothing else is coming, so this wait runs out its bound.
static async Task PrintThirdDeliveryTimeoutAsync(McpClient surl, string serverId, long afterSequence)
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["after_sequence"] = afterSequence,
        ["timeout_ms"] = 1000,
    });
    bool hasTimedOut = waited.StructuredContent!.Value.TryGetProperty("timed_out", out JsonElement timedOutFlag)
        && timedOutFlag.GetBoolean();
    bool isToolError = waited.IsError == true;
    Console.WriteLine($"third delivery: timed_out {hasTimedOut}, tool error {isToolError}");
}

static async Task PrintStoredCopyRecipientAsync(McpClient surl, string serverId)
{
    string storedCopy = await ReadInboxMessageAsync(surl, serverId, "ann@example.com", 1);
    string toHeader = storedCopy
        .Split("\r\n")
        .First(header => header.StartsWith("To: "));
    bool doesMentionAnnOrBob = storedCopy.Contains("ann@example.com") || storedCopy.Contains("bob@example.com");
    Console.WriteLine(toHeader);
    Console.WriteLine($"mentions ann or bob: {doesMentionAnnOrBob}");
}

static string SubjectOf(string messageText)
{
    string subjectHeader = messageText
        .Split("\r\n")
        .First(header => header.StartsWith("Subject: "));
    return subjectHeader["Subject: ".Length..];
}

static async Task<int> CountInboxMessagesAsync(McpClient surl, string serverId, string owner)
{
    CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = owner,
        ["mailbox"] = "INBOX",
    });
    return listed.StructuredContent!.Value.GetProperty("messages").GetArrayLength();
}

static async Task<string> ReadInboxMessageAsync(McpClient surl, string serverId, string owner, long uid)
{
    CallToolResult read = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = owner,
        ["mailbox"] = "INBOX",
        ["uid"] = uid,
    });
    return read.StructuredContent!.Value.GetProperty("text").GetString()!;
}

// One mail as the form, with curl's own arguments; the answer is JSON text, and -s keeps the progress meter out.
static async Task<JsonElement> RunCurlAsync(McpClient curl, params string[] arguments)
{
    string[] silentArguments = ["-s", .. arguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = silentArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
