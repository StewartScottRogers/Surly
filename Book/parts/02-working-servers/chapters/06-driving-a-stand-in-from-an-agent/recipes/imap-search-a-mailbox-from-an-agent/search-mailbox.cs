// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent seeds a mailbox, searches it by subject over IMAP with curl-mcp's curl tool, and fetches
// each match by its UID.
// Run: dotnet run search-mailbox.cs -- <case>
//   search    UID SEARCH SUBJECT invoice, then fetch each match (the default)
//   phrase    UID SEARCH SUBJECT "invoice 1001"
//   none      UID SEARCH SUBJECT refund
//   numbers   after UID 2 is deleted, the URL query's SEARCH beside UID SEARCH
//   seen      search, fetch, then list_messages' flags
//   missing   fetch UID 9, which does not exist
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "search";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// An IMAP server for example.com with Ann's mailbox, seeded with five messages, UIDs 1 to 5.
(string serverId, string inboxUrl) = await StartMailServerAsync(surl);
await SeedMessagesAsync(surl, serverId);

switch (scenario)
{
    case "missing":
        await FetchSubjectAsync(curl, inboxUrl, 9);
        return 0;
    case "numbers":
        await CompareSearchesAfterDeleteAsync(curl, inboxUrl);
        return 0;
}

// The search: UID SEARCH answers UIDs, which stay the same for the life of the mailbox.
string criteria = scenario switch
{
    "phrase" => "SUBJECT \"invoice 1001\"",
    "none" => "SUBJECT refund",
    _ => "SUBJECT invoice",
};
string searchAnswer = ReadStandardOutput(await RunCurlAsync(curl, ["-X", $"UID SEARCH {criteria}", inboxUrl]));
Console.Write($"UID SEARCH {criteria}: {searchAnswer}");
long[] uids = searchAnswer
    .Trim()
    .Split(' ')
    .Skip(2)
    .Select(long.Parse)
    .ToArray();

// Fetch each match by UID: only its Subject header field.
foreach (long uid in uids)
{
    await FetchSubjectAsync(curl, inboxUrl, uid);
}

if (scenario == "seen")
{
    await ShowFlagsAsync(surl, serverId);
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

static async Task<(string ServerId, string InboxUrl)> StartMailServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "imap://127.0.0.1:0" },
        ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", "ann@example.com:annpass" },
    });
    JsonElement answer = started.StructuredContent!.Value;
    string serverId = answer.GetProperty("server_id").GetString()!;
    string inboxUrl = answer.GetProperty("bound_urls")[0].GetString()! + "INBOX";
    return (serverId, inboxUrl);
}

static async Task SeedMessagesAsync(McpClient surl, string serverId)
{
    string[] subjects =
    [
        "Invoice 1001 for October",
        "Your order has shipped",
        "Invoice 1002 for November",
        "Team lunch on Friday",
        "Overdue: invoice 1001",
    ];
    foreach (string subject in subjects)
    {
        await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["to"] = "ann@example.com",
            ["message"] = $"From: billing@example.com\r\nTo: ann@example.com\r\nSubject: {subject}\r\n\r\nSee the attached statement.\r\n",
        });
    }
}

// Ann's client deletes UID 2; the messages after it are renumbered, their UIDs are not.
static async Task CompareSearchesAfterDeleteAsync(McpClient curl, string inboxUrl)
{
    await RunCurlAsync(curl, ["-X", "UID STORE 2 +FLAGS (\\Deleted)", inboxUrl]);
    await RunCurlAsync(curl, ["-X", "EXPUNGE", inboxUrl]);
    string numbersAnswer = ReadStandardOutput(await RunCurlAsync(curl, [inboxUrl + "?SUBJECT%20invoice"]));
    Console.Write($"URL query SUBJECT invoice: {numbersAnswer}");
    string uidsAnswer = ReadStandardOutput(await RunCurlAsync(curl, ["-X", "UID SEARCH SUBJECT invoice", inboxUrl]));
    Console.Write($"UID SEARCH SUBJECT invoice: {uidsAnswer}");
}

// curl's fetch marks a message \Seen; list_messages shows which.
static async Task ShowFlagsAsync(McpClient surl, string serverId)
{
    CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "ann@example.com",
        ["mailbox"] = "INBOX",
    });
    foreach (JsonElement message in listed.StructuredContent!.Value.GetProperty("messages").EnumerateArray())
    {
        IEnumerable<string?> flagNames = message
            .GetProperty("flags")
            .EnumerateArray()
            .Select(flag => flag.GetString());
        Console.WriteLine($"UID {message.GetProperty("uid")}: [{string.Join(" ", flagNames)}]");
    }
}

// Fetch one message by UID: only its Subject header field, which curl prints with a blank line after.
static async Task FetchSubjectAsync(McpClient curl, string inboxUrl, long uid)
{
    JsonElement result = await RunCurlAsync(curl, [$"{inboxUrl};UID={uid};SECTION=HEADER.FIELDS%20(SUBJECT)"]);
    int exitCode = result.GetProperty("exitCode").GetInt32();
    if (exitCode != 0)
    {
        string curlError = result.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
        Console.WriteLine($"UID {uid}: curl exit {exitCode}, {curlError}");
        return;
    }

    Console.WriteLine($"UID {uid}: {ReadStandardOutput(result).Trim()}");
}

static string ReadStandardOutput(JsonElement result)
{
    string standardOutput = result.GetProperty("standardOutput").GetProperty("content").GetString()!;
    return standardOutput.Replace("\r\n", "\n");
}

// The curl tool, logged in as Ann; -s keeps the progress meter out, -S keeps an error line in.
static async Task<JsonElement> RunCurlAsync(McpClient curl, string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-S", "-u", "ann@example.com:annpass" }.Concat(curlArguments).ToArray(),
    });
    using JsonDocument parsed = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    return parsed.RootElement.Clone();
}
