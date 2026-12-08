// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent checks the flags a mail client left: the app reads two orders and marks the spam
// \Deleted through curl-mcp's curl tool; the agent then reads every message's flags with
// surl-mcp's list_messages.
// Run: dotnet run app-flags.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string Ann = "ann@example.com";
const string AnnLogin = "ann@example.com:annpass";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// IMAP on a free port, example.com, one mailbox.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "imap://127.0.0.1:0" },
    ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", AnnLogin },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string imapUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// Four messages into ann's INBOX, each waited for, with a bound, by its delivery event.
string[] subjects = ["Order 1 shipped", "Order 2 shipped", "You have won a prize", "Our autumn newsletter"];
for (int uid = 1; uid <= subjects.Length; uid++)
{
    bool hasArrived = await SeedMessageAsync(uid, subjects[uid - 1]);
    if (!hasArrived)
    {
        Console.WriteLine($"message {uid} never arrived");
        return 1;
    }
}

// The app's run: it reads both orders, reads the spam's subject and marks it \Deleted, and leaves the newsletter alone.
await RunCurlAsync("-o", "read1.eml", "-u", AnnLogin, imapUrl + "INBOX;UID=1");
await RunCurlAsync("-o", "read2.eml", "-u", AnnLogin, imapUrl + "INBOX;UID=2");
await RunCurlAsync("-o", "subject3.txt", "-u", AnnLogin, imapUrl + "INBOX;UID=3;SECTION=HEADER.FIELDS%20(SUBJECT)");
await RunCurlAsync("-o", "store3.txt", "-u", AnnLogin, "-X", @"STORE 3 +FLAGS (\Deleted)", imapUrl + "INBOX");

// The check: every message's flags from list_messages, which sets none.
Console.WriteLine($"after the app: {await FlagsInInboxAsync()}");
Console.WriteLine($"listed again: {await FlagsInInboxAsync()}");
Console.WriteLine($"IMAP UNSEEN: {await CurlOutputAsync("-u", AnnLogin, imapUrl + "INBOX?UNSEEN")}");
Console.WriteLine($"IMAP DELETED: {await CurlOutputAsync("-u", AnnLogin, imapUrl + "INBOX?DELETED")}");
Console.WriteLine($"IMAP SEEN NOT DELETED: {await CurlOutputAsync("-u", AnnLogin, imapUrl + "INBOX?SEEN%20NOT%20DELETED")}");

JsonElement inbox = await FindInboxAsync();
JsonElement messageCount = inbox.GetProperty("message_count");
JsonElement unseenCount = inbox.GetProperty("unseen_count");
Console.WriteLine($"list_mailboxes: {messageCount} messages, {unseenCount} unseen");

// read_message lets the agent look inside without a flag; fetching over IMAP to look is a read and sets \Seen.
string peekedSubject = await ReadSubjectAsync(uid: 4);
Console.WriteLine($"read_message UID 4: {peekedSubject}; after it: {await FlagsInInboxAsync()}");
await RunCurlAsync("-o", "read4.eml", "-u", AnnLogin, imapUrl + "INBOX;UID=4");
Console.WriteLine($"after a curl fetch of UID 4: {await FlagsInInboxAsync()}");
Console.WriteLine($"STORE 4 -FLAGS (\\Seen): {await CurlOutputAsync("-u", AnnLogin, "-X", @"STORE 4 -FLAGS (\Seen)", imapUrl + "INBOX")}");

// EXPUNGE removes what is marked \Deleted; numbers shift, UIDs do not.
Console.WriteLine($"EXPUNGE: {await CurlOutputAsync("-u", AnnLogin, "-X", "EXPUNGE", imapUrl + "INBOX")}");
Console.WriteLine($"after EXPUNGE: {await FlagsInInboxAsync()}");
string uidFetch = await CurlOutputAsync("-u", AnnLogin, "-X", "UID FETCH 1:* FLAGS", imapUrl + "INBOX");
Console.WriteLine($"IMAP UID FETCH: {uidFetch.ReplaceLineEndings(" | ")}");
return 0;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}

// Seeds one message and waits for the store to say it is in, so the app never runs ahead of the mail.
async Task<bool> SeedMessageAsync(int uid, string subject)
{
    await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["to"] = Ann,
        ["message"] = $"From: shop@example.com\r\nTo: ann@example.com\r\nSubject: {subject}\r\n\r\nSee inside.\r\n",
    });
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["name"] = $"ann@example.com/INBOX/;UID={uid}",
        ["timeout_ms"] = 10000,
    });
    return waited.StructuredContent!.Value.TryGetProperty("event", out _);
}

async Task<JsonElement> FindInboxAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = Ann,
    });
    return listed.StructuredContent!.Value
        .GetProperty("mailboxes")
        .EnumerateArray()
        .Single(mailbox => mailbox.GetProperty("name").GetString() == "INBOX");
}

async Task<string> ReadSubjectAsync(int uid)
{
    CallToolResult read = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = Ann,
        ["mailbox"] = "INBOX",
        ["uid"] = uid,
    });
    string messageText = read.StructuredContent!.Value.GetProperty("text").GetString()!;
    return messageText
        .Split("\r\n")
        .Single(line => line.StartsWith("Subject: "));
}

// list_messages answers each message's uid and flags, in UID order.
async Task<string> FlagsInInboxAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = Ann,
        ["mailbox"] = "INBOX",
    });
    IEnumerable<string> messageFlags = listed.StructuredContent!.Value
        .GetProperty("messages")
        .EnumerateArray()
        .Select(DescribeFlags);
    return string.Join("; ", messageFlags);
}

string DescribeFlags(JsonElement message)
{
    IEnumerable<string?> flags = message
        .GetProperty("flags")
        .EnumerateArray()
        .Select(flag => flag.GetString());
    return $"UID {message.GetProperty("uid")} ({string.Join(" ", flags)})";
}

async Task<string> CurlOutputAsync(params string[] curlArguments)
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
