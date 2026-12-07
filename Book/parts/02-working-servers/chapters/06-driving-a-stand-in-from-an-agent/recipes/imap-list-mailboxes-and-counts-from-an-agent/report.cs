// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent reports each mailbox of an account with its message and unread counts: surl-mcp starts a mail
// server with folders and seeds mail, curl-mcp files two sent mails over IMAP and reads one, and
// list_mailboxes answers the counts.
// Run: dotnet run report.cs -- <case>
//   report       every mailbox of ann with its counts
//   messages     list_messages for the INBOX and Sent after curl reads message 1: each message's flags
//   validity     the uid_validity of each mailbox, and the same on a second call
//   curl-read    curl reads message 1 of the INBOX: one fewer unread
//   read-message read_message reads message 2: no change
//   owners       bob's report, and ann's again
//   unknown      owners that have no mailbox
//   reset        reset_server: the mail goes, the folders stay
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "report";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

(string serverId, string imapUrl) = await StartMailServerAsync(surl);

bool haveOrdersArrived = await SeedOrdersAsync(surl, serverId);
if (!haveOrdersArrived)
{
    return 1;
}

bool areSentMailsFiled = await FileSentMailsAsync(curl, imapUrl);
if (!areSentMailsFiled)
{
    return 1;
}

switch (scenario)
{
    case "messages":
        await ReadThenShowFlagsAsync(surl, curl, serverId, imapUrl);
        break;
    case "validity":
        await CheckUidValidityAsync(surl, serverId);
        return 0;
    case "curl-read":
        await ReadFirstOrderWithCurlAsync(curl, imapUrl);
        break;
    case "read-message":
        await ReadSecondOrderAsync(surl, serverId);
        break;
    case "owners":
        await ReportAsync(surl, serverId, "bob@example.com");
        break;
    case "unknown":
        await ListUnknownOwnersAsync(surl, serverId);
        return 0;
    case "reset":
        await surl.CallToolAsync("reset_server", new Dictionary<string, object?> { ["server_id"] = serverId });
        break;
}

await ReportAsync(surl, serverId, "ann@example.com");
return 0;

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

// IMAP on a free port: ann has three extra folders, bob only an INBOX.
static async Task<(string ServerId, string ImapUrl)> StartMailServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "imap://127.0.0.1:0" },
        ["arguments"] = new[]
        {
            "--mail-domain", "example.com",
            "--mailbox", "ann@example.com:annpass;folders=Sent,Drafts,Archive",
            "--mailbox", "bob@example.com:bobpass",
        },
    });
    JsonElement answer = started.StructuredContent!.Value;
    string serverId = answer.GetProperty("server_id").GetString()!;
    string imapUrl = answer.GetProperty("bound_urls")[0].GetString()!;
    return (serverId, imapUrl);
}

// Three orders arrive in ann's INBOX; each seed is waited for by its delivery event, with a bound.
static async Task<bool> SeedOrdersAsync(McpClient surl, string serverId)
{
    long lastSequence = 0;
    for (int order = 1; order <= 3; order++)
    {
        string orderMessage = $"From: shop@example.com\r\nTo: ann@example.com\r\nSubject: Order {order} shipped\r\n\r\nOrder {order} is on its way.\r\n";
        await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["to"] = "ann@example.com",
            ["message"] = orderMessage,
        });
        CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["kinds"] = new[] { "store_changed" },
            ["after_sequence"] = lastSequence,
            ["timeout_ms"] = 10000,
        });
        JsonElement answer = waited.StructuredContent!.Value;
        if (answer.TryGetProperty("timed_out", out _))
        {
            Console.WriteLine($"order {order} did not arrive within 10 s");
            return false;
        }

        lastSequence = answer.GetProperty("event").GetProperty("sequence").GetInt64();
    }

    return true;
}

// Ann's mail client files two sent mails over IMAP APPEND; the curl tool is that client.
static async Task<bool> FileSentMailsAsync(McpClient curl, string imapUrl)
{
    foreach (string sentMail in new[] { "sent1.eml", "sent2.eml" })
    {
        JsonElement filed = await RunCurlAsync(curl, "-u", "ann@example.com:annpass", "-T", sentMail, imapUrl + "Sent");
        if (filed.GetProperty("exitCode").GetInt32() != 0)
        {
            Console.WriteLine($"{sentMail} was not filed");
            return false;
        }
    }

    return true;
}

static async Task ReadFirstOrderWithCurlAsync(McpClient curl, string imapUrl)
{
    await RunCurlAsync(curl, "-u", "ann@example.com:annpass", imapUrl + "INBOX;UID=1");
}

static async Task ReadThenShowFlagsAsync(McpClient surl, McpClient curl, string serverId, string imapUrl)
{
    await ReadFirstOrderWithCurlAsync(curl, imapUrl);
    foreach (string mailbox in new[] { "INBOX", "Sent" })
    {
        CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["owner"] = "ann@example.com",
            ["mailbox"] = mailbox,
        });
        foreach (JsonElement message in listed.StructuredContent!.Value.GetProperty("messages").EnumerateArray())
        {
            IEnumerable<string?> flagNames = message
                .GetProperty("flags")
                .EnumerateArray()
                .Select(flag => flag.GetString());
            string flags = string.Join(" ", flagNames);
            Console.WriteLine($"list_messages {mailbox} UID {message.GetProperty("uid")}: flags [{flags}]");
        }
    }
}

static async Task CheckUidValidityAsync(McpClient surl, string serverId)
{
    JsonElement firstListing = await ListMailboxesAsync(surl, serverId, "ann@example.com");
    JsonElement secondListing = await ListMailboxesAsync(surl, serverId, "ann@example.com");
    IEnumerable<long> firstValidities = firstListing
        .GetProperty("mailboxes")
        .EnumerateArray()
        .Select(mailbox => mailbox.GetProperty("uid_validity").GetInt64());
    IEnumerable<long> secondValidities = secondListing
        .GetProperty("mailboxes")
        .EnumerateArray()
        .Select(mailbox => mailbox.GetProperty("uid_validity").GetInt64());
    bool isEveryValidityPositive = firstValidities.All(validity => validity > 0);
    bool isEveryValidityUnchanged = firstValidities
        .Zip(secondValidities)
        .All(pair => pair.First == pair.Second);
    Console.WriteLine($"uid_validity positive on every mailbox: {isEveryValidityPositive}");
    Console.WriteLine($"uid_validity the same on a second call: {isEveryValidityUnchanged}");
}

static async Task ReadSecondOrderAsync(McpClient surl, string serverId)
{
    CallToolResult read = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "ann@example.com",
        ["mailbox"] = "INBOX",
        ["uid"] = 2,
    });
    string messageText = read.StructuredContent!.Value.GetProperty("text").GetString()!;
    string subjectLine = messageText.Split("\r\n")[2];
    Console.WriteLine($"read_message UID 2: {subjectLine}");
}

static async Task ListUnknownOwnersAsync(McpClient surl, string serverId)
{
    foreach (string owner in new[] { "ann", "nobody@example.com" })
    {
        CallToolResult listed = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["owner"] = owner,
        });
        string outcome = listed.IsError == true ? "tool error" : "listed";
        string answerText = listed.Content.OfType<TextContentBlock>().Single().Text;
        Console.WriteLine($"{owner}: {outcome}, {answerText}");
    }
}

// list_mailboxes answers the structured content {"mailboxes": [{name, message_count, unseen_count, uid_validity}]}.
static async Task<JsonElement> ListMailboxesAsync(McpClient surl, string serverId, string owner)
{
    CallToolResult listed = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = owner,
    });
    return listed.StructuredContent!.Value.Clone();
}

static async Task ReportAsync(McpClient surl, string serverId, string owner)
{
    JsonElement listing = await ListMailboxesAsync(surl, serverId, owner);
    foreach (JsonElement mailbox in listing.GetProperty("mailboxes").EnumerateArray())
    {
        string name = mailbox.GetProperty("name").GetString()!;
        JsonElement messageCount = mailbox.GetProperty("message_count");
        JsonElement unseenCount = mailbox.GetProperty("unseen_count");
        Console.WriteLine($"{owner} {name}: {messageCount} messages, {unseenCount} unseen");
    }
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s keeps the progress meter out.
static async Task<JsonElement> RunCurlAsync(McpClient curl, params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments.Prepend("-s").ToArray(),
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
