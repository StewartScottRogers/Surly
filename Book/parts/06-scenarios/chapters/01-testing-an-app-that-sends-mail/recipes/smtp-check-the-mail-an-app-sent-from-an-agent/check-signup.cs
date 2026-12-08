// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests an app's sign-up mail: surl-mcp runs the mail server, curl-mcp's curl tool sends
// the mail as the app would and reads it back over IMAP, and surl-mcp's tools show what was stored.
// Run: dotnet run check-signup.cs -- <case>
//   right            the app sends signup.eml to ann; the test passes (the default)
//   wrong-subject    the app sends bad-subject.eml, whose subject is misspelt
//   wrong-recipient  the app mails an@example.com instead of ann@example.com
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "right";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// SMTP and IMAP on free ports over one mail store, serving example.com, with two mailboxes.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0", "imap://127.0.0.1:0" },
    ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", "app@example.com:apppass", "--mailbox", "ann@example.com:annpass" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string smtpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string imapUrl = startedServer.GetProperty("bound_urls")[1].GetString()!;

// The app's send: its login, the envelope, and the message from a file in this folder.
string messageFile = scenario == "wrong-subject" ? "bad-subject.eml" : "signup.eml";
string recipient = scenario == "wrong-recipient" ? "an@example.com" : "ann@example.com";
JsonElement sent = await CurlAsync(
    "--crlf", "-u", "app@example.com:apppass",
    "--mail-from", "app@example.com", "--mail-rcpt", recipient,
    "-T", messageFile, smtpUrl + "example.com");
Console.WriteLine($"app sent to {recipient}: curl exit {sent.GetProperty("exitCode")}");

// The test: From, To and Subject of Ann's first message, compared with what the test expects.
const string ExpectedFields = "From: app@example.com\r\nTo: ann@example.com\r\nSubject: Welcome to Example\r\n\r\n";
JsonElement fetched = await CurlAsync("-u", "ann@example.com:annpass", imapUrl + "INBOX;UID=1;SECTION=HEADER.FIELDS%20(FROM%20TO%20SUBJECT)");
JsonElement fetchedContent = fetched.GetProperty("standardOutput").GetProperty("content");
string receivedFields = fetchedContent.GetString()!;
bool areFieldsAsExpected = receivedFields == ExpectedFields;
Console.WriteLine($"fetch: curl exit {fetched.GetProperty("exitCode")}, {fetchedContent.GetRawText()}");
Console.WriteLine(areFieldsAsExpected ? "PASS" : "FAIL");

if (scenario == "wrong-recipient")
{
    await ShowWhatTheServerKeptAsync();
}

return areFieldsAsExpected ? 0 : 1;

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

// What the server stored for Ann, and what it answered the app, read without a client.
async Task ShowWhatTheServerKeptAsync()
{
    CallToolResult mailboxes = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "ann@example.com",
    });
    JsonElement inbox = mailboxes.StructuredContent!.Value.GetProperty("mailboxes")[0];
    Console.WriteLine($"list_mailboxes: {inbox.GetProperty("name")}, {inbox.GetProperty("message_count")} messages");

    string[] conversation = await SmtpConversationLinesAsync();
    int recipientCommandIndex = Array.FindIndex(conversation, line => line.StartsWith("> RCPT TO:"));
    string recipientCommand = conversation[recipientCommandIndex];
    string serverReply = conversation[recipientCommandIndex + 1];
    Console.WriteLine($"get_exchanges: {recipientCommand} / {serverReply}");
}

// The SMTP exchange as lines: "<" for what the server sent, ">" for what it received.
async Task<string[]> SmtpConversationLinesAsync()
{
    CallToolResult exchanges = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["scheme"] = "smtp",
    });
    JsonElement firstExchange = exchanges.StructuredContent!.Value.GetProperty("exchanges")[0];
    return firstExchange
        .GetProperty("chunks")
        .EnumerateArray()
        .Select(chunk => ChunkAsLine(chunk))
        .ToArray();
}

string ChunkAsLine(JsonElement chunk)
{
    bool wasSentByServer = chunk.GetProperty("direction").GetString() == "sent";
    string directionMark = wasSentByServer ? "<" : ">";
    string data = chunk.GetProperty("data").GetString()!.TrimEnd();
    return $"{directionMark} {data}";
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s keeps the progress meter out.
async Task<JsonElement> CurlAsync(params string[] arguments)
{
    string[] quietArguments = arguments.Prepend("-s").ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
