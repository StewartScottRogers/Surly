// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent sends mail with curl-mcp's curl tool and confirms the delivery with one wait_for_event
// call, filtered to the recipient's mailbox and to events after those already kept, instead of
// asking the mailbox over and over.
// Run: dotnet run confirm-delivery.cs -- <case>
//   confirm    send to Ann, wait for her delivery, read it (the default)
//   stale      the same, but the wait leaves out after_sequence
//   bob-first  send to Bob, then to Ann; the wait is for Ann
//   never      send to cy@example.com, which has no mailbox
//   busy       confirm, after 120 more messages are already in Ann's INBOX
//   one-page   busy, but reading only the first get_events answer
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "confirm";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement mailServer = await StartMailServerAsync(surl);
string serverId = mailServer.GetProperty("server_id").GetString()!;
string smtpUrl = mailServer.GetProperty("bound_urls")[0].GetString()!;

// Earlier in the session: a welcome message already in Ann's INBOX, and its event kept.
await SeedForAnnAsync(surl, serverId, "From: shop@example.com\r\nSubject: Welcome\r\n\r\nWelcome to the shop.\r\n");

// In a longer session: 120 more messages, so more events than one get_events answer holds.
bool isSessionBusy = scenario is "busy" or "one-page";
if (isSessionBusy)
{
    await SeedOldMessagesAsync(surl, serverId, 120);
}

// Before sending: the sequence number of the last event the server has kept.
bool shouldStopAtFirstPage = scenario == "one-page";
long lastSequence = await FindLastEventSequenceAsync(surl, serverId, shouldStopAtFirstPage);

// The send, with the curl tool: one per recipient.
string[] recipients = scenario switch
{
    "bob-first" => ["bob@example.com", "ann@example.com"],
    "never" => ["cy@example.com"],
    _ => ["ann@example.com"],
};
foreach (string recipient in recipients)
{
    await SendOrderAsync(curl, smtpUrl, recipient);
}

// One wait, not a loop: the next change to the recipient's mailbox after the last kept event.
string awaitedOwner = recipients[^1];
int timeoutMs = scenario == "never" ? 2000 : 10000;
bool shouldWaitAfterLastSequence = scenario != "stale";
long? afterSequence = shouldWaitAfterLastSequence ? lastSequence : null;
JsonElement waitAnswer = await WaitForDeliveryAsync(surl, serverId, awaitedOwner, timeoutMs, afterSequence);
if (waitAnswer.TryGetProperty("timed_out", out _))
{
    Console.WriteLine($"no delivery to {awaitedOwner} within 2 s: {waitAnswer.GetRawText()}");
    return 1;
}

JsonElement delivered = waitAnswer.GetProperty("event");
string eventName = delivered.GetProperty("name").GetString()!;
Console.WriteLine($"event: {delivered.GetProperty("change").GetString()} {eventName}");

// The event's name is owner/mailbox/;UID=n: enough to read the message that came.
int uid = int.Parse(eventName.Split("UID=")[1]);
Console.WriteLine(await ReadSubjectLineAsync(surl, serverId, awaitedOwner, uid));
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

// A mail server for example.com: the shop app's mailbox, Ann's and Bob's.
static async Task<JsonElement> StartMailServerAsync(McpClient surl)
{
    var serverArguments = new List<string> { "--mail-domain", "example.com" };
    foreach (string person in new[] { "shop", "ann", "bob" })
    {
        serverArguments.AddRange(["--mailbox", $"{person}@example.com:{person}pass"]);
    }

    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "smtp://127.0.0.1:0" },
        ["arguments"] = serverArguments,
    });
    return started.StructuredContent!.Value;
}

static async Task SeedForAnnAsync(McpClient surl, string serverId, string message)
{
    await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["to"] = "ann@example.com",
        ["message"] = message,
    });
}

static async Task SeedOldMessagesAsync(McpClient surl, string serverId, int count)
{
    for (int n = 0; n < count; n++)
    {
        await SeedForAnnAsync(surl, serverId, "From: shop@example.com\r\nSubject: Old\r\n\r\nAn old message.\r\n");
    }
}

// get_events answers a page, oldest first: ask again after the last one until has_more is false.
static async Task<long> FindLastEventSequenceAsync(McpClient surl, string serverId, bool shouldStopAtFirstPage)
{
    long lastSequence = 0;
    bool hasMore = true;
    while (hasMore)
    {
        var pageQuery = new Dictionary<string, object?> { ["server_id"] = serverId, ["after_sequence"] = lastSequence };
        CallToolResult kept = await surl.CallToolAsync("get_events", pageQuery);
        JsonElement page = kept.StructuredContent!.Value;
        JsonElement events = page.GetProperty("events");
        lastSequence = events.EnumerateArray()
            .Select(keptEvent => keptEvent.GetProperty("sequence").GetInt64())
            .DefaultIfEmpty(lastSequence)
            .Max();
        hasMore = page.GetProperty("has_more").GetBoolean();

        // The mistake, kept to show it: stopping at the first answer.
        if (shouldStopAtFirstPage)
        {
            Console.WriteLine($"first get_events answer: {events.GetArrayLength()} events, has_more {page.GetProperty("has_more").GetRawText()}");
            break;
        }
    }

    return lastSequence;
}

static async Task SendOrderAsync(McpClient curl, string smtpUrl, string recipient)
{
    string[] curlArguments =
    [
        "-s", "-S", "-u", "shop@example.com:shoppass", "--mail-from", "shop@example.com", "--mail-rcpt", recipient,
        "-T", "order.eml", smtpUrl + "shop.example.com",
    ];
    CallToolResult sent = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(sent.Content.OfType<TextContentBlock>().Single().Text);
    Console.WriteLine($"curl to {recipient}: exit {answer.RootElement.GetProperty("exitCode").GetInt32()}");
}

static async Task<JsonElement> WaitForDeliveryAsync(McpClient surl, string serverId, string owner, int timeoutMs, long? afterSequence)
{
    var waitQuery = new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["name"] = owner,
        ["timeout_ms"] = timeoutMs,
    };
    if (afterSequence is long sequence)
    {
        waitQuery["after_sequence"] = sequence;
    }

    CallToolResult waited = await surl.CallToolAsync("wait_for_event", waitQuery);
    return waited.StructuredContent!.Value;
}

static async Task<string> ReadSubjectLineAsync(McpClient surl, string serverId, string owner, int uid)
{
    CallToolResult read = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = owner,
        ["mailbox"] = "INBOX",
        ["uid"] = uid,
    });
    string messageText = read.StructuredContent!.Value.GetProperty("text").GetString()!;
    return messageText
        .Split("\r\n")
        .First(line => line.StartsWith("Subject: "));
}
