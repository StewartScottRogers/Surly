// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent seeds an order confirmation for an address with a typo. seed_mail refuses it as a tool
// error; the agent reads the refusal, picks the mailbox it meant from those it started the server
// with, and seeds that one. The same address over SMTP would have been accepted and lost.
// Run: dotnet run seed-or-correct.cs -- <case>
//   typo        seed for anne@example.com, which has no mailbox (the default)
//   outside     seed for ann@example.org, outside the mail domain
//   malformed   seed for "ann", which is not an address
//   unchanged   seed for anne@example.com, then the mail store's events
//   smtp        send for anne@example.com over SMTP with the curl tool instead
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string OrderConfirmation = "From: shop@example.com\r\nTo: ann@example.com\r\nSubject: Order 1042 confirmed\r\n\r\nThank you for your order.\r\n";

string scenario = args.Length > 0 ? args[0] : "typo";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// A mail server for example.com, with the mailboxes the agent knows about.
string[] knownMailboxes = ["ann@example.com", "shop@example.com"];
JsonElement mailServer = await StartMailServerAsync(surl, knownMailboxes);
string serverId = mailServer.GetProperty("server_id").GetString()!;
string smtpUrl = mailServer.GetProperty("bound_urls")[0].GetString()!;

string recipient = scenario switch
{
    "outside" => "ann@example.org",
    "malformed" => "ann",
    _ => "anne@example.com",
};

if (scenario == "smtp")
{
    await SendOverSmtpAsync(curl, smtpUrl, recipient);
    await ReportWhatTheStoreGotAsync(surl, serverId, recipient);
    return 0;
}

// The seed. A refusal is a tool error whose text names the refusal.
CallToolResult seeded = await SeedAsync(surl, serverId, recipient, OrderConfirmation);
bool isRefused = seeded.IsError == true;
if (!isRefused)
{
    return 0;
}

string refusal = Regex.Match(ReadText(seeded), @"was refused: (\w+)\.").Groups[1].Value;
switch (scenario)
{
    case "unchanged":
        await CountMailStoreChangesAsync(surl, serverId);
        break;
    case "typo" when refusal == "NoSuchAccount":
        await SeedTheMeantMailboxAsync(surl, serverId, knownMailboxes, recipient, refusal);
        break;
    default:
        Console.WriteLine($"refusal {refusal}");
        break;
}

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

static async Task<JsonElement> StartMailServerAsync(McpClient surl, string[] knownMailboxes)
{
    List<string> serverArguments = ["--mail-domain", "example.com", .. knownMailboxes.SelectMany(MailboxOption)];
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "smtp://127.0.0.1:0" },
        ["arguments"] = serverArguments,
    });
    return started.StructuredContent!.Value;
}

static string[] MailboxOption(string mailbox)
{
    string userName = mailbox.Split('@')[0];
    return ["--mailbox", $"{mailbox}:{userName}pass"];
}

// The same mail as an app would send it, over SMTP: accepted, and then?
static async Task SendOverSmtpAsync(McpClient curl, string smtpUrl, string recipient)
{
    string[] curlArguments =
    [
        "-s", "-S", "-u", "shop@example.com:shoppass", "--mail-from", "shop@example.com", "--mail-rcpt", recipient,
        "-T", "order.eml", "-w", "%{response_code}", smtpUrl + "shop.example.com",
    ];
    CallToolResult sent = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(ReadText(sent));
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    string? reply = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString();
    Console.WriteLine($"curl exit {exitCode}, reply {reply}");
}

static async Task ReportWhatTheStoreGotAsync(McpClient surl, string serverId, string recipient)
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["timeout_ms"] = 2000,
    });
    Console.WriteLine($"wait_for_event: {waited.StructuredContent!.Value.GetRawText()}");

    var mailboxQuery = new Dictionary<string, object?> { ["server_id"] = serverId, ["owner"] = recipient };
    CallToolResult listed = await surl.CallToolAsync("list_mailboxes", mailboxQuery);
    Console.WriteLine($"list_mailboxes {recipient}: {ReadText(listed)}");
}

static async Task CountMailStoreChangesAsync(McpClient surl, string serverId)
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
    });
    Console.WriteLine($"mail store changes: {events.StructuredContent!.Value.GetProperty("events").GetArrayLength()}");
}

// The address is in the domain but names no mailbox: the agent picks the one it meant,
// a mailbox it started the server with whose name the address begins with.
static async Task SeedTheMeantMailboxAsync(McpClient surl, string serverId, string[] knownMailboxes, string recipient, string refusal)
{
    string recipientDomain = "@" + recipient.Split('@')[1];
    string meantMailbox = knownMailboxes
        .Where(mailbox => mailbox.EndsWith(recipientDomain))
        .Single(mailbox => recipient.StartsWith(mailbox.Split('@')[0]));
    Console.WriteLine($"refusal {refusal}: seeding {meantMailbox} instead");
    await SeedAsync(surl, serverId, meantMailbox, OrderConfirmation);

    CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = meantMailbox,
        ["mailbox"] = "INBOX",
    });
    Console.WriteLine($"{meantMailbox} holds {listed.StructuredContent!.Value.GetProperty("messages").GetArrayLength()}");
}

static async Task<CallToolResult> SeedAsync(McpClient surl, string serverId, string address, string message)
{
    CallToolResult result = await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["to"] = address,
        ["message"] = message,
    });
    string errorMark = result.IsError == true ? "tool error, " : "";
    Console.WriteLine($"seed_mail {address}: {errorMark}{ReadText(result)}");
    return result;
}

static string ReadText(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
