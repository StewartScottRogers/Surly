// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent walks a large mailbox with list_messages, a page at a time: each page starts after the
// last UID seen, and has_more says when to stop, so no message is missed or seen twice.
// Run: dotnet run walk-mailbox.cs -- <case>
//   walk     60 messages, pages of 25 (the default)
//   exact    50 messages, pages of 25
//   arrives  60 messages; one more is seeded after the first page
//   deleted  60 messages; UID 10, already seen, is deleted over IMAP after the first page
//   limit    a page with a limit of 0
//   bounds   101 messages; a page with no limit, then one with a limit of 1001
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "walk";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

(string serverId, string imapUrl) = await StartMailServerAsync(surl);

// The mailbox under test: one order notice per message.
int messageCount = scenario switch
{
    "exact" => 50,
    "bounds" => 101,
    _ => 60,
};
for (int order = 1; order <= messageCount; order++)
{
    await SeedOrderAsync(surl, serverId, order);
}

if (scenario == "limit")
{
    await TryPageAsync(surl, serverId, 0);
    return 0;
}

if (scenario == "bounds")
{
    await ShowPageBoundsAsync(surl, serverId);
    return 0;
}

// The walk: each page asks for the messages after the last UID seen, at most 25 of them.
var seenUids = new List<long>();
long afterUid = 0;
for (int page = 1; ; page++)
{
    JsonElement answer = await ListPageAsync(surl, serverId, afterUid, 25);
    long[] uids = answer
        .GetProperty("messages")
        .EnumerateArray()
        .Select(message => message.GetProperty("uid").GetInt64())
        .ToArray();
    bool hasMore = answer.GetProperty("has_more").GetBoolean();
    Console.WriteLine($"page {page}: {uids.Length} messages, UIDs {uids[0]} to {uids[^1]}, has_more {InLowerCase(hasMore)}");
    seenUids.AddRange(uids);
    if (!hasMore)
    {
        break;
    }

    afterUid = uids[^1];
    if (page == 1)
    {
        await ChangeMailboxDuringWalkAsync(surl, curl, serverId, imapUrl, scenario, messageCount);
    }
}

bool hasNoRepeats = seenUids.Distinct().Count() == seenUids.Count;
bool isEachSeenOnceInOrder = hasNoRepeats && seenUids.SequenceEqual(seenUids.Order());
string verdict = isEachSeenOnceInOrder ? "each once, in UID order" : "with repeats or out of order";
Console.WriteLine($"{seenUids.Count} messages, {verdict}");
if (scenario == "deleted")
{
    await ShowTwentySixthByPositionAsync(surl, serverId);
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

static async Task TryPageAsync(McpClient surl, string serverId, int? limit)
{
    try
    {
        await ListPageAsync(surl, serverId, 0, limit);
    }
    catch (McpProtocolException refused)
    {
        Console.WriteLine(refused.Message);
    }
}

static async Task ShowPageBoundsAsync(McpClient surl, string serverId)
{
    // No limit given: how many come back, and what each one carries.
    JsonElement unlimited = await ListPageAsync(surl, serverId, 0, null);
    JsonElement messages = unlimited.GetProperty("messages");
    bool hasMore = unlimited.GetProperty("has_more").GetBoolean();
    Console.WriteLine($"no limit: {messages.GetArrayLength()} messages, has_more {InLowerCase(hasMore)}");
    IEnumerable<string> fieldNames = messages[0]
        .EnumerateObject()
        .Select(field => field.Name);
    Console.WriteLine($"each has: {string.Join(", ", fieldNames)}");
    await TryPageAsync(surl, serverId, 1001);
}

static async Task ChangeMailboxDuringWalkAsync(McpClient surl, McpClient curl, string serverId, string imapUrl, string scenario, int messageCount)
{
    switch (scenario)
    {
        case "arrives":
            await SeedOrderAsync(surl, serverId, messageCount + 1);
            break;
        case "deleted":
            await DeleteUidTenAsync(curl, imapUrl);
            break;
    }
}

// Ann's mail client deletes UID 10 over IMAP: flag it \Deleted, then expunge.
static async Task DeleteUidTenAsync(McpClient curl, string imapUrl)
{
    foreach (string command in new[] { "UID STORE 10 +FLAGS (\\Deleted)", "EXPUNGE" })
    {
        await curl.CallToolAsync("curl", new Dictionary<string, object?>
        {
            ["args"] = new[] { "-s", "-S", "-u", "ann@example.com:annpass", "-X", command, imapUrl + "INBOX" },
        });
    }
}

// Counting by position instead: the 26th message is no longer UID 26.
static async Task ShowTwentySixthByPositionAsync(McpClient surl, string serverId)
{
    JsonElement everyMessage = await ListPageAsync(surl, serverId, 0, 1000);
    long twentySixthUid = everyMessage.GetProperty("messages")[25].GetProperty("uid").GetInt64();
    Console.WriteLine($"by position, the 26th message is now UID {twentySixthUid}");
}

static async Task<JsonElement> ListPageAsync(McpClient surl, string serverId, long afterUid, int? limit)
{
    var listArguments = new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "ann@example.com",
        ["mailbox"] = "INBOX",
        ["after_uid"] = afterUid,
    };
    if (limit is not null)
    {
        listArguments["limit"] = limit;
    }

    CallToolResult listed = await surl.CallToolAsync("list_messages", listArguments);
    return listed.StructuredContent!.Value.Clone();
}

static async Task SeedOrderAsync(McpClient surl, string serverId, int order)
{
    await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["to"] = "ann@example.com",
        ["message"] = $"From: shop@example.com\r\nTo: ann@example.com\r\nSubject: Order {order} shipped\r\n\r\nOrder {order} left the warehouse.\r\n",
    });
}

static string InLowerCase(bool value) => value.ToString().ToLowerInvariant();
