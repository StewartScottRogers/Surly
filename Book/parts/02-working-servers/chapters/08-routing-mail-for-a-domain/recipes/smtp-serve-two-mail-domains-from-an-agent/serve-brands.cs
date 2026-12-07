// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent serves two mail domains, one.test and two.test: surl-mcp runs one server for both,
// curl-mcp's curl tool sends each brand's mail, and the agent shows, mailbox by mailbox, where each
// message landed.
// Run: dotnet run serve-brands.cs -- <case>
//   welcome       each brand sends its welcome to Ann in its own domain (the default)
//   own-password  an IMAP login as ann@two.test with ann@one.test's password
//   bare-name     an IMAP login as ann
//   third         a send to ann@three.test, then the server's answer to its RCPT TO
//   subdomain     a send to ann@mail.one.test
//   unknown       a send to cy@two.test, which has no mailbox
//   both          one send to Bo in both domains
//   login         an IMAP login as ann@one.test with that address's own password
//   no-domain     a send to ann@three.test on a server started without --mail-domain
//   anonymous     a send to ann@three.test, without a login, on a server given --allow-anonymous too
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "welcome";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0", "imap://127.0.0.1:0" },
    ["arguments"] = BuildServerArguments(scenario),
});
JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string smtpUrl = server.GetProperty("bound_urls")[0].GetString()!;
string imapUrl = server.GetProperty("bound_urls")[1].GetString()!;

switch (scenario)
{
    case "login":
        Console.WriteLine(DescribeCurlOutcome(await RunCurlAsync(curl, "-s", "-S", "-u", "ann@one.test:annone", imapUrl + "INBOX?ALL")));
        break;
    case "no-domain":
        Console.WriteLine(DescribeCurlOutcome(await RunCurlAsync(curl, "-s", "-S", "--crlf", "-u", "sender:sendpass", "--mail-from", "noreply@two.test", "--mail-rcpt", "ann@three.test", "-T", "two.eml", smtpUrl + "two.test")));
        break;
    case "anonymous":
        Console.WriteLine(DescribeCurlOutcome(await RunCurlAsync(curl, "-s", "-S", "--crlf", "--mail-from", "noreply@two.test", "--mail-rcpt", "ann@three.test", "-T", "two.eml", smtpUrl + "two.test")));
        break;
    case "own-password":
        Console.WriteLine(DescribeCurlOutcome(await RunCurlAsync(curl, "-s", "-S", "-u", "ann@two.test:annone", imapUrl + "INBOX?ALL")));
        break;
    case "bare-name":
        Console.WriteLine(DescribeCurlOutcome(await RunCurlAsync(curl, "-s", "-S", "-u", "ann:annone", imapUrl + "INBOX?ALL")));
        break;
    case "third":
        Console.WriteLine(DescribeCurlOutcome(await SendWelcomeAsync("two", "ann@three.test")));
        Console.WriteLine(await ReadRecipientReplyAsync(surl, serverId));
        break;
    case "subdomain":
        Console.WriteLine(DescribeCurlOutcome(await SendWelcomeAsync("one", "ann@mail.one.test")));
        break;
    case "unknown":
        Console.WriteLine(DescribeCurlOutcome(await SendWelcomeAsync("two", "cy@two.test")));
        await PrintUnknownRecipientOutcomeAsync(surl, serverId);
        break;
    case "both":
        Console.WriteLine(DescribeCurlOutcome(await SendWelcomeAsync("one", "bo@one.test", "bo@two.test")));
        await ReportWhereMailLandedAsync(surl, serverId, "bo@one.test", "bo@two.test");
        break;
    default:
        Console.WriteLine(DescribeCurlOutcome(await SendWelcomeAsync("one", "ann@one.test")));
        Console.WriteLine(DescribeCurlOutcome(await SendWelcomeAsync("two", "ann@two.test")));
        await ReportWhereMailLandedAsync(surl, serverId, "ann@one.test", "ann@two.test");
        break;
}

return 0;

// A brand's welcome, sent as that brand's noreply mailbox. --crlf makes the fixture's line ends right.
async Task<JsonElement> SendWelcomeAsync(string brand, params string[] recipients)
{
    string[] recipientArguments = recipients
        .SelectMany(recipient => new[] { "--mail-rcpt", recipient })
        .ToArray();
    string sender = $"noreply@{brand}.test";
    return await RunCurlAsync(curl, ["-s", "-S", "--crlf", "-u", $"{sender}:{brand}pass", "--mail-from", sender, .. recipientArguments, "-T", $"{brand}.eml", $"{smtpUrl}{brand}.test"]);
}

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

// SMTP and IMAP for two domains: a noreply mailbox per brand, and Ann and Bo in each.
// Two servers for comparison: one that names no domain and has one account to send as, and one that
// asks for no login.
static List<string> BuildServerArguments(string scenario)
{
    if (scenario == "no-domain")
    {
        return ["--user", "sender:sendpass"];
    }

    var serverArguments = new List<string> { "--mail-domain", "one.test", "--mail-domain", "two.test" };
    string[] mailboxes = ["noreply@one.test:onepass", "noreply@two.test:twopass", "ann@one.test:annone", "ann@two.test:anntwo", "bo@one.test:boone", "bo@two.test:botwo"];
    foreach (string mailbox in mailboxes)
    {
        serverArguments.AddRange(["--mailbox", mailbox]);
    }

    if (scenario == "anonymous")
    {
        serverArguments.Add("--allow-anonymous");
    }

    return serverArguments;
}

// The curl tool runs curl's own arguments and answers in text that is JSON.
static async Task<JsonElement> RunCurlAsync(McpClient curl, params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}

// What the curl tool said: its exit code, and its error line when it failed.
static string DescribeCurlOutcome(JsonElement answer)
{
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    if (exitCode == 0)
    {
        return "curl exit 0";
    }

    string errorLine = answer.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    return $"curl exit {exitCode}: {errorLine}";
}

// wait_for_event answers the event, or {"timed_out":true} when its bound, 10 seconds unless given, passes.
static async Task<JsonElement> WaitForEventAsync(McpClient surl, string serverId, Dictionary<string, object?> query)
{
    query["server_id"] = serverId;
    query.TryAdd("timeout_ms", 10000);
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", query);
    return waited.StructuredContent!.Value.Clone();
}

// The server's answer to the RCPT TO, from its record of the exchange once it has ended.
static async Task<string> ReadRecipientReplyAsync(McpClient surl, string serverId)
{
    await WaitForEventAsync(surl, serverId, new() { ["kinds"] = new[] { "exchange_ended" }, ["scheme"] = "smtp" });
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["scheme"] = "smtp",
    });
    JsonElement lastExchange = recorded.StructuredContent!.Value.GetProperty("exchanges").EnumerateArray().Last();
    List<string> exchangeLines = lastExchange.GetProperty("chunks")
        .EnumerateArray()
        .SelectMany(chunk => chunk.GetProperty("data").GetString()!.Split("\r\n", StringSplitOptions.RemoveEmptyEntries))
        .ToList();
    int recipientIndex = exchangeLines.FindIndex(line => line.StartsWith("RCPT TO:"));
    return $"{exchangeLines[recipientIndex]} -> {exchangeLines[recipientIndex + 1]}";
}

static async Task PrintUnknownRecipientOutcomeAsync(McpClient surl, string serverId)
{
    await WaitForEventAsync(surl, serverId, new() { ["kinds"] = new[] { "exchange_ended" }, ["scheme"] = "smtp" });
    JsonElement waited = await WaitForEventAsync(surl, serverId, new()
    {
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["name"] = "cy@two.test",
        ["timeout_ms"] = 2000,
    });
    bool hasTimedOut = waited.TryGetProperty("timed_out", out _);
    Console.WriteLine(hasTimedOut ? "no delivery to cy@two.test within 2 s" : "delivered to cy@two.test");

    CallToolResult listed = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "cy@two.test",
    });
    Console.WriteLine($"list_mailboxes cy@two.test: {listed.Content.OfType<TextContentBlock>().First().Text}");
}

// Waits for a delivery to each owner, then shows, mailbox by mailbox, what landed there.
static async Task ReportWhereMailLandedAsync(McpClient surl, string serverId, params string[] owners)
{
    bool haveAllArrived = await WaitForDeliveriesToAsync(surl, serverId, owners);
    if (!haveAllArrived)
    {
        Console.WriteLine("a delivery did not come within 10 s");
        return;
    }

    foreach (string owner in owners)
    {
        await PrintMailboxesOfAsync(surl, serverId, owner);
    }
}

static async Task<bool> WaitForDeliveriesToAsync(McpClient surl, string serverId, string[] owners)
{
    var deliveredNames = new List<string>();
    long lastSequence = 0;
    while (!owners.All(owner => deliveredNames.Any(name => name.StartsWith(owner + "/"))))
    {
        JsonElement waited = await WaitForEventAsync(surl, serverId, new()
        {
            ["kinds"] = new[] { "store_changed" },
            ["store"] = "mail",
            ["after_sequence"] = lastSequence,
        });
        bool hasTimedOut = waited.TryGetProperty("timed_out", out _);
        if (hasTimedOut)
        {
            return false;
        }

        JsonElement delivery = waited.GetProperty("event");
        lastSequence = delivery.GetProperty("sequence").GetInt64();
        deliveredNames.Add(delivery.GetProperty("name").GetString()!);
    }

    return true;
}

static async Task PrintMailboxesOfAsync(McpClient surl, string serverId, string owner)
{
    CallToolResult listed = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = owner,
    });
    foreach (JsonElement mailbox in listed.StructuredContent!.Value.GetProperty("mailboxes").EnumerateArray())
    {
        string mailboxName = mailbox.GetProperty("name").GetString()!;
        int messageCount = mailbox.GetProperty("message_count").GetInt32();
        string subject = await ReadFirstSubjectAsync(surl, serverId, owner, mailboxName);
        Console.WriteLine($"{owner} {mailboxName}: {messageCount} message, UID 1 {subject}");
    }
}

static async Task<string> ReadFirstSubjectAsync(McpClient surl, string serverId, string owner, string mailboxName)
{
    CallToolResult read = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = owner,
        ["mailbox"] = mailboxName,
        ["uid"] = 1,
    });
    return read.StructuredContent!.Value.GetProperty("text").GetString()!
        .Split("\r\n")
        .First(header => header.StartsWith("Subject: "));
}
