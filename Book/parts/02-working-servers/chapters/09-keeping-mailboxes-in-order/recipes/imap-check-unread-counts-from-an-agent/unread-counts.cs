// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent reports unread counts with IMAP STATUS through curl-mcp and checks each against
// surl-mcp's list_mailboxes, as messages are read, marked unread, and new mail comes in.
// Run: dotnet run unread-counts.cs [-- <case>]
//   (no argument)  counts after each step, two ways
//   no-folder      STATUS for a folder that does not exist
//   no-size        STATUS with the IMAP4rev2 SIZE item
//   unknown-owner  list_mailboxes for an account that does not exist
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string Owner = "ann@example.com";
const string OwnerCredentials = "ann@example.com:annpass";
string caseName = args.Length > 0 ? args[0] : "counts";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement startedServer = await StartImapServerAsync(surl);
string serverId = startedServer.GetProperty("server_id").GetString()!;
string imapUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

for (int orderNumber = 1; orderNumber <= 3; orderNumber++)
{
    bool hasArrived = await SeedOrderAsync(orderNumber);
    if (!hasArrived)
    {
        Console.WriteLine($"message {orderNumber} never arrived");
        return 1;
    }
}

// STATUS refusals: a folder ann does not have (NO) and an IMAP4rev2 item (BAD); curl exits 21 either way.
if (caseName is "no-folder" or "no-size")
{
    string statusCommand = caseName == "no-folder" ? "STATUS Archive (MESSAGES UNSEEN)" : "STATUS INBOX (SIZE)";
    await ReportStatusRefusalAsync(statusCommand);
    return 1;
}

if (caseName == "unknown-owner")
{
    CallToolResult missing = await ListMailboxesAsync("nobody@example.com");
    string errorText = missing.Content.OfType<TextContentBlock>().Single().Text;
    Console.WriteLine($"list_mailboxes nobody: isError {missing.IsError}, {errorText}");
    return 1;
}

await ReportCountsAsync("before");

// A client reads message 1 over IMAP, which sets \Seen.
await RunCurlAsync("-o", "message1.eml", "-u", OwnerCredentials, imapUrl + "INBOX;UID=1");
await ReportCountsAsync("after curl read UID 1");

// A client reads only message 2's Subject: curl asks for BODY[...], not BODY.PEEK[...], so it is a read too.
string subjectHeader = await ReadCurlOutputAsync("-u", OwnerCredentials, imapUrl + "INBOX;UID=2;SECTION=HEADER.FIELDS%20(SUBJECT)");
Console.WriteLine($"UID 2 header: {subjectHeader}");
await ReportCountsAsync("after curl read UID 2's header");

// STATUS counts; SEARCH names. read_message lets the agent read UID 3 itself without setting a flag.
string unseenNumbers = await ReadCurlOutputAsync("-u", OwnerCredentials, imapUrl + "INBOX?UNSEEN");
Console.WriteLine($"SEARCH UNSEEN: {unseenNumbers}");
string peekedSubject = await ReadSubjectWithoutSettingSeenAsync(3);
Console.WriteLine($"read_message UID 3: {peekedSubject}");
await ReportCountsAsync("after read_message UID 3");

// STORE -FLAGS (\Seen) makes message 1 unread again.
await RunCurlAsync("-o", "store.txt", "-u", OwnerCredentials, "-X", @"STORE 1 -FLAGS (\Seen)", imapUrl + "INBOX");
await ReportCountsAsync("after STORE 1 -FLAGS");

// UIDNEXT is the UID the next message will get; a fourth message, waited for by its event, raises both counts.
string uidNext = await ReadCurlOutputAsync("-u", OwnerCredentials, "-X", "STATUS INBOX (UIDNEXT)", imapUrl);
Console.WriteLine($"UIDNEXT: {uidNext}");
bool hasFourthArrived = await SeedOrderAsync(4);
if (!hasFourthArrived)
{
    Console.WriteLine("the fourth message never arrived");
    return 1;
}

await ReportCountsAsync("after a fourth message");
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

// IMAP on a free port, example.com, one mailbox.
static async Task<JsonElement> StartImapServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "imap://127.0.0.1:0" },
        ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", OwnerCredentials },
    });
    return started.StructuredContent!.Value;
}

// seed_mail delivers one order; wait_for_event answers its store_changed event, or timed_out after 10 s.
async Task<bool> SeedOrderAsync(int orderNumber)
{
    await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["to"] = Owner,
        ["message"] = $"From: shop@example.com\r\nTo: {Owner}\r\nSubject: Order {orderNumber} shipped\r\n\r\nOn its way.\r\n",
    });
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["name"] = $"{Owner}/INBOX/;UID={orderNumber}",
        ["timeout_ms"] = 10_000,
    });
    return waited.StructuredContent!.Value.TryGetProperty("event", out _);
}

async Task ReportStatusRefusalAsync(string statusCommand)
{
    JsonElement failed = await RunCurlAsync("-v", "-u", OwnerCredentials, "-X", statusCommand, imapUrl);
    string taggedReply = FindVerboseLine(failed, line => line.StartsWith("< A003"));
    Console.WriteLine($"{statusCommand}: curl exit {failed.GetProperty("exitCode")}, {taggedReply}");
}

async Task<string> ReadSubjectWithoutSettingSeenAsync(int uid)
{
    CallToolResult read = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = Owner,
        ["mailbox"] = "INBOX",
        ["uid"] = uid,
    });
    string messageText = read.StructuredContent!.Value.GetProperty("text").GetString()!;
    return messageText
        .Split("\r\n")
        .Single(line => line.StartsWith("Subject: "));
}

// The client's count: STATUS, which needs no SELECT. The server's: list_mailboxes, which sets no flag.
async Task ReportCountsAsync(string moment)
{
    string statusLine = await ReadCurlOutputAsync("-u", OwnerCredentials, "-X", "STATUS INBOX (MESSAGES UNSEEN)", imapUrl);
    JsonElement inbox = await FindInboxInStoreAsync();
    string storeCount = $"{inbox.GetProperty("message_count")} messages, {inbox.GetProperty("unseen_count")} unseen";
    Console.WriteLine($"{moment}: {statusLine}; list_mailboxes {storeCount}");
}

async Task<JsonElement> FindInboxInStoreAsync()
{
    CallToolResult listed = await ListMailboxesAsync(Owner);
    return listed.StructuredContent!.Value
        .GetProperty("mailboxes")
        .EnumerateArray()
        .Single(mailbox => mailbox.GetProperty("name").GetString() == "INBOX");
}

async Task<CallToolResult> ListMailboxesAsync(string owner)
{
    var listArguments = new Dictionary<string, object?> { ["server_id"] = serverId, ["owner"] = owner };
    return await surl.CallToolAsync("list_mailboxes", listArguments);
}

async Task<string> ReadCurlOutputAsync(params string[] curlArguments)
{
    JsonElement answer = await RunCurlAsync(curlArguments);
    return answer.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s -S keeps only errors.
async Task<JsonElement> RunCurlAsync(params string[] curlArguments)
{
    string[] quietArguments = ["-s", "-S", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}

// -v writes the server's replies to standard error, one "< " line each.
static string FindVerboseLine(JsonElement curlAnswer, Func<string, bool> isWanted)
{
    string standardError = curlAnswer.GetProperty("standardError").GetProperty("content").GetString()!;
    return standardError
        .Split('\n')
        .Select(line => line.Trim())
        .First(isWanted);
}
