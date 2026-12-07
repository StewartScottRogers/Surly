// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent's side: an app sends Ann a welcome mail, Ann's mail client shows no new mail, and the
// agent reads the server's mail store and record to find where the mail went.
// Run: dotnet run find-the-mail.cs [-- typo | discarded | seen]
//   typo (default)  the app mistyped the address, anne@; a catch-all keeps unknown addresses
//   discarded       the same mistake on a server with no catch-all
//   seen            the address is right, but another device read the mail first
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "typo";
bool isTypo = scenario == "typo";
bool wasSeenElsewhere = scenario == "seen";
string recipient = wasSeenElsewhere ? "ann@example.com" : "anne@example.com";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string here = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", here);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", here);

// The mail server: SMTP and IMAP over one store, for example.com, with mailboxes for Ann, the app
// and the postmaster; in the typo scenario the postmaster also catches every unknown address.
var serverArguments = new List<string>
{
    "--mail-domain", "example.com",
    "--mailbox", "ann@example.com:annpw",
    "--mailbox", "app@example.com:apppw",
    "--mailbox", "postmaster@example.com:pmpw",
};
if (isTypo)
{
    serverArguments.AddRange(["--mail-catch-all", "example.com=postmaster@example.com"]);
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0", "imap://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startedServer = Structured(started);
string serverId = startedServer.GetProperty("server_id").GetString()!;
string smtpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string imapUrl = startedServer.GetProperty("bound_urls")[1].GetString()!;

// The app sends the welcome mail, logged in as itself, to the address it was given.
JsonElement sent = await RunCurlAsync(curl,
    "-s", "-u", "app@example.com:apppw",
    "--mail-from", "app@example.com", "--mail-rcpt", recipient,
    "-T", "welcome.eml", $"{smtpUrl}app");
Console.WriteLine($"app: sent to {recipient}, exit {sent.GetProperty("exitCode").GetInt32()}");

// Wait, at most 10 s, for the SMTP exchange to end: the server has done all it will with the mail.
CallToolResult ended = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["kinds"] = new[] { "exchange_ended" },
    ["scheme"] = "smtp",
    ["timeout_ms"] = 10000,
});
bool hasTimedOut = Structured(ended).TryGetProperty("timed_out", out _);
if (hasTimedOut)
{
    Console.WriteLine("the SMTP exchange did not end within 10 s");
    return 1;
}

// Another device of Ann's reads the mail first, in the seen scenario.
if (wasSeenElsewhere)
{
    await RunCurlAsync(curl, "-s", "-o", "phone.eml", "-u", "ann@example.com:annpw", $"{imapUrl}INBOX;UID=1");
}

// Ann's mail client asks for the unread mail in her INBOX, and finds none.
JsonElement unread = await RunCurlAsync(curl, "-s", "-u", "ann@example.com:annpw", $"{imapUrl}INBOX?UNSEEN");
string unreadSearch = unread.GetProperty("standardOutput").GetProperty("content").GetString()!;
Console.WriteLine($"client: {unreadSearch.Trim()}");

// The agent: first, what Ann's INBOX holds.
JsonElement inbox = await FindAnnsInboxAsync(surl, serverId);
int messageCount = inbox.GetProperty("message_count").GetInt32();
Console.WriteLine($"ann@example.com INBOX: {messageCount} messages, {inbox.GetProperty("unseen_count").GetInt32()} unseen");

// Mail that is there but read: its flags say so.
if (messageCount > 0)
{
    await PrintAnnsInboxFlagsAsync(surl, serverId);
}

// Where the mail went: a store_changed event for each mailbox a delivery reached, and for each
// later change to a message, such as a flag set when a client read it.
List<JsonElement> storeChanges = await GetMailStoreChangesAsync(surl, serverId);
Console.WriteLine(DescribeStoreChanges(storeChanges));

// What the app asked for: the RCPT command in the SMTP exchange and the reply after it.
await PrintRecipientCommandAsync(surl, serverId);

// The caught copy still says To: ann@: the headers were right, the envelope was not.
bool hasCaughtCopy = storeChanges.Count > 0 && isTypo;
if (hasCaughtCopy)
{
    await PrintCaughtCopyToLineAsync(surl, serverId);
}

return 0;

static async Task<McpClient> StartHostAsync(string hostName, string rootVariable, string root)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = hostName,
        Command = hostName,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = root },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

static JsonElement Structured(CallToolResult result) => result.StructuredContent!.Value;

static JsonElement ParsedText(CallToolResult result)
{
    string text = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(text).RootElement;
}

static async Task<JsonElement> RunCurlAsync(McpClient curl, params string[] curlArguments)
{
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    return ParsedText(ran);
}

static async Task<JsonElement> FindAnnsInboxAsync(McpClient surl, string serverId)
{
    CallToolResult listed = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "ann@example.com",
    });
    return Structured(listed)
        .GetProperty("mailboxes")
        .EnumerateArray()
        .Single(mailbox => mailbox.GetProperty("name").GetString() == "INBOX");
}

static async Task PrintAnnsInboxFlagsAsync(McpClient surl, string serverId)
{
    CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "ann@example.com",
        ["mailbox"] = "INBOX",
    });
    foreach (JsonElement message in Structured(listed).GetProperty("messages").EnumerateArray())
    {
        IEnumerable<string?> flags = message
            .GetProperty("flags")
            .EnumerateArray()
            .Select(flag => flag.GetString());
        Console.WriteLine($"  UID {message.GetProperty("uid").GetInt64()}: flags {string.Join(" ", flags)}");
    }
}

static async Task<List<JsonElement>> GetMailStoreChangesAsync(McpClient surl, string serverId)
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
    });
    return Structured(events).GetProperty("events").EnumerateArray().ToList();
}

static string DescribeStoreChanges(List<JsonElement> storeChanges)
{
    if (storeChanges.Count == 0)
    {
        return "mail store: no change";
    }

    IEnumerable<string> changes = storeChanges
        .Select(change => change.GetProperty("change").GetString() + " " + change.GetProperty("name").GetString());
    return $"mail store: {string.Join(", ", changes)}";
}

static async Task PrintRecipientCommandAsync(McpClient surl, string serverId)
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["scheme"] = "smtp",
    });
    List<JsonElement> chunks = Structured(recorded)
        .GetProperty("exchanges")[0]
        .GetProperty("chunks")
        .EnumerateArray()
        .ToList();
    int recipientCommandIndex = chunks.FindIndex(IsRecipientCommand);
    string recipientCommand = chunks[recipientCommandIndex].GetProperty("data").GetString()!.TrimEnd();
    string reply = chunks[recipientCommandIndex + 1].GetProperty("data").GetString()!.TrimEnd();
    Console.WriteLine($"smtp: {recipientCommand} answered {reply}");
}

static bool IsRecipientCommand(JsonElement chunk)
{
    bool isFromClient = chunk.GetProperty("direction").GetString() == "received";
    return isFromClient && chunk.GetProperty("data").GetString()!.StartsWith("RCPT TO:", StringComparison.Ordinal);
}

static async Task PrintCaughtCopyToLineAsync(McpClient surl, string serverId)
{
    CallToolResult read = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "postmaster@example.com",
        ["mailbox"] = "INBOX",
        ["uid"] = 1,
    });
    string messageText = Structured(read).GetProperty("text").GetString()!;
    string toLine = messageText
        .Split("\r\n")
        .First(line => line.StartsWith("To: ", StringComparison.Ordinal));
    Console.WriteLine($"caught copy: {toLine}");
}
