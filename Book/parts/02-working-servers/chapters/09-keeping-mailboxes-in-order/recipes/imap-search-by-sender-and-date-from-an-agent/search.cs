// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent searches a mailbox by sender and date over IMAP through curl-mcp: a query on an IMAP URL
// is a SEARCH. The messages come from surl-mcp's seed_mail.
// Run: dotnet run search.cs [-- <case>]
//   (no argument)  FROM shop and SENTSINCE 01-Jun-2026, then fetch the matches by UID
//   substring      FROM in two letter cases
//   name           FROM with a display name
//   since          SINCE a date in the past
//   future         SINCE a date in the future
//   sent           SENTSINCE and SENTBEFORE
//   combine        several criteria in one search
//   or             OR
//   nothing        a search that matches nothing
//   bad-date       a date in the wrong format
//   renumber       the same search after an expunge
//   uid            UID SEARCH, then a fetch of its first UID
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string Owner = "ann@example.com";
const string OwnerCredentials = "ann@example.com:annpass";
string caseName = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement startedServer = await StartImapServerAsync(surl);
string serverId = startedServer.GetProperty("server_id").GetString()!;
string imapUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// Four messages with a From and a Date header, each waited for, with a bound, by its delivery event.
string[] messagesWithoutRecipient =
[
    "From: shop@example.com\r\nDate: Mon, 02 Mar 2026 10:00:00 +0000\r\nSubject: Order 1\r\n\r\nFirst.\r\n",
    "From: bank@example.org\r\nDate: Wed, 15 Apr 2026 10:00:00 +0000\r\nSubject: Statement\r\n\r\nYour statement.\r\n",
    "From: shop@example.com\r\nDate: Fri, 10 Jul 2026 10:00:00 +0000\r\nSubject: Order 2\r\n\r\nSecond.\r\n",
    "From: Shop Team <shop@example.com>\r\nDate: Tue, 03 Nov 2026 10:00:00 +0000\r\nSubject: Order 3\r\n\r\nThird.\r\n",
];
for (int uid = 1; uid <= messagesWithoutRecipient.Length; uid++)
{
    string addressedMessage = $"To: {Owner}\r\n" + messagesWithoutRecipient[uid - 1];
    bool hasArrived = await SeedMessageAsync(addressedMessage, uid);
    if (!hasArrived)
    {
        Console.WriteLine($"message {uid} never arrived");
        return 1;
    }
}

switch (caseName)
{
    case "solution":
        Console.WriteLine($"search: {await SearchAsync("FROM shop SENTSINCE 01-Jun-2026")}");
        Console.WriteLine($"UID 3: {await ReadSenderAndSubjectAsync(3)}");
        Console.WriteLine($"UID 4: {await ReadSenderAndSubjectAsync(4)}");
        break;

    case "substring":
        Console.WriteLine($"shop: {await SearchAsync("FROM shop")}");
        Console.WriteLine($"SHOP: {await SearchAsync("FROM SHOP")}");
        break;

    case "name":
        Console.WriteLine(await SearchAsync("FROM \"Shop Team\""));
        break;

    case "since":
        Console.WriteLine(await SearchAsync("SINCE 01-Jan-2020"));
        break;

    case "future":
        Console.WriteLine(await SearchAsync("SINCE 01-Jan-2099"));
        break;

    case "sent":
        Console.WriteLine($"SENTSINCE: {await SearchAsync("SENTSINCE 01-Jul-2026")}");
        Console.WriteLine($"SENTBEFORE: {await SearchAsync("SENTBEFORE 01-Jul-2026")}");
        break;

    case "combine":
        Console.WriteLine(await SearchAsync("FROM shop SENTSINCE 01-Jun-2026 SENTBEFORE 01-Oct-2026"));
        break;

    case "or":
        Console.WriteLine(await SearchAsync("OR FROM bank FROM Team"));
        break;

    case "nothing":
        Console.WriteLine(await SearchAsync("SINCE 01-Jan-2020 FROM nobody"));
        break;

    case "bad-date":
        await ReportBadDateRefusalAsync();
        break;

    case "renumber":
        Console.WriteLine($"before: {await SearchAsync("FROM shop")}");
        await ExpungeMessageOneAsync();
        Console.WriteLine($"after expunging 1: {await SearchAsync("FROM shop")}");
        break;

    case "uid":
        await ExpungeMessageOneAsync();
        JsonElement uidSearch = await SendCommandAsync("UID SEARCH FROM shop");
        Console.WriteLine($"UID SEARCH: {StandardOutput(uidSearch)}");
        string subjectHeader = await ReadCurlOutputAsync("-u", OwnerCredentials, imapUrl + "INBOX;UID=3;SECTION=HEADER.FIELDS%20(SUBJECT)");
        Console.WriteLine($"UID 3: {subjectHeader}");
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

// IMAP on a free port, example.com, one mailbox.
static async Task<JsonElement> StartImapServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "imap://127.0.0.1:0" },
        ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", OwnerCredentials },
    });
    return started.StructuredContent!.Value;
}

// seed_mail delivers one message; wait_for_event answers its store_changed event, or timed_out after 10 s.
async Task<bool> SeedMessageAsync(string message, int expectedUid)
{
    await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["to"] = Owner,
        ["message"] = message,
    });
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["name"] = $"{Owner}/INBOX/;UID={expectedUid}",
        ["timeout_ms"] = 10_000,
    });
    return waited.StructuredContent!.Value.TryGetProperty("event", out _);
}

// A search is the query of the folder's URL; %20 is a space.
async Task<string> SearchAsync(string criteria)
{
    string query = criteria.Replace(" ", "%20");
    return await ReadCurlOutputAsync("-u", OwnerCredentials, imapUrl + "INBOX?" + query);
}

// The From and Subject headers of one message by UID, on one line.
async Task<string> ReadSenderAndSubjectAsync(int uid)
{
    string headers = await ReadCurlOutputAsync("-u", OwnerCredentials, imapUrl + $"INBOX;UID={uid};SECTION=HEADER.FIELDS%20(FROM%20SUBJECT)");
    return headers.Replace("\r\n", " | ");
}

// One IMAP command with -X on INBOX; the folder is selected first.
async Task<JsonElement> SendCommandAsync(string command) =>
    await RunCurlAsync("-u", OwnerCredentials, "-X", command, imapUrl + "INBOX");

async Task ExpungeMessageOneAsync()
{
    await SendCommandAsync(@"STORE 1 +FLAGS (\Deleted)");
    await SendCommandAsync("EXPUNGE");
}

// -v adds the server's replies to stderr; the refusal is the tagged BAD line.
async Task ReportBadDateRefusalAsync()
{
    JsonElement failed = await RunCurlAsync("-v", "-u", OwnerCredentials, imapUrl + "INBOX?SENTSINCE%202026-11-03");
    string standardError = failed.GetProperty("standardError").GetProperty("content").GetString()!;
    string taggedReply = standardError
        .Split('\n')
        .Select(line => line.Trim())
        .First(line => line.StartsWith("< A00") && line.Contains(" BAD "));
    Console.WriteLine($"SENTSINCE 2026-11-03: curl exit {failed.GetProperty("exitCode")}, {taggedReply}");
}

async Task<string> ReadCurlOutputAsync(params string[] curlArguments)
{
    JsonElement answer = await RunCurlAsync(curlArguments);
    return StandardOutput(answer);
}

static string StandardOutput(JsonElement curlAnswer) =>
    curlAnswer.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();

// The curl tool runs curl's own arguments and answers in text that is JSON; -s -S keeps only errors.
async Task<JsonElement> RunCurlAsync(params string[] curlArguments)
{
    string[] quietArguments = ["-s", "-S", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
