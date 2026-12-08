// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests an app that mails support@ and alerts@: surl-mcp runs a mail server whose aliases
// forward both, curl-mcp's curl tool sends as the app would, and surl-mcp's events and store show
// where each message landed.
// Run: dotnet run route-mail.cs -- <case>
//   right          the app mails support@ and alerts@; the test passes (the default)
//   wrong-address  the app mails alert@ instead of alerts@
//   typo-target    the alerts@ alias names opps@, which has no mailbox
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "right";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// SMTP and IMAP over one mail store for example.com: four mailboxes and two aliases.
string alertsAliasTarget = scenario == "typo-target" ? "opps@example.com" : "ops@example.com";
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0", "imap://127.0.0.1:0" },
    ["arguments"] = new[]
    {
        "--mail-domain", "example.com",
        "--mailbox", "app@example.com:apppass",
        "--mailbox", "ann@example.com:annpass",
        "--mailbox", "bob@example.com:bobpass",
        "--mailbox", "ops@example.com:opspass",
        "--mail-alias", "support@example.com=ann@example.com,bob@example.com",
        "--mail-alias", $"alerts@example.com={alertsAliasTarget}",
    },
});
if (started.IsError is true)
{
    JsonElement refusal = started.StructuredContent!.Value;
    Console.WriteLine($"start_server refused: {refusal.GetProperty("exit_code")} {refusal.GetProperty("exit_code_name")}: {refusal.GetProperty("lines")[0]}");
    return 2;
}

JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string smtpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// The app's two sends; after each, the mail store's delivered events say where the message went.
string alertsAddress = scenario == "wrong-address" ? "alert@example.com" : "alerts@example.com";
(string Recipient, string File)[] appMails = [("support@example.com", "help.eml"), (alertsAddress, "alert.eml")];
long lastSeenSequence = 0;
foreach ((string recipient, string file) in appMails)
{
    JsonElement sent = await CurlAsync("--crlf", "-u", "app@example.com:apppass", "--mail-from", "app@example.com",
        "--mail-rcpt", recipient, "-T", file, smtpUrl + "example.com");
    List<string> deliveredTo = await NewDeliveriesAsync();
    Console.WriteLine($"{recipient}: curl exit {sent.GetProperty("exitCode")}, delivered to [{string.Join(", ", deliveredTo)}]");
}

// The test: each target mailbox holds exactly the one message meant for it, read from the store.
var expectedSubjects = new Dictionary<string, string>
{
    ["ann@example.com"] = "Cannot log in",
    ["bob@example.com"] = "Cannot log in",
    ["ops@example.com"] = "Disk full",
};
int wrongMailboxCount = 0;
foreach ((string owner, string expectedSubject) in expectedSubjects)
{
    string actualSubject = await OnlySubjectInAsync(owner);
    if (actualSubject == expectedSubject)
    {
        Console.WriteLine($"{owner}: {expectedSubject}");
        continue;
    }

    Console.WriteLine($"FAIL: {owner} has {actualSubject}, want {expectedSubject}");
    wrongMailboxCount++;
}

return wrongMailboxCount == 0 ? 0 : 1;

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

// The names of the messages the mail store gained since the last event seen, which moves on past them.
async Task<List<string>> NewDeliveriesAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["after_sequence"] = lastSeenSequence,
    });
    var deliveredTo = new List<string>();
    foreach (JsonElement storeEvent in events.StructuredContent!.Value.GetProperty("events").EnumerateArray())
    {
        deliveredTo.Add(storeEvent.GetProperty("name").GetString()!);
        lastSeenSequence = storeEvent.GetProperty("sequence").GetInt64();
    }

    return deliveredTo;
}

// The Subject of the one message in an account's INBOX, or "nothing" unless there is exactly one.
async Task<string> OnlySubjectInAsync(string owner)
{
    CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = owner,
        ["mailbox"] = "INBOX",
    });
    JsonElement messages = listed.StructuredContent!.Value.GetProperty("messages");
    bool holdsExactlyOneMessage = messages.GetArrayLength() == 1;
    if (!holdsExactlyOneMessage)
    {
        return "nothing";
    }

    CallToolResult read = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = owner,
        ["mailbox"] = "INBOX",
        ["uid"] = messages[0].GetProperty("uid").GetInt64(),
    });
    string messageText = read.StructuredContent!.Value.GetProperty("text").GetString()!;
    string subjectLine = messageText
        .Split("\r\n")
        .First(line => line.StartsWith("Subject: "));
    return subjectLine["Subject: ".Length..];
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s keeps the progress meter out.
async Task<JsonElement> CurlAsync(params string[] arguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = arguments.Prepend("-s").ToArray() });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
