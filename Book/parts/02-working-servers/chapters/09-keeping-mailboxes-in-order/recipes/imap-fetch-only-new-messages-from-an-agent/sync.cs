// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent that fetches only new mail: it remembers the highest UID it has read, asks for the UIDs
// above it with UID SEARCH through curl-mcp's curl tool, and fetches those; surl-mcp's record shows
// which messages each pass fetched.
// Run: dotnet run sync.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string Owner = "ann@example.com";
const string OwnerCredentials = "ann@example.com:annpass";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement startedServer = await StartImapServerAsync(surl);
string serverId = startedServer.GetProperty("server_id").GetString()!;
string imapUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
long lastEndedSequence = 0;

await SeedOrderAsync(1);
await SeedOrderAsync(2);
long lastFetchedUid = await RunPassAsync("pass 1", 0);

// Two more orders between passes; list_messages with after_uid says what the next pass should fetch.
await SeedOrderAsync(3);
await SeedOrderAsync(4);
string newerUids = await ListUidsAfterAsync(lastFetchedUid);
Console.WriteLine($"list_messages after_uid {lastFetchedUid}: {newerUids}");
lastFetchedUid = await RunPassAsync("pass 2", lastFetchedUid);
lastFetchedUid = await RunPassAsync("pass 3", lastFetchedUid);

await CompareUidValidityWithStoreAsync();

// Another client deletes message 1; a fifth order arrives. UIDs are not reused; message numbers shift.
await RunCurlAsync("-o", "store1.txt", "-u", OwnerCredentials, "-X", @"STORE 1 +FLAGS (\Deleted)", imapUrl + "INBOX");
string expungeAnswer = await ReadCurlOutputAsync("-u", OwnerCredentials, "-X", "EXPUNGE", imapUrl + "INBOX");
Console.WriteLine($"EXPUNGE: {expungeAnswer}");
await SeedOrderAsync(5);
lastFetchedUid = await RunPassAsync("pass 4", lastFetchedUid);

string searchFromFive = await ReadCurlOutputAsync("-u", OwnerCredentials, imapUrl + "INBOX?UID%205:*");
Console.WriteLine($"URL query INBOX?UID%205:*: {searchFromFive}");
JsonElement goneAnswer = await RunCurlAsync("-u", OwnerCredentials, imapUrl + "INBOX;UID=1");
Console.WriteLine($"UID 1: curl exit {goneAnswer.GetProperty("exitCode")}");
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

// One pass: UID SEARCH above the remembered UID, keep only UIDs above it (* is the largest in use), fetch each.
async Task<long> RunPassAsync(string passName, long lastUid)
{
    long lastExchangeId = await FindLastExchangeIdAsync();
    string searchAnswer = await ReadCurlOutputAsync("-u", OwnerCredentials, "-X", $"UID SEARCH UID {lastUid + 1}:*", imapUrl + "INBOX");
    long[] newUids = searchAnswer
        .Split(' ')
        .Skip(2)
        .Select(long.Parse)
        .Where(uid => uid > lastUid)
        .ToArray();
    foreach (long uid in newUids)
    {
        await RunCurlAsync("-o", $"message{uid}.eml", "-u", OwnerCredentials, imapUrl + $"INBOX;UID={uid}");
    }

    await WaitUntilEveryExchangeHasEndedAsync();
    string uidFetchesReceived = await DescribeUidFetchesAfterAsync(lastExchangeId);

    long newLastUid = newUids.Length > 0 ? newUids.Max() : lastUid;
    string fetchedList = newUids.Length > 0 ? string.Join(" ", newUids) : "none";
    string receivedList = uidFetchesReceived.Length > 0 ? uidFetchesReceived : "no UID FETCH";
    Console.WriteLine($"{passName} (after UID {lastUid}): {searchAnswer}; fetched {fetchedList}; last UID {newLastUid}");
    Console.WriteLine($"{passName}, surl received: {receivedList}");
    return newLastUid;
}

// Each curl call is one exchange: wait, at most 10 s for each, until surl has ended every one it started.
async Task WaitUntilEveryExchangeHasEndedAsync()
{
    while (await CountEventsAsync("exchange_ended") < await CountEventsAsync("exchange_started"))
    {
        CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["kinds"] = new[] { "exchange_ended" },
            ["after_sequence"] = lastEndedSequence,
            ["timeout_ms"] = 10_000,
        });
        JsonElement endedEvent = waited.StructuredContent!.Value.GetProperty("event");
        lastEndedSequence = endedEvent.GetProperty("sequence").GetInt64();
    }
}

async Task<int> CountEventsAsync(string kind)
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { kind },
        ["max_events"] = 500,
    });
    return events.StructuredContent!.Value.GetProperty("events").GetArrayLength();
}

async Task<long> FindLastExchangeIdAsync()
{
    var exchangeArguments = new Dictionary<string, object?> { ["server_id"] = serverId, ["max_exchanges"] = 100 };
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", exchangeArguments);
    return recorded.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .Select(exchange => exchange.GetProperty("exchange_id").GetInt64())
        .DefaultIfEmpty(0)
        .Max();
}

// What the pass asked surl to fetch: every UID FETCH command it received after the given exchange.
async Task<string> DescribeUidFetchesAfterAsync(long lastExchangeId)
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_exchange_id"] = lastExchangeId,
    });
    IEnumerable<string> uidFetchCommands = recorded.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .SelectMany(chunk => chunk.GetProperty("data").GetString()!.Split("\r\n"))
        .Where(line => line.Contains(" UID FETCH "))
        .Select(WithoutTag);
    return string.Join(" | ", uidFetchCommands);
}

async Task<string> ListUidsAfterAsync(long afterUid)
{
    CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = Owner,
        ["mailbox"] = "INBOX",
        ["after_uid"] = afterUid,
    });
    IEnumerable<JsonElement> uids = listed.StructuredContent!.Value
        .GetProperty("messages")
        .EnumerateArray()
        .Select(message => message.GetProperty("uid"));
    return string.Join(" ", uids);
}

// UIDNEXT, and UIDVALIDITY against list_mailboxes' uid_validity.
async Task CompareUidValidityWithStoreAsync()
{
    string statusAnswer = await ReadCurlOutputAsync("-u", OwnerCredentials, "-X", "STATUS INBOX (UIDNEXT UIDVALIDITY)", imapUrl);
    CallToolResult listed = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?> { ["server_id"] = serverId, ["owner"] = Owner });
    JsonElement inbox = listed.StructuredContent!.Value
        .GetProperty("mailboxes")
        .EnumerateArray()
        .Single(mailbox => mailbox.GetProperty("name").GetString() == "INBOX");

    string uidNext = statusAnswer.Split(' ')[4];
    bool isSameUidValidity = statusAnswer.Contains($"UIDVALIDITY {inbox.GetProperty("uid_validity")})");
    Console.WriteLine($"STATUS: UIDNEXT {uidNext}; UIDVALIDITY equals uid_validity: {isSameUidValidity}");
}

// seed_mail delivers one order; wait_for_event answers its store_changed event, or timed_out after 10 s.
async Task SeedOrderAsync(int orderNumber)
{
    await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["to"] = Owner,
        ["message"] = $"From: shop@example.com\r\nTo: {Owner}\r\nSubject: Order {orderNumber} shipped\r\n\r\nOn its way.\r\n",
    });
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["name"] = $"{Owner}/INBOX/;UID={orderNumber}",
        ["timeout_ms"] = 10_000,
    });
    bool hasArrived = waited.StructuredContent!.Value.TryGetProperty("event", out _);
    if (!hasArrived)
    {
        throw new TimeoutException($"order {orderNumber} never arrived");
    }
}

async Task<string> ReadCurlOutputAsync(params string[] curlArguments)
{
    JsonElement answer = await RunCurlAsync(curlArguments);
    return answer.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s -S keeps only errors.
async Task<JsonElement> RunCurlAsync(params string[] curlArguments)
{
    string[] quietArguments = ["-s", "-S", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}

// An IMAP command line starts with its tag; the command is what follows the first space.
static string WithoutTag(string commandLine) => commandLine[(commandLine.IndexOf(' ') + 1)..];
