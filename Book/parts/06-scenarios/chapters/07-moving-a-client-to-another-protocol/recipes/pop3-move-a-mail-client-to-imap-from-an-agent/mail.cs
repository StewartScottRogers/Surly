// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent moves a mail client from POP3 to IMAP: surl-mcp serves one mailbox over both, curl-mcp reads
// it each way, and the agent reads the store and the server's login events back, over the official MCP SDK.
// Run: dotnet run mail.cs [-- ids|flags|password|delete|cutover]
//   (no argument) the first message over POP3 and over IMAP, compared, and the logins recorded
//   ids           the POP3 listing, the IMAP search and the POP3 unique IDs
//   flags         what each client's read does to the unseen count
//   password      a wrong password over both
//   delete        the old client deletes a message
//   cutover       a mailbox whose logins are limited to SMTP and IMAP
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string Ann = "ann@example.com";
const string AnnsLogin = $"{Ann}:s3cret";
const string AnnsWrongLogin = $"{Ann}:wrong";

string scenario = args.Length > 0 ? args[0] : "move";
bool isImapOnly = scenario == "cutover";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: one mail store served over POP3 and IMAP, one mailbox, in surl's own words.
string mailbox = isImapOnly ? $"{AnnsLogin};protocols=smtp,imap" : AnnsLogin;
JsonElement started = await CallToolAsync(surl, "start_server", new()
{
    ["listen_urls"] = new[] { "pop3://127.0.0.1:0", "imap://127.0.0.1:0" },
    ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", mailbox },
});
string serverId = started.GetProperty("server_id").GetString()!;
string pop3Root = started.GetProperty("bound_urls")[0].GetString()!;
string imapRoot = started.GetProperty("bound_urls")[1].GetString()!;

// Two orders, delivered into the store as SMTP would.
foreach (int orderNumber in new[] { 1, 2 })
{
    string order = $"From: shop@example.com\r\nTo: {Ann}\r\nSubject: Order {orderNumber}\r\n\r\norder {orderNumber}\r\n";
    await CallToolAsync(surl, "seed_mail", new() { ["server_id"] = serverId, ["to"] = Ann, ["message"] = order });
}

string firstMessageOverImap = imapRoot + "INBOX;UID=1";
string imapSearchAll = imapRoot + "INBOX?ALL";
string imapSearchUnseen = imapRoot + "INBOX?UNSEEN";

switch (scenario)
{
    case "move":
        await CompareTheTwoCopiesAsync();
        break;
    case "ids":
        Console.Write((await RunCurlAsync(pop3Root)).StandardOutput);
        Console.Write((await RunCurlAsync(imapSearchAll)).StandardOutput);
        Console.Write((await RunCurlAsync("-X", "UIDL", pop3Root)).StandardOutput);
        break;
    case "flags":
        await ReportInboxCountsAsync("at start");
        await RunCurlAsync(firstMessageOverImap);
        Console.Write($"IMAP search after an IMAP fetch of UID 1: {(await RunCurlAsync(imapSearchUnseen)).StandardOutput}");
        await RunCurlAsync(pop3Root + "2");
        Console.Write($"IMAP search after a POP3 retrieve of 2: {(await RunCurlAsync(imapSearchUnseen)).StandardOutput}");
        await ReportInboxCountsAsync("at the end");
        break;
    case "password":
        Console.WriteLine($"pop3: exit {(await RunCurlAsync("-u", AnnsWrongLogin, pop3Root)).ExitCode}");
        Console.WriteLine($"imap: exit {(await RunCurlAsync("-u", AnnsWrongLogin, imapSearchAll)).ExitCode}");
        break;
    case "delete":
        await RunCurlAsync("-X", "DELE 1", pop3Root);
        await ReportInboxCountsAsync("after a POP3 DELE 1");
        Console.WriteLine($"IMAP fetch of UID 1: exit {(await RunCurlAsync(firstMessageOverImap)).ExitCode}");
        break;
    case "cutover":
        Console.WriteLine($"pop3: exit {(await RunCurlAsync(pop3Root)).ExitCode}");
        Console.Write($"imap: {(await RunCurlAsync(imapSearchAll)).StandardOutput}");
        break;
}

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

// The first message over each protocol, compared, then the logins the server accepted over each.
async Task CompareTheTwoCopiesAsync()
{
    (int _, string pop3Copy) = await RunCurlAsync(pop3Root + "1");
    (int _, string imapCopy) = await RunCurlAsync(firstMessageOverImap);
    Console.WriteLine($"over pop3: {pop3Copy.Length} characters");
    Console.WriteLine($"over imap: {imapCopy.Length} characters");
    Console.WriteLine(pop3Copy == imapCopy ? "the two copies are identical" : "the copies DIFFER");

    foreach (string scheme in new[] { "pop3", "imap" })
    {
        Console.WriteLine($"{scheme} logins recorded: {await CountAcceptedLoginsForAnnAsync(scheme)}");
    }
}

async Task<int> CountAcceptedLoginsForAnnAsync(string scheme)
{
    JsonElement loginEvents = await CallToolAsync(surl, "get_events", new()
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
        ["scheme"] = scheme,
    });
    return loginEvents
        .GetProperty("events")
        .EnumerateArray()
        .Where(login => login.GetProperty("account").GetString() == Ann)
        .Count(login => login.GetProperty("is_accepted").GetBoolean());
}

// One tool call; the structured answer, or the text answer parsed as JSON (curl-mcp answers in text).
static async Task<JsonElement> CallToolAsync(McpClient host, string tool, Dictionary<string, object?> arguments)
{
    CallToolResult result = await host.CallToolAsync(tool, arguments);
    if (result.StructuredContent is JsonElement structured)
    {
        return structured;
    }

    string answerText = result.Content.OfType<TextContentBlock>().First().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

// One curl-mcp call, logged in as ann unless the arguments say otherwise: the exit code and standard
// output, with CR LF line ends made LF. Each call is its own curl run, so a POP3 DELE commits at its end.
async Task<(int ExitCode, string StandardOutput)> RunCurlAsync(params string[] curlArguments)
{
    bool hasOwnLogin = curlArguments.Contains("-u");
    string[] login = hasOwnLogin ? [] : ["-u", AnnsLogin];
    string[] allArguments = ["-s", .. login, .. curlArguments];
    JsonElement answer = await CallToolAsync(curl, "curl", new() { ["args"] = allArguments });

    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    return (exitCode, standardOutput.Replace("\r\n", "\n"));
}

// The store's count for INBOX, from list_mailboxes, read without a protocol.
async Task ReportInboxCountsAsync(string when)
{
    JsonElement mailboxes = await CallToolAsync(surl, "list_mailboxes", new() { ["server_id"] = serverId, ["owner"] = Ann });
    JsonElement inbox = mailboxes
        .GetProperty("mailboxes")
        .EnumerateArray()
        .Single(candidate => candidate.GetProperty("name").GetString() == "INBOX");
    int messageCount = inbox.GetProperty("message_count").GetInt32();
    int unseenCount = inbox.GetProperty("unseen_count").GetInt32();
    Console.WriteLine($"INBOX {when}: {messageCount} messages, {unseenCount} unseen");
}
