// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent sends one notice to several people: surl-mcp runs a mail server, curl-mcp's curl tool sends
// one message with a --mail-rcpt for each person, and surl-mcp's events and message tools show what
// each mailbox got.
// Run: dotnet run send-notice.cs -- <case>
//   three         one message to Ann, Bob and Cy (the default)
//   header        the To field of Bob's copy
//   exchange      the RCPT and DATA commands the server saw
//   refused       Dee and Carol, who is outside the domain
//   refused-none  the same, and what Dee holds afterwards
//   allowfails    Fay and Carol, with --mail-rcpt-allowfails
//   unknown       Gus and an address in the domain that is no mailbox
//   twice         Hal twice and Ivy once
//   quiet         Gus and no mailbox: the reply to the second, and that no further delivery follows
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string caseName = args.Length > 0 ? args[0] : "three";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// SMTP for example.com: the app's mailbox and one for each person who might be named.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0" },
    ["arguments"] = CreateServerArguments(),
});
JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string smtpUrl = server.GetProperty("bound_urls")[0].GetString()!;

RecipientPlan plan = ChooseRecipients(caseName);
await SendNoticeAsync();

// Each delivery is a store_changed event. The program does not assume the mail has arrived: it waits for
// the last recipient's event, with a bound.
long lastEventSequence = 0;
if (plan.LastToBeFilled is not null)
{
    DeliveryWait wait = await WaitForDeliveryToAsync(plan.LastToBeFilled);
    if (wait.HasTimedOut)
    {
        Console.WriteLine($"no delivery to {plan.LastToBeFilled} within 10 s");
        return 1;
    }

    lastEventSequence = wait.LastSequence;
    Console.WriteLine($"delivered: {string.Join(", ", wait.Mailboxes.Order())}");
}

// The test: what each mailbox holds, read with surl-mcp's message tools.
switch (caseName)
{
    case "header":
        Console.WriteLine(await ReadToFieldAsync("bob@example.com"));
        break;
    case "exchange":
        await ReportCommandsSentAsync();
        break;
    case "quiet":
        await ReportNobodyAndSilenceAsync(lastEventSequence);
        break;
    case "refused":
        break;
    case "refused-none":
        await ReportWhatEachHoldsAsync(["dee@example.com"]);
        break;
    case "allowfails" or "unknown":
        await ReportWhatEachHoldsAsync([plan.Recipients[0]]);
        break;
    case "twice":
        await ReportWhatEachHoldsAsync(["hal@example.com", "ivy@example.com"]);
        break;
    default:
        await ReportWhatEachHoldsAsync(plan.Recipients);
        break;
}

return 0;

static async Task<McpClient> StartHostAsync(string command, string rootVariable, string root)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = root },
    });
    return await McpClient.CreateAsync(transport);
}

static List<string> CreateServerArguments()
{
    var serverArguments = new List<string> { "--mail-domain", "example.com" };
    string[] people = ["app", "ann", "bob", "cy", "dee", "fay", "gus", "hal", "ivy"];
    foreach (string name in people)
    {
        serverArguments.AddRange(["--mailbox", $"{name}@example.com:{name}pass"]);
    }

    return serverArguments;
}

// Who the app names, and which mailbox is the last one to be filled (none, when the send is refused).
static RecipientPlan ChooseRecipients(string caseName) => caseName switch
{
    "refused" or "refused-none" => new(["dee@example.com", "carol@elsewhere.org"], LastToBeFilled: null, ShouldAllowRefusedRecipients: false),
    "allowfails" => new(["fay@example.com", "carol@elsewhere.org"], "fay@example.com", ShouldAllowRefusedRecipients: true),
    "unknown" or "quiet" => new(["gus@example.com", "nobody@example.com"], "gus@example.com", ShouldAllowRefusedRecipients: false),
    "twice" => new(["hal@example.com", "hal@example.com", "ivy@example.com"], "ivy@example.com", ShouldAllowRefusedRecipients: false),
    _ => new(["ann@example.com", "bob@example.com", "cy@example.com"], "cy@example.com", ShouldAllowRefusedRecipients: false),
};

// The app's one send: -s keeps the progress meter out of the answer, -S keeps the error line in.
async Task SendNoticeAsync()
{
    string[] recipientArguments = plan.Recipients
        .SelectMany(recipient => new[] { "--mail-rcpt", recipient })
        .ToArray();
    string[] allowFailsArgument = plan.ShouldAllowRefusedRecipients ? ["--mail-rcpt-allowfails"] : [];
    JsonElement sent = await RunCurlAsync(
        ["-s", "-S", "--crlf", "-u", "app@example.com:apppass", "--mail-from", "app@example.com",
         .. recipientArguments, .. allowFailsArgument, "-T", "notice.eml", smtpUrl + "example.com"]);

    int exitCode = sent.GetProperty("exitCode").GetInt32();
    string errorLine = sent.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    if (exitCode == 0)
    {
        Console.WriteLine("curl exit 0");
        return;
    }

    Console.WriteLine($"curl exit {exitCode}: {errorLine}");
}

// Ask for the next delivery after the last one seen, until the last recipient's has come.
async Task<DeliveryWait> WaitForDeliveryToAsync(string lastOwner)
{
    var deliveredMailboxes = new List<string>();
    long sequenceSeen = 0;
    while (!deliveredMailboxes.Any(mailboxName => mailboxName.StartsWith(lastOwner + "/")))
    {
        CallToolResult waited = await WaitForDeliveryAfterAsync(sequenceSeen, timeoutMilliseconds: 10000);
        JsonElement answer = waited.StructuredContent!.Value;
        if (answer.TryGetProperty("timed_out", out _))
        {
            return new DeliveryWait(deliveredMailboxes, sequenceSeen, HasTimedOut: true);
        }

        JsonElement delivery = answer.GetProperty("event");
        sequenceSeen = delivery.GetProperty("sequence").GetInt64();
        deliveredMailboxes.Add(delivery.GetProperty("name").GetString()!);
    }

    return new DeliveryWait(deliveredMailboxes, sequenceSeen, HasTimedOut: false);
}

Task<CallToolResult> WaitForDeliveryAfterAsync(long sequenceSeen, int timeoutMilliseconds)
{
    return surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["after_sequence"] = sequenceSeen,
        ["timeout_ms"] = timeoutMilliseconds,
    }).AsTask();
}

async Task<string> ReadToFieldAsync(string owner)
{
    CallToolResult read = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = owner,
        ["mailbox"] = "INBOX",
        ["uid"] = 1,
    });
    string text = read.StructuredContent!.Value.GetProperty("text").GetString()!;
    return text
        .Split("\r\n")
        .First(line => line.StartsWith("To: "));
}

// The SMTP conversation, byte for byte: what the client sent is the chunks that were received.
async Task ReportCommandsSentAsync()
{
    string clientSide = await ReadConversationAsync("received");
    Console.WriteLine($"RCPT TO commands: {Regex.Matches(clientSide, "RCPT TO:<").Count}");
    Console.WriteLine($"DATA commands: {Regex.Matches(clientSide, "(?m)^DATA\r?$").Count}");
}

async Task ReportNobodyAndSilenceAsync(long lastEventSequence)
{
    // The line after nobody's RCPT in the whole conversation is the server's reply to it.
    string conversation = await ReadConversationAsync("received", "sent");
    Match reply = Regex.Match(conversation, "RCPT TO:<nobody@example.com>\r\n([^\r]*)");
    Console.WriteLine($"reply to nobody: {reply.Groups[1].Value}");

    // Nothing after Gus's delivery: the wait ends at its bound, and that is an answer, not a tool error.
    CallToolResult nextDelivery = await WaitForDeliveryAfterAsync(lastEventSequence, timeoutMilliseconds: 2000);
    bool hasTimedOut = nextDelivery.StructuredContent!.Value.TryGetProperty("timed_out", out _);
    bool isToolError = nextDelivery.IsError == true;
    string outcome = hasTimedOut ? "timed out" : "an event";
    string toolError = isToolError ? "yes" : "no";
    Console.WriteLine($"next delivery: {outcome}, tool error: {toolError}");
}

async Task ReportWhatEachHoldsAsync(IEnumerable<string> owners)
{
    foreach (string owner in owners)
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
}

// The curl tool runs curl's own arguments and answers in text that is JSON.
async Task<JsonElement> RunCurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}

// The chunks of the SMTP exchange in the given directions, joined. The record of an exchange can trail
// curl by a moment, so wait for the server to end it first, with a bound.
async Task<string> ReadConversationAsync(params string[] directions)
{
    await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 10000,
    });
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["scheme"] = "smtp",
    });
    IEnumerable<string?> chunkData = recorded.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Where(chunk => directions.Contains(chunk.GetProperty("direction").GetString()))
        .Select(chunk => chunk.GetProperty("data").GetString());
    return string.Concat(chunkData);
}

record RecipientPlan(string[] Recipients, string? LastToBeFilled, bool ShouldAllowRefusedRecipients);

record DeliveryWait(List<string> Mailboxes, long LastSequence, bool HasTimedOut);
