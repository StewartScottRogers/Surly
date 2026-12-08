// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent finds where an app's mail went: surl-mcp runs the mail server, curl-mcp's curl tool plays
// the app, and when nothing reaches Ann the agent reads the SMTP dialogue from get_exchanges and says
// who the envelope named.
// Run: dotnet run read-dialogue.cs -- <case>
//   astray   the app names the test address left in its settings (the default)
//   landed   the same, then what each mailbox holds
//   login    the same, then the client's lines before MAIL FROM
//   stored   the same, then the top of the copy the server stored
//   fixed    the app names Ann
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "astray";
string recipient = scenario == "fixed" ? "ann@example.com" : "test@example.com";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// SMTP for example.com: the app's mailbox, Ann's, and the test address from the app's development.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0" },
    ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", "app@example.com:apppass", "--mailbox", "ann@example.com:annpass", "--mailbox", "test@example.com:testpass" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string smtpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

await SendAsTheAppAsync();

// The exchange is complete once the server has ended it; wait for that, then for Ann's mail, each with a bound.
await WaitForEventAsync(new() { ["kinds"] = new[] { "exchange_ended" }, ["scheme"] = "smtp", ["timeout_ms"] = 10000 });
bool hasAnnsMailArrived = await WaitForEventAsync(new() { ["kinds"] = new[] { "store_changed" }, ["store"] = "mail", ["name"] = "ann@example.com", ["timeout_ms"] = 2000 });
if (hasAnnsMailArrived)
{
    Console.WriteLine("ann@example.com has the notice");
    List<DialogueLine> recipientLines = (await DialogueAsync())
        .Where(line => line.Text.StartsWith("RCPT TO"))
        .ToList();
    recipientLines.ForEach(line => Console.WriteLine($"{line.Speaker}: {line.Text}"));
    return 0;
}

Console.WriteLine("nothing for ann@example.com within 2 s");
List<DialogueLine> dialogue = await DialogueAsync();
switch (scenario)
{
    case "astray":
        ReadWhoTheEnvelopeNamed(dialogue);
        break;
    case "landed":
        await PrintMessageCountOfAsync("test@example.com");
        await PrintMessageCountOfAsync("ann@example.com");
        break;
    case "login":
        PrintClientLinesBeforeMailFrom(dialogue);
        break;
    case "stored":
        await PrintTopOfStoredCopyAsync();
        break;
}

return 1;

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

// The app's send: its envelope names the address in its settings.
async Task SendAsTheAppAsync()
{
    CallToolResult sent = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-S", "--crlf", "-u", "app@example.com:apppass", "--mail-from", "app@example.com", "--mail-rcpt", recipient, "-T", "order.eml", "-w", "%{response_code}", smtpUrl + "shop.example.com" },
    });
    string answerText = sent.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    string? replyCode = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString();
    Console.WriteLine($"curl exit {exitCode}, reply {replyCode}");
}

// The agent's reading: who the envelope named, and whom the headers name.
void ReadWhoTheEnvelopeNamed(List<DialogueLine> dialogue)
{
    int mailFromIndex = dialogue.FindIndex(line => line.Speaker == "C" && line.Text.StartsWith("MAIL FROM"));
    dialogue
        .Skip(mailFromIndex)
        .ToList()
        .ForEach(line => Console.WriteLine($"{line.Speaker}: {line.Text}"));

    IEnumerable<string> acceptedRecipients = dialogue
        .Zip(dialogue.Skip(1))
        .Where(pair => IsAcceptedRecipient(pair.First, pair.Second))
        .Select(pair => pair.First.Text["RCPT TO:<".Length..^1]);
    string toHeader = dialogue
        .First(line => line.Speaker == "C" && line.Text.StartsWith("To: "))
        .Text["To: ".Length..];
    Console.WriteLine($"the envelope delivered to {string.Join(", ", acceptedRecipients)}; the To header says {toHeader}");
}

bool IsAcceptedRecipient(DialogueLine command, DialogueLine reply)
{
    bool isRecipientCommand = command.Text.StartsWith("RCPT TO:<");
    bool isAcceptance = reply.Speaker == "S" && reply.Text.StartsWith("250");
    return isRecipientCommand && isAcceptance;
}

async Task PrintMessageCountOfAsync(string owner)
{
    CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = owner,
        ["mailbox"] = "INBOX",
    });
    int messageCount = listed.StructuredContent!.Value.GetProperty("messages").GetArrayLength();
    Console.WriteLine($"{owner} holds {messageCount}");
}

void PrintClientLinesBeforeMailFrom(List<DialogueLine> dialogue)
{
    Console.WriteLine("before MAIL FROM:");
    dialogue
        .TakeWhile(line => !line.Text.StartsWith("MAIL FROM"))
        .Where(line => line.Speaker == "C")
        .ToList()
        .ForEach(line => Console.WriteLine($"C: {line.Text}"));
}

async Task PrintTopOfStoredCopyAsync()
{
    CallToolResult read = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "test@example.com",
        ["mailbox"] = "INBOX",
        ["uid"] = 1,
    });
    Console.WriteLine("stored:");
    string storedText = read.StructuredContent!.Value.GetProperty("text").GetString()!;
    storedText
        .Split("\r\n")
        .Take(3)
        .ToList()
        .ForEach(Console.WriteLine);
}

// wait_for_event answers the event, or {"timed_out":true} when the bound passes.
async Task<bool> WaitForEventAsync(Dictionary<string, object?> query)
{
    query["server_id"] = serverId;
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", query);
    bool hasTimedOut = waited.StructuredContent!.Value.TryGetProperty("timed_out", out _);
    return !hasTimedOut;
}

// The last SMTP exchange from get_exchanges, a line per protocol line: C what the client sent (the
// server received), S what the server sent.
async Task<List<DialogueLine>> DialogueAsync()
{
    CallToolResult got = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["scheme"] = "smtp",
    });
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
