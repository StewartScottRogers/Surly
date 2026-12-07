// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fills a mailbox to its quota through curl-mcp's curl tool and explains the refusal it then
// gets from what surl-mcp recorded: the exchange, the store and the events.
// Run: dotnet run full-mailbox.cs [-- zero]
//   (no argument)  fill the mailbox, send again, then find what frees room
//   zero           start a server whose quota is 0
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string AnnLogin = "ann@example.com:annpass";

string scenario = args.Length > 0 ? args[0] : "fill";
bool shouldStartWithZeroQuota = scenario == "zero";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

CallToolResult started = await StartMailServerAsync(surl, shouldStartWithZeroQuota);
if (started.IsError == true)
{
    PrintStartRefusal(started.StructuredContent!.Value);
    return 1;
}

JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string smtpUrl = server.GetProperty("bound_urls")[0].GetString()!;
string imapUrl = server.GetProperty("bound_urls")[1].GetString()!;
long lastSequence = 0;

Console.WriteLine($"send 1: {await SendNewsletterAsync("ann@example.com")}");
Console.WriteLine($"send 2: {await SendNewsletterAsync("ann@example.com")}");
Console.WriteLine($"send 3: {await SendNewsletterAsync("ann@example.com")}");

string repliesFromRecipientOn = await ReadRepliesOfLastExchangeAsync(surl, serverId);
Console.WriteLine($"replies from RCPT on: {repliesFromRecipientOn}");

Console.WriteLine($"INBOX: {await CountInboxMessagesAsync(surl, serverId, "ann@example.com")} messages");
string storedSizes = await ListStoredSizesAsync(surl, serverId, "ann@example.com");
long sentSize = new FileInfo("newsletter.eml").Length;
Console.WriteLine($"stored sizes: {storedSizes} of {sentSize} sent");

// The store's own delivery obeys the quota too.
CallToolResult seeded = await SeedNewsletterAsync(surl, serverId, "ann@example.com");
string seedText = seeded.Content.OfType<TextContentBlock>().Single().Text;
Console.WriteLine($"seed_mail: isError {seeded.IsError}, {seedText}");

// IMAP APPEND into the full mailbox: curl exits 25, and -v shows the server's line.
JsonElement appended = await RunCurlAsync(curl, "-v", "-u", AnnLogin, "-T", "note.eml", imapUrl + "INBOX");
string refusalLine = FindRefusalLine(StandardErrorOf(appended));
Console.WriteLine($"APPEND: curl exit {appended.GetProperty("exitCode")}, {refusalLine}");

// One full mailbox holds the message back from every recipient; bob alone has room.
string sentToBobAndAnn = await SendNewsletterAsync("bob@example.com", "ann@example.com");
int bobInboxCount = await CountInboxMessagesAsync(surl, serverId, "bob@example.com");
Console.WriteLine($"bob and ann: {sentToBobAndAnn}; bob's INBOX: {bobInboxCount} messages");
Console.WriteLine($"bob alone: {await SendNewsletterAsync("bob@example.com")}");

// \Deleted still counts; EXPUNGE frees the room.
JsonElement marked = await RunCurlAsync(curl, "-u", AnnLogin, "-X", @"STORE 1 +FLAGS (\Deleted)", imapUrl + "INBOX");
Console.WriteLine($"STORE 1 +FLAGS (\\Deleted): {StandardOutputOf(marked)}");
Console.WriteLine($"send with UID 1 deleted: {await SendNewsletterAsync("ann@example.com")}");
JsonElement expunged = await RunCurlAsync(curl, "-u", AnnLogin, "-X", "EXPUNGE", imapUrl + "INBOX");
Console.WriteLine($"EXPUNGE: {StandardOutputOf(expunged)}");
Console.WriteLine($"send after EXPUNGE: {await SendNewsletterAsync("ann@example.com")}");
return 0;

// The app's send, as the shop, through the curl tool; then a bounded wait until surl has ended the exchange.
async Task<string> SendNewsletterAsync(params string[] recipients)
{
    var arguments = new List<string> { "-w", "%{response_code}", "-u", "shop@example.com:shoppass", "--mail-from", "shop@example.com" };
    foreach (string recipient in recipients)
    {
        arguments.AddRange(["--mail-rcpt", recipient]);
    }

    arguments.AddRange(["-T", "newsletter.eml", smtpUrl + "example.com"]);
    JsonElement answer = await RunCurlAsync(curl, [.. arguments]);
    lastSequence = await WaitUntilExchangeEndedAsync(surl, serverId, lastSequence);
    return DescribeSend(answer);
}

static async Task<long> WaitUntilExchangeEndedAsync(McpClient surl, string serverId, long afterSequence)
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["scheme"] = "smtp",
        ["after_sequence"] = afterSequence,
        ["timeout_ms"] = 10000,
    });
    bool hasEnded = waited.StructuredContent!.Value.TryGetProperty("event", out JsonElement endedEvent);
    if (!hasEnded)
    {
        return afterSequence;
    }

    return endedEvent.GetProperty("sequence").GetInt64();
}

static string DescribeSend(JsonElement answer)
{
    string description = $"curl exit {answer.GetProperty("exitCode")}, {StandardOutputOf(answer)}";
    string errorLine = StandardErrorOf(answer).Trim();
    bool hasErrorLine = errorLine.Length > 0;
    if (!hasErrorLine)
    {
        return description;
    }

    return $"{description}, {errorLine}";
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

// SMTP and IMAP on free ports; ann's mailboxes hold at most 1k, bob has no quota.
static async Task<CallToolResult> StartMailServerAsync(McpClient surl, bool shouldStartWithZeroQuota)
{
    string annMailbox = shouldStartWithZeroQuota
        ? "ann@example.com:annpass;quota=0"
        : "ann@example.com:annpass;quota=1k";
    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "smtp://127.0.0.1:0", "imap://127.0.0.1:0" },
        ["arguments"] = new[]
        {
            "--mail-domain", "example.com",
            "--mailbox", annMailbox,
            "--mailbox", "bob@example.com:bobpass",
            "--mailbox", "shop@example.com:shoppass",
        },
    });
}

static void PrintStartRefusal(JsonElement refusal)
{
    string exitCodeName = refusal.GetProperty("exit_code_name").GetString()!;
    string reason = refusal.GetProperty("lines")[0].GetString()!;
    Console.WriteLine($"start_server: tool error, exit_code {refusal.GetProperty("exit_code")} ({exitCodeName}), {reason}");
}

// Why: what surl sent from the recipient on, in the last SMTP exchange it recorded.
static async Task<string> ReadRepliesOfLastExchangeAsync(McpClient surl, string serverId)
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["scheme"] = "smtp",
    });
    JsonElement lastExchange = recorded.StructuredContent!.Value.GetProperty("exchanges").EnumerateArray().Last();
    IEnumerable<string?> sentChunks = lastExchange.GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "sent")
        .Select(chunk => chunk.GetProperty("data").GetString());
    string[] replies = string.Concat(sentChunks).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
    IEnumerable<string> repliesFromRecipientOn = replies
        .SkipWhile(reply => !reply.StartsWith("250 2.1.5"))
        .TakeWhile(reply => !reply.StartsWith("221"));
    return string.Join(" | ", repliesFromRecipientOn);
}

static async Task<int> CountInboxMessagesAsync(McpClient surl, string serverId, string owner)
{
    CallToolResult listed = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = owner,
    });
    JsonElement inbox = listed.StructuredContent!.Value.GetProperty("mailboxes")
        .EnumerateArray()
        .Single(mailbox => mailbox.GetProperty("name").GetString() == "INBOX");
    return inbox.GetProperty("message_count").GetInt32();
}

static async Task<string> ListStoredSizesAsync(McpClient surl, string serverId, string owner)
{
    CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = owner,
        ["mailbox"] = "INBOX",
    });
    IEnumerable<JsonElement> sizes = listed.StructuredContent!.Value.GetProperty("messages")
        .EnumerateArray()
        .Select(message => message.GetProperty("size"));
    return string.Join(", ", sizes);
}

static async Task<CallToolResult> SeedNewsletterAsync(McpClient surl, string serverId, string recipient)
{
    return await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["to"] = recipient,
        ["message"] = File.ReadAllText("newsletter.eml"),
    });
}

static string FindRefusalLine(string verboseLog)
{
    return verboseLog
        .Split('\n')
        .Select(line => line.Trim())
        .First(line => line.Contains(" NO "));
}

static string StandardOutputOf(JsonElement answer)
{
    return answer.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
}

static string StandardErrorOf(JsonElement answer)
{
    return answer.GetProperty("standardError").GetProperty("content").GetString()!;
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s -S keeps only errors.
static async Task<JsonElement> RunCurlAsync(McpClient curl, params string[] arguments)
{
    string[] quietArguments = ["-s", "-S", .. arguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
