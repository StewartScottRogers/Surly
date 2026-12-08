// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An app's mail goes missing three ways. The app sends through curl-mcp's curl tool to a surl-mcp mail server; for each
// send the agent waits for the exchange to end, reads the refusals in get_exchanges, then waits for a delivery event for
// each recipient the server accepted, and says what stopped the mail. Run: dotnet run why-no-mail.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. The app's two messages are here.
string workingFolder = Directory.GetCurrentDirectory();
File.WriteAllText("report.eml", "From: app@example.com\r\nTo: ann@example.com\r\nSubject: Nightly report\r\n\r\nAll 42 jobs finished.\r\n");
File.WriteAllText("report-with-log.eml", BuildReportWithJobLog());

await using McpClient surl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "surl-mcp",
    Command = "surl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["SURL_MCP_ROOT"] = workingFolder },
}));
await using McpClient curl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "curl-mcp",
    Command = "curl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["CURL_MCP_ROOT"] = workingFolder },
}));

// The mail server as it runs for the app: one domain, three mailboxes, and messages of at most 2 KiB.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0" },
    ["arguments"] = new[]
    {
        "--mail-domain", "example.com",
        "--mailbox", "app@example.com:apppass",
        "--mailbox", "ann@example.com:annpass",
        "--mailbox", "bob@example.com:bobpass",
        "--max-filesize", "2k",
    },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string smtpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
long lastSequence = 0;

await ExplainWhatHappenedToSendAsync("the report with its job log, to ann", "report-with-log.eml", ["ann@example.com"]);
await ExplainWhatHappenedToSendAsync("the report, to ann and bob", "report.eml", ["ann@example.com", "bob@example.org"], ["--mail-rcpt-allowfails"]);
await ExplainWhatHappenedToSendAsync("the report, to carol", "report.eml", ["carol@example.com"]);
return 0;

async Task ExplainWhatHappenedToSendAsync(string sendDescription, string messageFile, string[] recipients, string[]? extraArguments = null)
{
    JsonElement curlAnswer = await SendAsTheAppDoesAsync(messageFile, recipients, extraArguments ?? []);
    string standardError = curlAnswer.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    Console.WriteLine($"{sendDescription}: curl exit {curlAnswer.GetProperty("exitCode")}, standardError \"{standardError}\"");

    long sequenceBeforeExchangeEnded = lastSequence;
    List<(string Sent, string Reply)> commandsAndReplies = await ReadEndedExchangeAsync();

    ReportRefusals(commandsAndReplies, messageFile);

    bool wasMessageAccepted = commandsAndReplies.Any(pair => pair.Sent == "." && pair.Reply.StartsWith("250"));
    if (!wasMessageAccepted)
    {
        Console.WriteLine("  the message itself was never accepted, so nothing was delivered");
        return;
    }

    List<string> acceptedRecipients = commandsAndReplies
        .Where(pair => pair.Sent.StartsWith("RCPT TO:<"))
        .Where(pair => pair.Reply.StartsWith("250"))
        .Select(pair => pair.Sent[9..^1])
        .ToList();
    foreach (string recipient in acceptedRecipients)
    {
        await ReportDeliveryAsync(recipient, sequenceBeforeExchangeEnded);
    }
}

// The app's send, quiet as an app runs it.
async Task<JsonElement> SendAsTheAppDoesAsync(string messageFile, string[] recipients, string[] extraArguments)
{
    var arguments = new List<string> { "-s", "-m", "10", "-u", "app@example.com:apppass", "--mail-from", "app@example.com" };
    foreach (string recipient in recipients)
    {
        arguments.AddRange(["--mail-rcpt", recipient]);
    }

    arguments.AddRange(extraArguments);
    arguments.AddRange(["-T", messageFile, smtpUrl + "app.example.com"]);
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = arguments.ToArray() });
    string answerText = ran.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

// Wait, at most 10 s, until surl has ended the exchange; then read it as each reply with the line the client sent just before it.
async Task<List<(string Sent, string Reply)>> ReadEndedExchangeAsync()
{
    CallToolResult ended = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["scheme"] = "smtp",
        ["after_sequence"] = lastSequence,
        ["timeout_ms"] = 10000,
    });
    JsonElement endedEvent = ended.StructuredContent!.Value.GetProperty("event");
    lastSequence = endedEvent.GetProperty("sequence").GetInt64();

    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_exchange_id"] = endedEvent.GetProperty("exchange_id").GetInt64() - 1,
        ["max_exchanges"] = 1,
    });
    JsonElement exchange = recorded.StructuredContent!.Value.GetProperty("exchanges")[0];
    return PairCommandsWithReplies(exchange);
}

static List<(string Sent, string Reply)> PairCommandsWithReplies(JsonElement exchange)
{
    var commandsAndReplies = new List<(string Sent, string Reply)>();
    string lastReceivedLine = "";
    foreach (JsonElement chunk in exchange.GetProperty("chunks").EnumerateArray())
    {
        bool isFromClient = chunk.GetProperty("direction").GetString() == "received";
        string[] lines = chunk.GetProperty("data").GetString()!.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        if (isFromClient)
        {
            lastReceivedLine = lines.LastOrDefault() ?? lastReceivedLine;
            continue;
        }

        foreach (string reply in lines)
        {
            commandsAndReplies.Add((lastReceivedLine, reply));
        }
    }

    return commandsAndReplies;
}

static void ReportRefusals(List<(string Sent, string Reply)> commandsAndReplies, string messageFile)
{
    List<(string Sent, string Reply)> refusals = commandsAndReplies
        .Where(pair => pair.Reply[0] is '4' or '5')
        .ToList();
    string refusedText = refusals.Count == 0
        ? "nothing"
        : string.Join("; ", refusals.Select(pair => $"{pair.Sent} -> {pair.Reply}"));
    Console.WriteLine($"  refused: {refusedText}");

    bool wasRefusedForSize = refusals.Any(pair => pair.Reply.StartsWith("552"));
    if (!wasRefusedForSize)
    {
        return;
    }

    string? advertisedSizeLimit = commandsAndReplies
        .Select(pair => pair.Reply)
        .FirstOrDefault(reply => reply.StartsWith("250-SIZE ") || reply.StartsWith("250 SIZE "));
    long messageSize = new FileInfo(messageFile).Length;
    Console.WriteLine($"  the server's EHLO reply said: {advertisedSizeLimit?[4..]}; the message is {messageSize} bytes");
}

// Was the mail delivered to a recipient the server accepted with 250? Wait at most 5 s for it.
async Task ReportDeliveryAsync(string recipient, long afterSequence)
{
    CallToolResult delivered = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["name"] = recipient,
        ["after_sequence"] = afterSequence,
        ["timeout_ms"] = 5000,
    });
    if (delivered.StructuredContent!.Value.TryGetProperty("event", out JsonElement deliveryEvent))
    {
        Console.WriteLine($"  {recipient}: accepted, delivered to {deliveryEvent.GetProperty("name").GetString()}");
        lastSequence = Math.Max(lastSequence, deliveryEvent.GetProperty("sequence").GetInt64());
        return;
    }

    CallToolResult mailboxes = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?> { ["server_id"] = serverId, ["owner"] = recipient });
    string mailboxesText = mailboxes.Content.OfType<TextContentBlock>().First().Text.Trim();
    Console.WriteLine($"  {recipient}: accepted with 250, delivered nowhere within 5 s; list_mailboxes: {mailboxesText}");
}

// The nightly report with a job log attached, larger than the server's 2 KiB limit.
static string BuildReportWithJobLog()
{
    var message = new StringBuilder("From: app@example.com\r\nTo: ann@example.com\r\nSubject: Nightly report\r\nMIME-Version: 1.0\r\n" +
        "Content-Type: multipart/mixed; boundary=b1\r\n\r\n--b1\r\nContent-Type: text/plain\r\n\r\nAll 42 jobs finished.\r\n" +
        "--b1\r\nContent-Type: text/csv; name=jobs.csv\r\nContent-Transfer-Encoding: base64\r\n\r\n");
    for (int jobNumber = 0; jobNumber < 40; jobNumber++)
    {
        string logLines = $"job,{jobNumber:D3},ok,finished at 02:{jobNumber:D2}\n" + "padding,padding\n";
        message.Append(Convert.ToBase64String(Encoding.ASCII.GetBytes(logLines)) + "\r\n");
    }

    return message.Append("--b1--\r\n").ToString();
}
