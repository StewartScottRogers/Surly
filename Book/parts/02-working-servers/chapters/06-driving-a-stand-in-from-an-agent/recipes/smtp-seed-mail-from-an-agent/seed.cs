// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent seeds mail on a running surl server through surl-mcp, reads the store with its tools,
// and reads and sends mail with curl through curl-mcp. Run: dotnet run seed.cs -- <case>
//   solution            seed a message for alice, read it over IMAP as UID 1
//   imap-marks-it-seen  list_messages after the IMAP fetch
//   read-without-client read_message on a second seeded message, then list_mailboxes
//   smtp-needs-a-login  curl sends over SMTP without a login, then with one
//   no-such-account     seed_mail to carol, who has no account
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string Hello = "From: bob@example.com\r\nTo: alice@example.com\r\nSubject: Hello\r\n\r\nHello from surl.\r\n";
const string Again = "From: bob@example.com\r\nTo: alice@example.com\r\nSubject: Again\r\n\r\nStill here.\r\n";

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement mailServer = await StartMailServerAsync(surl);
string serverId = mailServer.GetProperty("server_id").GetString()!;
string smtpUrl = mailServer.GetProperty("bound_urls")[0].GetString()!;
string imapUrl = mailServer.GetProperty("bound_urls")[1].GetString()!;

switch (scenario)
{
    case "solution":
        await SeedThenFetchOverImapAsync(surl, curl, serverId, imapUrl);
        break;
    case "imap-marks-it-seen":
        await ShowFetchMarksSeenAsync(surl, curl, serverId, imapUrl);
        break;
    case "read-without-client":
        await ReadWithoutClientAsync(surl, curl, serverId, imapUrl);
        break;
    case "smtp-needs-a-login":
        await SendOverSmtpWithAndWithoutLoginAsync(surl, curl, serverId, smtpUrl);
        break;
    case "no-such-account":
        await SeedAsync(surl, serverId, "carol@example.com", "Subject: Lost\r\n\r\nNobody.\r\n");
        break;
    default:
        Console.Error.WriteLine($"unknown case {scenario}");
        return 2;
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

// One server, two listeners on free ports sharing one mail store, and one account: alice.
static async Task<JsonElement> StartMailServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "smtp://127.0.0.1:0", "imap://127.0.0.1:0" },
        ["arguments"] = new[] { "--user", "alice:secret" },
    });
    return started.StructuredContent!.Value;
}

static async Task SeedThenFetchOverImapAsync(McpClient surl, McpClient curl, string serverId, string imapUrl)
{
    await SeedAsync(surl, serverId, "alice@example.com", Hello);
    await CurlAsync(curl, "-u", "alice:secret", imapUrl + "INBOX;UID=1");
}

static async Task ShowFetchMarksSeenAsync(McpClient surl, McpClient curl, string serverId, string imapUrl)
{
    await SeedThenFetchOverImapAsync(surl, curl, serverId, imapUrl);
    await PrintMessagesAsync(surl, serverId, afterUid: 0);
}

static async Task ReadWithoutClientAsync(McpClient surl, McpClient curl, string serverId, string imapUrl)
{
    await SeedThenFetchOverImapAsync(surl, curl, serverId, imapUrl);
    await SeedAsync(surl, serverId, "alice@example.com", Again);

    CallToolResult read = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "alice",
        ["mailbox"] = "INBOX",
        ["uid"] = 2,
    });
    JsonElement message = read.StructuredContent!.Value;
    Console.WriteLine($"read_message uid {message.GetProperty("uid")}: {message.GetProperty("text").GetRawText()}");

    var mailboxQuery = new Dictionary<string, object?> { ["server_id"] = serverId, ["owner"] = "alice" };
    CallToolResult listed = await surl.CallToolAsync("list_mailboxes", mailboxQuery);
    foreach (JsonElement mailbox in listed.StructuredContent!.Value.GetProperty("mailboxes").EnumerateArray())
    {
        Console.WriteLine($"list_mailboxes: {mailbox.GetProperty("name")}, {mailbox.GetProperty("message_count")} messages, "
            + $"{mailbox.GetProperty("unseen_count")} unseen");
    }
}

static async Task SendOverSmtpWithAndWithoutLoginAsync(McpClient surl, McpClient curl, string serverId, string smtpUrl)
{
    // --mail-from and --mail-rcpt are the envelope; -T sends note.eml, a file in this folder.
    await SeedAsync(surl, serverId, "alice@example.com", Hello);
    await CurlAsync(curl, "-S", "--mail-from", "alice@example.com", "--mail-rcpt", "alice@example.com", "-T", "note.eml", smtpUrl);
    await CurlAsync(curl, "-S", "-u", "alice:secret", "--mail-from", "alice@example.com", "--mail-rcpt", "alice@example.com", "-T", "note.eml", smtpUrl);

    // Delivery over SMTP is asynchronous: wait, for up to 10 s, until a message after UID 1 is in the store.
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (await CountMessagesAfterAsync(surl, serverId, afterUid: 1) == 0 && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
    }

    await PrintMessagesAsync(surl, serverId, afterUid: 1);
}

// seed_mail delivers into the store as SMTP would, with no client and no login.
static async Task SeedAsync(McpClient surl, string serverId, string to, string message)
{
    CallToolResult result = await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["to"] = to,
        ["message"] = message,
    });
    if (result.IsError == true)
    {
        Console.WriteLine($"seed_mail {to}: error: {result.Content.OfType<TextContentBlock>().Single().Text}");
        return;
    }

    Console.WriteLine($"seed_mail {to}: {result.StructuredContent!.Value.GetRawText()}");
}

// list_messages answers each message's UID, size and flags, after the UID given.
static async Task<JsonElement> ListMessagesAsync(McpClient surl, string serverId, int afterUid)
{
    CallToolResult result = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "alice",
        ["mailbox"] = "INBOX",
        ["after_uid"] = afterUid,
    });
    return result.StructuredContent!.Value.GetProperty("messages");
}

static async Task PrintMessagesAsync(McpClient surl, string serverId, int afterUid)
{
    JsonElement messages = await ListMessagesAsync(surl, serverId, afterUid);
    foreach (JsonElement message in messages.EnumerateArray())
    {
        Console.WriteLine($"list_messages: uid {message.GetProperty("uid")}, size {message.GetProperty("size")}, flags {message.GetProperty("flags").GetRawText()}");
    }
}

static async Task<int> CountMessagesAfterAsync(McpClient surl, string serverId, int afterUid)
{
    JsonElement messages = await ListMessagesAsync(surl, serverId, afterUid);
    return messages.GetArrayLength();
}

// The curl tool runs curl's own arguments; -s keeps the progress meter out of the answer.
static async Task CurlAsync(McpClient curl, params string[] curlArguments)
{
    var toolArguments = new Dictionary<string, object?> { ["args"] = curlArguments.Prepend("-s").ToArray() };
    CallToolResult result = await curl.CallToolAsync("curl", toolArguments);
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement root = answer.RootElement;
    string error = root.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
    string output = root.GetProperty("standardOutput").GetProperty("content").GetRawText();
    string errorPart = error == "" ? "" : $", error {error}";
    Console.WriteLine($"curl exit {root.GetProperty("exitCode")}, output {output}{errorPart}");
}
