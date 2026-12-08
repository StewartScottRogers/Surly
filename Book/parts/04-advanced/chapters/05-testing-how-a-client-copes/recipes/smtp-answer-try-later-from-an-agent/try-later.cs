// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests what a mailer does when the server answers a recipient command 451, try later:
// surl-mcp starts a mail server whose first RCPT (or first two) get that temporary error, curl-mcp's
// curl tool sends as the app would, and surl-mcp's tools show what the server applied and stored.
// Run: dotnet run try-later.cs -- <case>
//   retry       the first RCPT is answered 451; the same send again is accepted
//   received    the same, and the EHLO name in the stored message's Received line
//   events      the same, and the events and the wire: one fault applied, one delivery, the 451 on the wire
//   abandon     two recipients, the first RCPT refused (one of two answers): the message is abandoned
//   allowfails  the same send with --mail-rcpt-allowfails (the second answer): bob alone gets it
//   spent       then a plain send to ann, the rule spent
//   bad-reply   a rule whose reply is a code with no text
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "retry";
bool isRefusedTwice = scenario is "abandon" or "allowfails" or "spent";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// SMTP on a free port for example.com, a mailbox for the app, Ann and Bob, and one fault rule on RCPT.
string tryLaterReply = scenario == "bad-reply" ? "451" : "451 4.3.0 try later";
int refusalCount = isRefusedTwice ? 2 : 1;
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0" },
    ["arguments"] = new[]
    {
        "--mail-domain", "example.com",
        "--mailbox", "app@example.com:apppass",
        "--mailbox", "ann@example.com:annpass",
        "--mailbox", "bob@example.com:bobpass",
        "--fault", $"error;scheme=smtp;command=RCPT;reply={tryLaterReply};times={refusalCount}",
    },
});
if (started.IsError == true)
{
    JsonElement refusal = started.StructuredContent!.Value;
    Console.WriteLine($"start refused: {refusal.GetProperty("exit_code")} {refusal.GetProperty("exit_code_name")}: {refusal.GetProperty("lines")[0]}");
    return 0;
}

JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string smtpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// The sequence number of the last delivery seen, so each wait is for a new one.
long lastSequenceSeen = 0;

string[] annOnly = ["ann@example.com"];
string[] annAndBob = ["ann@example.com", "bob@example.com"];
bool wasDelivered = true;
switch (scenario)
{
    case "abandon":
        await SendAsync("first", annAndBob);
        break;
    case "allowfails":
        await SendAsync("first", annAndBob);
        wasDelivered = await SendAsync("second", annAndBob, shouldAllowFailedRecipients: true);
        break;
    case "spent":
        await SendAsync("first", annAndBob);
        await SendAsync("second", annAndBob, shouldAllowFailedRecipients: true);
        wasDelivered = await SendAsync("third", annOnly);
        break;
    default:
        await SendAsync("first", annOnly);
        wasDelivered = await SendAsync("second", annOnly);
        break;
}

if (!wasDelivered)
{
    Console.WriteLine("no delivery within 10 s");
    return 1;
}

await PrintTheRuleAndTheStoreAsync();

if (scenario == "received")
{
    await PrintTheReceivedLineAsync();
}

if (scenario == "events")
{
    await PrintTheEventsAndTheWireAsync();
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

// The app: one message, logged in as app@example.com; the EHLO name is the URL's path.
async Task<bool> SendAsync(string ehloName, string[] recipients, bool shouldAllowFailedRecipients = false)
{
    var curlArguments = new List<string> { "--crlf", "-u", "app@example.com:apppass", "--mail-from", "app@example.com" };
    foreach (string recipient in recipients)
    {
        curlArguments.AddRange(["--mail-rcpt", recipient]);
    }

    if (shouldAllowFailedRecipients)
    {
        curlArguments.Add("--mail-rcpt-allowfails");
    }

    curlArguments.AddRange(["-T", "order.eml", "-w", "%{response_code}", smtpUrl + ehloName]);
    JsonElement sent = await RunCurlAsync(curlArguments.ToArray());
    int exitCode = sent.GetProperty("exitCode").GetInt32();
    string replyCode = sent.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"{ehloName}: curl exit {exitCode}, reply {replyCode}");

    bool wasRefused = exitCode != 0;
    if (wasRefused)
    {
        return true;
    }

    return await WaitForTheNextDeliveryAsync();
}

// Delivery is asynchronous: an accepted send is a delivery event, and the wait for it has a bound.
async Task<bool> WaitForTheNextDeliveryAsync()
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["after_sequence"] = lastSequenceSeen,
        ["timeout_ms"] = 10000,
    });
    JsonElement answer = waited.StructuredContent!.Value;
    bool hasTimedOut = answer.TryGetProperty("timed_out", out _);
    if (hasTimedOut)
    {
        return false;
    }

    lastSequenceSeen = answer.GetProperty("event").GetProperty("sequence").GetInt64();
    return true;
}

// The test: the rule and the store, read without a client.
async Task PrintTheRuleAndTheStoreAsync()
{
    CallToolResult faults = await surl.CallToolAsync("list_faults", new Dictionary<string, object?> { ["server_id"] = serverId });
    JsonElement rule = faults.StructuredContent!.Value.GetProperty("faults")[0];
    Console.WriteLine($"list_faults: {rule.GetProperty("fault_id")} remaining {rule.GetProperty("remaining")}");

    await PrintMessageCountAsync("ann@example.com");
    if (isRefusedTwice)
    {
        await PrintMessageCountAsync("bob@example.com");
    }
}

async Task PrintMessageCountAsync(string owner)
{
    CallToolResult boxes = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = owner,
    });
    JsonElement messageCount = boxes.StructuredContent!.Value.GetProperty("mailboxes")[0].GetProperty("message_count");
    Console.WriteLine($"list_mailboxes: {owner} holds {messageCount}");
}

async Task PrintTheReceivedLineAsync()
{
    CallToolResult message = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "ann@example.com",
        ["mailbox"] = "INBOX",
        ["uid"] = 1,
    });
    string messageText = message.StructuredContent!.Value.GetProperty("text").GetString()!;
    string receivedLine = messageText
        .Split("\r\n")
        .First(line => line.StartsWith("Received: "));
    int commentStart = receivedLine.IndexOf(" (");
    Console.WriteLine(receivedLine[..commentStart]);
}

async Task PrintTheEventsAndTheWireAsync()
{
    CallToolResult applied = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
    });
    JsonElement[] appliedEvents = applied.StructuredContent!.Value.GetProperty("events").EnumerateArray().ToArray();
    Console.WriteLine($"get_events: {appliedEvents.Length} fault_applied, rule {appliedEvents[0].GetProperty("rule_id")}");

    CallToolResult stored = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
    });
    int storeChanges = stored.StructuredContent!.Value.GetProperty("events").GetArrayLength();
    Console.WriteLine($"get_events: {storeChanges} store_changed");

    CallToolResult exchanges = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["scheme"] = "smtp",
    });
    IEnumerable<string?> sentData = exchanges.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Where(chunk => chunk.GetProperty("direction").GetString() == "sent")
        .Select(chunk => chunk.GetProperty("data").GetString());
    string sentText = string.Concat(sentData);
    int tryLaterRepliesSent = sentText.Split("451 4.3.0 try later").Length - 1;
    Console.WriteLine($"get_exchanges: {tryLaterRepliesSent} 451 sent");
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s keeps the progress meter out.
async Task<JsonElement> RunCurlAsync(string[] curlArguments)
{
    string[] quietArguments = ["-s", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
