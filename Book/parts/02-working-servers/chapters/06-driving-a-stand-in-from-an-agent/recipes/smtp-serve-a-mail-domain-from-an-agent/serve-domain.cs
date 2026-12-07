// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a mail server for one domain with two mailboxes, sends between them with
// curl-mcp's curl tool, reads the mail over IMAP, and shows mail to another domain refused.
// Run: dotnet run serve-domain.cs -- <case>
//   deliver      Ann mails Bob; Bob reads it over IMAP (the default)
//   relay        Ann mails carol@elsewhere.org, outside the domain
//   unknown      Ann mails cy@example.com, in the domain with no mailbox
//   no-login     a send with no login
//   outside-box  start_server with a mailbox outside the domain
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "deliver";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

bool isBobOutsideTheDomain = scenario == "outside-box";
string[] mailboxes = isBobOutsideTheDomain
    ? ["ann@example.com:annpass", "bob@example.org:bobpass"]
    : ["ann@example.com:annpass", "bob@example.com:bobpass"];
CallToolResult started = await StartMailServerAsync(surl, mailboxes);
if (started.IsError == true)
{
    PrintRefusal(started.StructuredContent!.Value);
    return 0;
}

JsonElement mailServer = started.StructuredContent!.Value;
string serverId = mailServer.GetProperty("server_id").GetString()!;
string smtpUrl = mailServer.GetProperty("bound_urls")[0].GetString()!;
string imapUrl = mailServer.GetProperty("bound_urls")[1].GetString()!;

// The send: Ann logs in with her whole address, unless the case sends with no login.
string recipient = scenario switch
{
    "relay" => "carol@elsewhere.org",
    "unknown" => "cy@example.com",
    _ => "bob@example.com",
};
string[] login = scenario == "no-login" ? [] : ["-u", "ann@example.com:annpass"];
string[] sendArguments =
[
    .. login, "--mail-from", "ann@example.com", "--mail-rcpt", recipient,
    "-T", "memo.eml", "-w", "%{response_code}", smtpUrl + "example.com",
];
JsonElement sent = await CurlAsync(curl, sendArguments);
Console.WriteLine(DescribeSend(sent));

switch (scenario)
{
    case "relay":
        await ShowRelayRefusalAsync(surl, serverId);
        break;
    case "unknown":
        await ShowUnknownMailboxAsync(surl, serverId, recipient);
        break;
    case "deliver":
        await ReadDeliveryOverImapAsync(surl, curl, serverId, recipient, imapUrl);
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

// The mail server: SMTP to send, IMAP to read, for example.com, with Ann's and Bob's mailboxes.
static async Task<CallToolResult> StartMailServerAsync(McpClient surl, string[] mailboxes)
{
    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "smtp://127.0.0.1:0", "imap://127.0.0.1:0" },
        ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", mailboxes[0], "--mailbox", mailboxes[1] },
    });
}

static void PrintRefusal(JsonElement refusal)
{
    int exitCode = refusal.GetProperty("exit_code").GetInt32();
    string? firstLine = refusal.GetProperty("lines")[0].GetString();
    Console.WriteLine($"start_server refused: exit_code {exitCode}, {firstLine}");
}

static string DescribeSend(JsonElement sent)
{
    int exitCode = sent.GetProperty("exitCode").GetInt32();
    if (exitCode == 0)
    {
        return $"curl exit 0, reply {sent.GetProperty("standardOutput").GetProperty("content").GetString()}";
    }

    string error = sent.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    return $"curl exit {exitCode}: {error}";
}

// The server's record of the exchange: the line it sent after RCPT TO.
static async Task ShowRelayRefusalAsync(McpClient surl, string serverId)
{
    await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["scheme"] = "smtp",
    });
    var exchangeQuery = new Dictionary<string, object?> { ["server_id"] = serverId, ["scheme"] = "smtp" };
    CallToolResult exchanges = await surl.CallToolAsync("get_exchanges", exchangeQuery);
    JsonElement lastExchange = exchanges.StructuredContent!.Value.GetProperty("exchanges").EnumerateArray().Last();
    List<string> lines = lastExchange.GetProperty("chunks")
        .EnumerateArray()
        .Select(chunk => chunk.GetProperty("data").GetString()!)
        .SelectMany(data => data.Split("\r\n", StringSplitOptions.RemoveEmptyEntries))
        .ToList();
    int rcptIndex = lines.FindIndex(line => line.StartsWith("RCPT TO:"));
    Console.WriteLine($"{lines[rcptIndex]} answered {lines[rcptIndex + 1]}");
}

static async Task ShowUnknownMailboxAsync(McpClient surl, string serverId, string recipient)
{
    var mailboxQuery = new Dictionary<string, object?> { ["server_id"] = serverId, ["owner"] = recipient };
    CallToolResult listed = await surl.CallToolAsync("list_mailboxes", mailboxQuery);
    Console.WriteLine($"list_mailboxes {recipient}: {listed.Content.OfType<TextContentBlock>().Single().Text}");
}

// Wait for the delivery, then Bob reads the Subject over IMAP with his own login.
static async Task ReadDeliveryOverImapAsync(McpClient surl, McpClient curl, string serverId, string recipient, string imapUrl)
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["name"] = recipient,
    });
    Console.WriteLine($"event: {waited.StructuredContent!.Value.GetProperty("event").GetProperty("name").GetString()}");

    string headerFieldsUrl = imapUrl + "INBOX;UID=1;SECTION=HEADER.FIELDS%20(FROM%20SUBJECT)";
    JsonElement read = await CurlAsync(curl, ["-u", "bob@example.com:bobpass", headerFieldsUrl]);
    string headerFields = read.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.Write(headerFields.Replace("\r\n", "\n"));
}

// The curl tool: curl's own arguments; -s keeps the progress meter out, -S keeps an error line in.
static async Task<JsonElement> CurlAsync(McpClient curl, string[] curlArguments)
{
    string[] toolArguments = ["-s", "-S", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = toolArguments });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    return answer.RootElement.Clone();
}
