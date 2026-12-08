// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests an app's report mail: surl-mcp runs the mail server, curl-mcp's curl tool sends
// the mail as the app would and fetches the attachment's part over IMAP, and the agent decodes it
// and compares it with report.csv; surl-mcp's read_message shows what was stored.
// Run: dotnet run check-attachment.cs -- <case>
//   right          the app sends report-mail.eml, with report.csv attached (the default)
//   old-report     the app sends old-report-mail.eml, with last week's report
//   no-attachment  the app sends no-attachment.eml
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
string messageFile = MessageFileFor(scenario);
JsonElement sent = await CurlAsync(
    "--crlf", "-u", "app@example.com:apppass",
    "--mail-from", "app@example.com", "--mail-rcpt", "ann@example.com",
    "-T", messageFile, smtpUrl + "example.com");
Console.WriteLine($"app sent {messageFile}: curl exit {sent.GetProperty("exitCode")}");

string storedMessage = await ReadStoredMessageAsync();
Console.WriteLine($"read_message: {AttachmentHeaderLine(storedMessage)}");

// The test: part 2 of Ann's first message over IMAP, still base64, decoded and compared byte for byte.
JsonElement fetched = await CurlAsync("-u", "ann@example.com:annpass", imapUrl + "INBOX;UID=1;SECTION=2");
string encodedPart = fetched.GetProperty("standardOutput").GetProperty("content").GetString()!;
Console.WriteLine($"fetch part 2: curl exit {fetched.GetProperty("exitCode")}, {encodedPart.Length} characters");
if (encodedPart.Length == 0)
{
    Console.WriteLine("FAIL: no attachment");
    return 1;
}

byte[] attachedBytes = Convert.FromBase64String(encodedPart);
byte[] reportBytes = File.ReadAllBytes("report.csv");
bool isTheSameReport = attachedBytes.AsSpan().SequenceEqual(reportBytes);
if (!isTheSameReport)
{
    Console.WriteLine($"FAIL: attachment is {attachedBytes.Length} bytes, report.csv {reportBytes.Length}");
    return 1;
}

Console.WriteLine($"PASS: attachment matches report.csv, {attachedBytes.Length} bytes");
return 0;

string MessageFileFor(string scenarioName)
{
    return scenarioName switch
    {
        "old-report" => "old-report-mail.eml",
        "no-attachment" => "no-attachment.eml",
        _ => "report-mail.eml",
    };
}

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

// What the store holds, read without a client.
async Task<string> ReadStoredMessageAsync()
{
    CallToolResult read = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "ann@example.com",
        ["mailbox"] = "INBOX",
        ["uid"] = 1,
    });
    return read.StructuredContent!.Value.GetProperty("text").GetString()!;
}

string AttachmentHeaderLine(string message)
{
    string? dispositionLine = message
        .Split("\r\n")
        .FirstOrDefault(line => line.StartsWith("Content-Disposition:"));
    return dispositionLine ?? "no Content-Disposition";
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s keeps the progress meter out.
async Task<JsonElement> CurlAsync(params string[] arguments)
{
    string[] quietArguments = arguments.Prepend("-s").ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
