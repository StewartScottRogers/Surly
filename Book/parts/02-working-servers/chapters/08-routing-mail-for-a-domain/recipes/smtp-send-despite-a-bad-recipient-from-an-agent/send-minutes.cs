// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent mails the minutes to four people, one of them outside the server's domain: surl-mcp runs
// the mail server, curl-mcp's curl tool sends with --mail-rcpt-allowfails, get_exchanges shows which
// recipient was refused, and the events and list_messages show who was delivered to.
// Run: dotnet run send-minutes.cs -- <case>
//   allowfails   the four, with --mail-rcpt-allowfails (the default)
//   quiet        the same, and what the curl tool said
//   once         the same, and how many DATA commands the server saw
//   headers      the same, and the To header of Ann's copy
//   without      Dee and Carol, without --mail-rcpt-allowfails
//   all-refused  two outside addresses, with --mail-rcpt-allowfails
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "allowfails";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement server = await StartMailServerAsync(surl);
string serverId = server.GetProperty("server_id").GetString()!;
string smtpUrl = server.GetProperty("bound_urls")[0].GetString()!;

// Who the app names, and whether it carries on past a refused recipient.
(string[] recipients, bool shouldAllowFails) = scenario switch
{
    "without" => (new[] { "dee@example.com", "carol@elsewhere.org" }, false),
    "all-refused" => (new[] { "carol@elsewhere.org", "dan@elsewhere.org" }, true),
    _ => (new[] { "ann@example.com", "carol@elsewhere.org", "bob@example.com", "cy@example.com" }, true),
};

using JsonDocument answer = await SendMinutesAsync(curl, smtpUrl, recipients, shouldAllowFails);
int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
string standardError = answer.RootElement.GetProperty("standardError").GetProperty("content").GetString()!;
Console.WriteLine(exitCode == 0 ? "curl exit 0" : $"curl exit {exitCode}: {standardError.Trim()}");

switch (scenario)
{
    case "without":
        Console.WriteLine($"dee@example.com holds {await CountInboxMessagesAsync(surl, serverId, "dee@example.com")}");
        return 0;
    case "all-refused":
        return 0;
    case "quiet":
        Console.WriteLine($"standard error: {standardError.Length} characters");
        return 0;
}

List<string>? deliveredNames = await WaitForDeliveryToCyAsync(surl, serverId);
if (deliveredNames is null)
{
    Console.WriteLine("no delivery to cy@example.com within 10 s");
    return 1;
}

List<string> exchangeLines = await ReadLastExchangeLinesAsync(surl, serverId);

switch (scenario)
{
    case "once":
        Console.WriteLine($"DATA commands: {exchangeLines.Count(line => line == "DATA")}");
        Console.WriteLine($"deliveries: {deliveredNames.Count}");
        break;
    case "headers":
        Console.WriteLine(await ReadAnnToHeaderAsync(surl, serverId));
        break;
    default:
        await PrintRecipientReportAsync(surl, serverId, exchangeLines);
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

// SMTP for example.com only: the app's mailbox and one for each person on the list inside the domain.
static async Task<JsonElement> StartMailServerAsync(McpClient surl)
{
    var serverArguments = new List<string> { "--mail-domain", "example.com" };
    foreach (string owner in new[] { "app", "ann", "bob", "cy", "dee" })
    {
        serverArguments.AddRange(["--mailbox", $"{owner}@example.com:{owner}pass"]);
    }

    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "smtp://127.0.0.1:0" },
        ["arguments"] = serverArguments,
    });
    return started.StructuredContent!.Value;
}

// The send: -s keeps the progress meter out of the answer, -S keeps the error line in.
static async Task<JsonDocument> SendMinutesAsync(McpClient curl, string smtpUrl, string[] recipients, bool shouldAllowFails)
{
    string[] recipientArguments = recipients
        .SelectMany(recipient => new[] { "--mail-rcpt", recipient })
        .ToArray();
    string[] allowFailsArgument = shouldAllowFails ? ["--mail-rcpt-allowfails"] : [];
    string[] curlArguments =
    [
        "-s", "-S", "--crlf", "-u", "app@example.com:apppass", "--mail-from", "app@example.com",
        .. recipientArguments,
        .. allowFailsArgument,
        "-T", "minutes.eml", smtpUrl + "example.com",
    ];
    CallToolResult sent = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    return JsonDocument.Parse(sent.Content.OfType<TextContentBlock>().Single().Text);
}

// Delivery is asynchronous: each delivery is a store_changed event; wait for Cy's, the last, with a bound.
// Answers every delivery seen up to Cy's, or null if the bound passed first.
static async Task<List<string>?> WaitForDeliveryToCyAsync(McpClient surl, string serverId)
{
    var deliveredNames = new List<string>();
    long lastSequence = 0;
    while (!deliveredNames.Any(name => name.StartsWith("cy@example.com/")))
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
            return null;
        }

        JsonElement delivery = waited.GetProperty("event");
        lastSequence = delivery.GetProperty("sequence").GetInt64();
        deliveredNames.Add(delivery.GetProperty("name").GetString()!);
    }

    return deliveredNames;
}

// The server's record of the exchange, once it has ended: every line either side sent.
static async Task<List<string>> ReadLastExchangeLinesAsync(McpClient surl, string serverId)
{
    await WaitForEventAsync(surl, serverId, new()
    {
        ["kinds"] = new[] { "exchange_ended" },
        ["scheme"] = "smtp",
    });
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["scheme"] = "smtp",
    });
    JsonElement lastExchange = recorded.StructuredContent!.Value.GetProperty("exchanges").EnumerateArray().Last();
    return lastExchange.GetProperty("chunks")
        .EnumerateArray()
        .SelectMany(chunk => chunk.GetProperty("data").GetString()!.Split("\r\n", StringSplitOptions.RemoveEmptyEntries))
        .ToList();
}

// The agent's report: each recipient with the answer to its RCPT TO, and what each mailbox holds.
static async Task PrintRecipientReportAsync(McpClient surl, string serverId, List<string> exchangeLines)
{
    for (int lineIndex = 0; lineIndex < exchangeLines.Count - 1; lineIndex++)
    {
        Match recipientCommand = Regex.Match(exchangeLines[lineIndex], "^RCPT TO:<(.+)>$");
        if (!recipientCommand.Success)
        {
            continue;
        }

        string address = recipientCommand.Groups[1].Value;
        string reply = exchangeLines[lineIndex + 1];
        bool wasAccepted = reply.StartsWith("250");
        string holdings = wasAccepted ? $", holds {await CountInboxMessagesAsync(surl, serverId, address)}" : "";
        Console.WriteLine($"{address}: {reply}{holdings}");
    }
}

static async Task<string> ReadAnnToHeaderAsync(McpClient surl, string serverId)
{
    CallToolResult read = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "ann@example.com",
        ["mailbox"] = "INBOX",
        ["uid"] = 1,
    });
    return read.StructuredContent!.Value.GetProperty("text").GetString()!
        .Split("\r\n")
        .First(header => header.StartsWith("To: "));
}

// wait_for_event answers the event, or {"timed_out":true} when its bound, 10 seconds, passes.
static async Task<JsonElement> WaitForEventAsync(McpClient surl, string serverId, Dictionary<string, object?> query)
{
    query["server_id"] = serverId;
    query["timeout_ms"] = 10000;
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", query);
    return waited.StructuredContent!.Value.Clone();
}

static async Task<int> CountInboxMessagesAsync(McpClient surl, string serverId, string owner)
{
    CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = owner,
        ["mailbox"] = "INBOX",
    });
    return listed.StructuredContent!.Value.GetProperty("messages").GetArrayLength();
}
