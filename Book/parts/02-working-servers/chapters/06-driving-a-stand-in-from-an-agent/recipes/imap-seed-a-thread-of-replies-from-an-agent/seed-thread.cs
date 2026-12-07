// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent seeds a conversation, a question and two replies linked by Message-ID, In-Reply-To and
// References, with an unrelated message between them, then reads the envelopes over IMAP as a mail
// client would and groups them into a thread.
// Run: dotnet run seed-thread.cs -- <case>
//   group       fetch every ENVELOPE and print the threads (the default)
//   envelope    the first reply's ENVELOPE, as IMAP sends it
//   headers     read_message: the last reply's linking headers, as seeded
//   references  UID SEARCH HEADER References for the first message's ID
//   no-thread   the server's CAPABILITY, and the THREAD command
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "group";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

(string serverId, string imapUrl) = await StartMailServerAsync(surl);

// The conversation, in the order it reached Ann. Each reply names the message it answers in
// In-Reply-To and the whole chain in References.
string[] messages =
[
    ComposeMessage("bob", "Lunch on Friday?", "<lunch-1@example.com>", null, "Shall we try the new place?"),
    ComposeMessage("billing", "Invoice 1002", "<inv-1002@example.com>", null, "Your invoice is attached."),
    ComposeMessage("cy", "Re: Lunch on Friday?", "<lunch-2@example.com>", "<lunch-1@example.com>", "Count me in."),
    ComposeMessage("bob", "Re: Lunch on Friday?", "<lunch-3@example.com>", "<lunch-1@example.com> <lunch-2@example.com>", "Noon, then."),
];
foreach (string message in messages)
{
    await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["to"] = "ann@example.com",
        ["message"] = message,
    });
}

switch (scenario)
{
    case "headers":
        await ShowLinkingHeadersAsync(surl, serverId);
        return 0;
    case "references":
        await ShowImapAnswerAsync(curl, imapUrl, "UID SEARCH HEADER References \"<lunch-1@example.com>\"", "INBOX");
        return 0;
    case "envelope":
        await ShowImapAnswerAsync(curl, imapUrl, "UID FETCH 3 ENVELOPE", "INBOX");
        return 0;
    case "no-thread":
        await ShowNoThreadSupportAsync(curl, imapUrl);
        return 0;
}

List<MailEnvelope> envelopes = await ReadEnvelopesAsync(curl, imapUrl);

// The threads: a message that answers none starts one; each reply goes under the message it answers.
foreach (MailEnvelope threadStart in envelopes.Where(envelope => envelope.InReplyTo is null))
{
    PrintThread(threadStart, envelopes, 0);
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

// An IMAP server for example.com with Ann's mailbox.
static async Task<(string ServerId, string ImapUrl)> StartMailServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "imap://127.0.0.1:0" },
        ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", "ann@example.com:annpass" },
    });
    JsonElement answer = started.StructuredContent!.Value;
    string serverId = answer.GetProperty("server_id").GetString()!;
    string imapUrl = answer.GetProperty("bound_urls")[0].GetString()!;
    return (serverId, imapUrl);
}

static async Task ShowLinkingHeadersAsync(McpClient surl, string serverId)
{
    CallToolResult read = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "ann@example.com",
        ["mailbox"] = "INBOX",
        ["uid"] = 4,
    });
    string messageText = read.StructuredContent!.Value.GetProperty("text").GetString()!;
    IEnumerable<string> linkingHeaders = messageText
        .Split("\r\n")
        .Where(IsLinkingHeader);
    foreach (string header in linkingHeaders)
    {
        Console.WriteLine(header);
    }
}

static bool IsLinkingHeader(string line)
{
    return line.StartsWith("Message-ID:") || line.StartsWith("In-Reply-To:") || line.StartsWith("References:");
}

static async Task ShowNoThreadSupportAsync(McpClient curl, string imapUrl)
{
    await ShowImapAnswerAsync(curl, imapUrl, "CAPABILITY", "");
    await ShowImapAnswerAsync(curl, imapUrl, "THREAD REFERENCES UTF-8 ALL", "INBOX");
}

static async Task ShowImapAnswerAsync(McpClient curl, string imapUrl, string command, string folder)
{
    Console.Write(await SendImapCommandAsync(curl, imapUrl, command, folder));
}

// What a mail client reads to thread: each message's ENVELOPE, whose last two fields are
// In-Reply-To and Message-ID.
static async Task<List<MailEnvelope>> ReadEnvelopesAsync(McpClient curl, string imapUrl)
{
    var envelopePattern = new Regex("""^\* \d+ FETCH \(UID (\d+) ENVELOPE \(NIL "([^"]*)" .* (NIL|"<[^>]*>") "(<[^>]*>)"\)\)$""");
    string fetchAnswer = await SendImapCommandAsync(curl, imapUrl, "UID FETCH 1:* ENVELOPE", "INBOX");
    var envelopes = new List<MailEnvelope>();
    foreach (string line in fetchAnswer.Split('\n', StringSplitOptions.RemoveEmptyEntries))
    {
        Match match = envelopePattern.Match(line);
        string inReplyToField = match.Groups[3].Value;
        string? inReplyTo = inReplyToField == "NIL" ? null : inReplyToField.Trim('"');
        envelopes.Add(new MailEnvelope(match.Groups[1].Value, match.Groups[2].Value, inReplyTo, match.Groups[4].Value));
    }

    return envelopes;
}

static void PrintThread(MailEnvelope message, List<MailEnvelope> envelopes, int depth)
{
    string indent = new string(' ', depth * 2);
    Console.WriteLine($"{indent}UID {message.Uid}: {message.Subject}");
    foreach (MailEnvelope reply in envelopes.Where(envelope => envelope.InReplyTo == message.MessageId))
    {
        PrintThread(reply, envelopes, depth + 1);
    }
}

// In-Reply-To names the message answered: the last ID in References.
static string ComposeMessage(string sender, string subject, string messageId, string? references, string body)
{
    string headers = $"From: {sender}@example.com\r\nTo: ann@example.com\r\nSubject: {subject}\r\nMessage-ID: {messageId}\r\n";
    string bodyPart = $"\r\n{body}\r\n";
    if (references is null)
    {
        return headers + bodyPart;
    }

    string inReplyTo = references.Split(' ')[^1];
    return headers + $"In-Reply-To: {inReplyTo}\r\nReferences: {references}\r\n" + bodyPart;
}

// The curl tool sends one IMAP command, logged in as Ann, on a folder; -s and -S as usual.
static async Task<string> SendImapCommandAsync(McpClient curl, string imapUrl, string command, string folder)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-S", "-u", "ann@example.com:annpass", "-X", command, imapUrl + folder },
    });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    if (exitCode != 0)
    {
        string curlError = answer.RootElement.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
        return $"{command}: curl exit {exitCode}, {curlError}\n";
    }

    string standardOutput = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;
    return standardOutput.Replace("\r\n", "\n");
}

// One message as its ENVELOPE names it: the fields a mail client threads by.
record MailEnvelope(string Uid, string Subject, string? InReplyTo, string MessageId);
