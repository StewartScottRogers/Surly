// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent retrieves a seeded message over POP3, deletes it and confirms with list_messages that it is
// gone: surl-mcp starts the mail server and seeds two messages, curl-mcp's curl tool is the POP3 client,
// and surl-mcp's tools read the store the client changed. There is no delete tool: a POP3 client deletes.
// Run: dotnet run retrieve-and-delete.cs -- <case>
//   delete     retrieve message 1, delete it, and list what the store holds
//   list       the POP3 listing, and the store's, before anything is deleted
//   retrieve   the POP3 text of message 1 against read_message's, and the store afterwards
//   renumber   after the deletion POP3 numbers the survivor 1, while its UID stays 2
//   rset       DELE then RSET in one session: nothing is deleted
//   missing    DELE of a message number that is not there
//   events     the event the deletion makes, and the mailbox counts
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "delete";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement mailServer = await StartMailServerAsync(surl);
JsonElement boundUrls = mailServer.GetProperty("bound_urls");
var session = new MailSession(
    surl,
    curl,
    mailServer.GetProperty("server_id").GetString()!,
    boundUrls[0].GetString()!,
    boundUrls[1].GetString()!);

// Two messages are seeded; each is waited for by its delivery event, with a bound.
long lastSequence = 0;
string[] subjects = ["Lunch", "Invoice 42"];
foreach (string subject in subjects)
{
    await SeedMessageAsync(session, subject);
    lastSequence = await WaitForStoreEventAsync(session, lastSequence);
    if (lastSequence == 0)
    {
        Console.WriteLine($"{subject} did not arrive within 10 s");
        return 1;
    }
}

switch (scenario)
{
    case "list":
        await CompareListingsAsync(session);
        break;
    case "retrieve":
        await CompareRetrievedMessageAsync(session);
        break;
    case "renumber":
        await ListAfterDeletionAsync(session, lastSequence);
        break;
    case "rset":
        await DeleteThenResetAsync(session);
        break;
    case "missing":
        await DeleteMissingMessageAsync(session);
        break;
    case "events":
        await ShowDeletionEventAsync(session, lastSequence);
        break;
    default:
        await RetrieveAndDeleteAsync(session, lastSequence);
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

// POP3 and IMAP over one mail store, for ann.
static async Task<JsonElement> StartMailServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "pop3://127.0.0.1:0", "imap://127.0.0.1:0" },
        ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", "ann@example.com:annpass" },
    });
    return started.StructuredContent!.Value;
}

static async Task SeedMessageAsync(MailSession session, string subject)
{
    await session.Surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
    {
        ["server_id"] = session.ServerId,
        ["to"] = "ann@example.com",
        ["message"] = $"From: bob@example.com\r\nTo: ann@example.com\r\nSubject: {subject}\r\n\r\nAbout {subject}.\r\n",
    });
}

static async Task CompareListingsAsync(MailSession session)
{
    CurlReply listing = await CurlAsync(session, "-u", MailSession.AnnsLogin, session.Pop3Url);
    string[] listingLines = listing.Lines;
    Console.WriteLine($"POP3 LIST: {string.Join(" | ", listingLines.Select(MaskOctets))}");
    await PrintStoreAsync(session);

    JsonElement[] messages = await ListMessagesAsync(session);
    IEnumerable<int> octets = listingLines
        .Select(line => line.Split(' ')[1])
        .Select(int.Parse);
    IEnumerable<int> sizes = messages
        .Select(message => message.GetProperty("size").GetInt32());
    Console.WriteLine($"octets agree with list_messages sizes: {octets.SequenceEqual(sizes)}");
}

static async Task CompareRetrievedMessageAsync(MailSession session)
{
    CurlReply retrieved = await CurlAsync(session, "-u", MailSession.AnnsLogin, session.Pop3Url + "1");
    CallToolResult read = await session.Surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = session.ServerId,
        ["owner"] = "ann@example.com",
        ["mailbox"] = "INBOX",
        ["uid"] = 1,
    });
    string storedText = read.StructuredContent!.Value.GetProperty("text").GetString()!;
    Console.WriteLine($"RETR 1: {retrieved.Output.Replace("\r\n", "/")}");
    Console.WriteLine($"same as read_message: {retrieved.Output == storedText}");
    await PrintStoreAsync(session);
}

static async Task ListAfterDeletionAsync(MailSession session, long lastSequence)
{
    await DeleteFirstMessageAsync(session, lastSequence);
    CurlReply listing = await CurlAsync(session, "-u", MailSession.AnnsLogin, session.Pop3Url);
    Console.WriteLine($"POP3 LIST: {string.Join(" | ", listing.Lines.Select(MaskOctets))}");
    await PrintStoreAsync(session);
}

static async Task DeleteThenResetAsync(MailSession session)
{
    string login = MailSession.AnnsLogin;
    string pop3Url = session.Pop3Url;
    CurlReply oneSession = await CurlAsync(session,
        "-X", "DELE 1", "-u", login, pop3Url,
        "--next", "-u", login, pop3Url,
        "--next", "-X", "RSET", "-u", login, pop3Url);
    Console.WriteLine($"DELE 1, LIST, RSET in one session: curl exit {oneSession.ExitCode}");
    await PrintStoreAsync(session);
}

static async Task DeleteMissingMessageAsync(MailSession session)
{
    CurlReply missing = await CurlAsync(session, "-v", "-X", "DELE 5", "-u", MailSession.AnnsLogin, session.Pop3Url);
    string errorLine = missing.Error
        .Split('\n')
        .First(line => line.Contains("-ERR"))
        .Trim();
    Console.WriteLine($"DELE 5: curl exit {missing.ExitCode}, {errorLine}");
    await PrintStoreAsync(session);
}

static async Task ShowDeletionEventAsync(MailSession session, long lastSequence)
{
    await DeleteFirstMessageAsync(session, lastSequence);

    var eventQuery = new Dictionary<string, object?>
    {
        ["server_id"] = session.ServerId,
        ["kinds"] = new[] { "store_changed" },
        ["after_sequence"] = lastSequence,
    };
    CallToolResult events = await session.Surl.CallToolAsync("get_events", eventQuery);
    JsonElement deletion = events.StructuredContent!.Value.GetProperty("events")[0];
    Console.WriteLine($"event: {deletion.GetProperty("change").GetString()} {deletion.GetProperty("name").GetString()}");

    var mailboxQuery = new Dictionary<string, object?> { ["server_id"] = session.ServerId, ["owner"] = "ann@example.com" };
    CallToolResult mailboxes = await session.Surl.CallToolAsync("list_mailboxes", mailboxQuery);
    JsonElement messageCount = mailboxes.StructuredContent!.Value.GetProperty("mailboxes")[0].GetProperty("message_count");
    Console.WriteLine($"list_mailboxes: {messageCount} message(s) left, seen in the same store");

    CurlReply status = await CurlAsync(session, "-u", MailSession.AnnsLogin, "-X", "STATUS INBOX (MESSAGES)", session.ImapUrl);
    Console.WriteLine($"IMAP: {status.Output.Trim()}");
}

static async Task RetrieveAndDeleteAsync(MailSession session, long lastSequence)
{
    CurlReply retrieved = await CurlAsync(session, "-u", MailSession.AnnsLogin, session.Pop3Url + "1");
    Console.WriteLine($"RETR 1: {retrieved.Output.Split("\r\n")[2]}");
    await DeleteFirstMessageAsync(session, lastSequence);
    await PrintStoreAsync(session);
}

static async Task<JsonElement[]> ListMessagesAsync(MailSession session)
{
    CallToolResult listed = await session.Surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = session.ServerId,
        ["owner"] = "ann@example.com",
        ["mailbox"] = "INBOX",
    });
    return listed.StructuredContent!.Value.GetProperty("messages").EnumerateArray().ToArray();
}

// The store as list_messages shows it: each message's UID and its Subject.
static async Task PrintStoreAsync(MailSession session)
{
    JsonElement[] messages = await ListMessagesAsync(session);
    IEnumerable<int> uids = messages.Select(message => message.GetProperty("uid").GetInt32());
    Console.WriteLine($"list_messages: {messages.Length} message(s), UIDs {string.Join(", ", uids)}");
}

// DELE 1 is a POP3 command: the curl tool runs curl, which deletes when its session ends.
static async Task DeleteFirstMessageAsync(MailSession session, long lastSequence)
{
    CurlReply deleted = await CurlAsync(session, "-X", "DELE 1", "-u", MailSession.AnnsLogin, session.Pop3Url);
    Console.WriteLine($"DELE 1: curl exit {deleted.ExitCode}");

    // The deletion is a store change like a delivery: wait for its event, with a bound, before reading the store.
    long deletionSequence = await WaitForStoreEventAsync(session, lastSequence);
    if (deletionSequence == 0)
    {
        Console.WriteLine("no deletion event within 10 s");
    }
}

// POP3 answers a listing as "<number> <octets>" lines; the octets vary with the transport, so only the number is shown.
static string MaskOctets(string listingLine) => listingLine.Split(' ')[0] + " <octets>";

// Waits at most ten seconds for the next mail store event after a sequence number; 0 means none came.
static async Task<long> WaitForStoreEventAsync(MailSession session, long afterSequence)
{
    CallToolResult waited = await session.Surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = session.ServerId,
        ["kinds"] = new[] { "store_changed" },
        ["after_sequence"] = afterSequence,
        ["timeout_ms"] = 10000,
    });
    JsonElement answer = waited.StructuredContent!.Value;
    if (answer.TryGetProperty("timed_out", out _))
    {
        return 0;
    }

    return answer.GetProperty("event").GetProperty("sequence").GetInt64();
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s keeps the progress meter out.
static async Task<CurlReply> CurlAsync(MailSession session, params string[] curlArguments)
{
    var toolArguments = new Dictionary<string, object?> { ["args"] = curlArguments.Prepend("-s").ToArray() };
    CallToolResult result = await session.Curl.CallToolAsync("curl", toolArguments);
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    return new CurlReply(
        answer.GetProperty("exitCode").GetInt32(),
        answer.GetProperty("standardOutput").GetProperty("content").GetString()!,
        answer.GetProperty("standardError").GetProperty("content").GetString()!);
}

// The two hosts, and ann's mail server as start_server answered it.
record MailSession(McpClient Surl, McpClient Curl, string ServerId, string Pop3Url, string ImapUrl)
{
    public const string AnnsLogin = "ann@example.com:annpass";
}

record CurlReply(int ExitCode, string Output, string Error)
{
    public string[] Lines => Output.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
}
