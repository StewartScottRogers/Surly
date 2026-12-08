// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent explains why mail an app sent never arrived: get_exchanges shows the server accepted the
// recipient and the message, list_mailboxes shows no mailbox has that address, and no delivery
// event came, so the server discarded it.
// Run: dotnet run explain.cs [-- <case>]
//   (no argument)  the app sends to anne@example.com, a typo; the agent explains
//   dialogue       the same send, then the recipient's and the message's replies from get_exchanges
//   mailboxes      the same send, then list_mailboxes for the typo and for Ann
//   events         the same send, then the store_changed events the server kept
//   outside        the app's typo is outside the domain, ann@example.cm
//   catch-all      the server is started with --mail-catch-all; the same typo
//   delivered      for comparison, the address spelled right, ann@example.com
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "explain";
string recipient = scenario switch
{
    "outside" => "ann@example.cm",
    "delivered" => "ann@example.com",
    _ => "anne@example.com",
};
bool shouldCatchAllMail = scenario == "catch-all";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// SMTP for example.com: the app's mailbox and Ann's.
var serverArguments = new List<string> { "--mail-domain", "example.com", "--mailbox", "app@example.com:apppass", "--mailbox", "ann@example.com:annpass" };
if (shouldCatchAllMail)
{
    serverArguments.AddRange(["--mailbox", "postmaster@example.com:pmpass", "--mail-catch-all", "example.com=postmaster@example.com"]);
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string smtpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

await SendAsTheAppAsync();

// The record is complete once the exchange has ended; then a bounded wait for the delivery.
await CallSurlAsync("wait_for_event", new() { ["kinds"] = new[] { "exchange_ended" }, ["scheme"] = "smtp", ["timeout_ms"] = 10000 });
CallToolResult deliveryWait = await CallSurlAsync("wait_for_event", new() { ["kinds"] = new[] { "store_changed" }, ["store"] = "mail", ["timeout_ms"] = 2000 });
JsonElement deliveryWaited = deliveryWait.StructuredContent!.Value;
List<DialogueLine> dialogue = await DialogueAsync();

switch (scenario)
{
    case "dialogue":
        PrintReplyTo("RCPT TO", $"RCPT TO:<{recipient}>");
        PrintReplyTo(".", ".");
        return 0;
    case "mailboxes":
        await PrintMailboxesOfAsync(recipient);
        await PrintMailboxesOfAsync("ann@example.com");
        return 0;
    case "events":
        CallToolResult storeChanges = await CallSurlAsync("get_events", new() { ["kinds"] = new[] { "store_changed" }, ["store"] = "mail" });
        int storeChangeCount = storeChanges.StructuredContent!.Value.GetProperty("events").GetArrayLength();
        Console.WriteLine($"store_changed events: {storeChangeCount}");
        return 0;
    case "outside":
        PrintReplyTo("RCPT TO", $"RCPT TO:<{recipient}>");
        return 0;
    case "catch-all":
        PrintDelivery();
        return 0;
    case "delivered":
        PrintReplyTo("RCPT TO", $"RCPT TO:<{recipient}>");
        PrintReplyTo(".", ".");
        PrintDelivery();
        return 0;
}

await ExplainWhatHappenedAsync();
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

// The app's send, as the app makes it.
async Task SendAsTheAppAsync()
{
    CallToolResult sent = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-S", "--crlf", "-u", "app@example.com:apppass", "--mail-from", "app@example.com", "--mail-rcpt", recipient, "-T", "welcome.eml", smtpUrl + "shop.example.com" },
    });
    string answerText = sent.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    Console.WriteLine($"the app: curl exit {answer.RootElement.GetProperty("exitCode").GetInt32()}");
}

// The agent's explanation, from what the server recorded.
async Task ExplainWhatHappenedAsync()
{
    bool wasDelivered = !deliveryWaited.TryGetProperty("timed_out", out _);
    bool wasRecipientAccepted = ReplyTo("RCPT TO").StartsWith("250");
    bool wasMessageAccepted = ReplyTo(".").StartsWith("250");
    CallToolResult recipientMailboxes = await CallSurlAsync("list_mailboxes", new() { ["owner"] = recipient });
    bool hasMailbox = recipientMailboxes.IsError != true;
    Console.WriteLine($"recipient accepted: {wasRecipientAccepted}; message accepted: {wasMessageAccepted}; delivered: {wasDelivered}; {recipient} has a mailbox: {hasMailbox}");

    bool wasDiscarded = wasRecipientAccepted && wasMessageAccepted && !wasDelivered && !hasMailbox;
    if (wasDiscarded)
    {
        Console.WriteLine($"explanation: the server took the mail for {recipient}, an address in its domain with no mailbox, and discarded it");
    }
}

// The server's reply is the line after the client's command.
string ReplyTo(string command)
{
    int commandIndex = dialogue.FindIndex(line => line.Speaker == "C" && line.Text.StartsWith(command));
    return dialogue[commandIndex + 1].Text;
}

void PrintReplyTo(string command, string shownCommand)
{
    Console.WriteLine($"{shownCommand} -> {ReplyTo(command)}");
}

void PrintDelivery()
{
    JsonElement delivery = deliveryWaited.GetProperty("event");
    Console.WriteLine($"{delivery.GetProperty("change").GetString()} {delivery.GetProperty("name").GetString()}");
}

async Task PrintMailboxesOfAsync(string owner)
{
    CallToolResult mailboxes = await CallSurlAsync("list_mailboxes", new() { ["owner"] = owner });
    if (mailboxes.IsError == true)
    {
        Console.WriteLine($"{owner}: tool error: {mailboxes.Content.OfType<TextContentBlock>().Single().Text}");
        return;
    }

    IEnumerable<string?> mailboxNames = mailboxes.StructuredContent!.Value
        .GetProperty("mailboxes")
        .EnumerateArray()
        .Select(mailbox => mailbox.GetProperty("name").GetString());
    Console.WriteLine($"{owner}: {string.Join(", ", mailboxNames)}");
}

async Task<CallToolResult> CallSurlAsync(string tool, Dictionary<string, object?> arguments)
{
    arguments["server_id"] = serverId;
    return await surl.CallToolAsync(tool, arguments);
}

// The last SMTP exchange from get_exchanges, a line per protocol line: C what the client sent, S what the server sent.
async Task<List<DialogueLine>> DialogueAsync()
{
    CallToolResult got = await CallSurlAsync("get_exchanges", new() { ["scheme"] = "smtp" });
    JsonElement lastExchange = got.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .Last();

    var lines = new List<DialogueLine>();
    foreach (JsonElement chunk in lastExchange.GetProperty("chunks").EnumerateArray())
    {
        string speaker = chunk.GetProperty("direction").GetString() == "received" ? "C" : "S";
        string data = chunk.GetProperty("data").GetString()!;
        string withoutFinalLineEnd = data.EndsWith("\r\n") ? data[..^2] : data;
        foreach (string text in withoutFinalLineEnd.Split("\r\n"))
        {
            lines.Add(new DialogueLine(speaker, text));
        }
    }

    return lines;
}

// One protocol line: C for what the client sent, S for what the server sent.
record DialogueLine(string Speaker, string Text);
