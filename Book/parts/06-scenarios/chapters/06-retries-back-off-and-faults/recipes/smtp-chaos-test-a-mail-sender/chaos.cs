// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent chaos-tests a mail sender: surl-mcp runs the mail server and adds a delay, a dropped
// connection and a temporary error to it; the sender, curl with retries, sends three orders; the
// agent then counts each order's Message-ID in the mailbox to prove each arrived exactly once.
// Run: dotnet run chaos.cs [-- <case>]
//   (no argument)  three faults, three orders, each counted
//   faults         the same, then the fault_applied events the server kept
//   no-retry       the sender without retries meets the temporary error
//   lost-reply     the connection is cut inside the reply that confirms a stored message
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "chaos";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// SMTP for example.com: the shop's mailbox and Ann's.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0" },
    ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", "shop@example.com:shoppass", "--mailbox", "ann@example.com:annpass" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string smtpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string[] retryOptions = ["--retry", "3", "--retry-all-errors", "--retry-delay", "1"];

if (scenario == "no-retry")
{
    await AddFaultAsync("error;scheme=smtp;command=RCPT;reply=451 4.3.0 try later;times=1");
    await SendOrderAsync(1, []);
    await CountOrdersNotStoredOnceAsync(1);
    return 0;
}

if (scenario == "lost-reply")
{
    return await LoseTheConfirmationOfASecondOrderAsync();
}

// The chaos: the next MAIL held 2 seconds, the next DATA's connection dropped, the next RCPT answered 451.
await AddFaultAsync("delay;scheme=smtp;stage=command;command=MAIL;ms=2000;times=1");
await AddFaultAsync("drop;scheme=smtp;stage=command;command=DATA;times=1");
await AddFaultAsync("error;scheme=smtp;command=RCPT;reply=451 4.3.0 try later;times=1");

for (int order = 1; order <= 3; order++)
{
    await SendOrderAsync(order, retryOptions);
}

if (scenario == "faults")
{
    await PrintFaultsAppliedAndRemainingAsync();
    return 0;
}

int wrongOrderCount = await CountOrdersNotStoredOnceAsync(3);
bool didEveryOrderArriveOnce = wrongOrderCount == 0;
Console.WriteLine(didEveryOrderArriveOnce ? "every order arrived exactly once" : $"{wrongOrderCount} order(s) did not arrive exactly once");
return didEveryOrderArriveOnce ? 0 : 1;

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

async Task<int> LoseTheConfirmationOfASecondOrderAsync()
{
    // A clean send first; its record gives the bytes the server sends up to the 354 that asks for the message.
    await SendOrderAsync(1, retryOptions);
    long bytesUpToThe354 = await CountBytesSentUpToThe354Async();

    // Cut the next connection one byte into the reply after the message: stored, but not confirmed.
    await AddFaultAsync($"drop;scheme=smtp;after-bytes={bytesUpToThe354 + 1};times=1", close: "graceful");
    await SendOrderAsync(2, retryOptions);
    int ordersNotStoredOnce = await CountOrdersNotStoredOnceAsync(2);
    return ordersNotStoredOnce == 0 ? 0 : 1;
}

async Task<long> CountBytesSentUpToThe354Async()
{
    CallToolResult recorded = await CallSurlAsync("get_exchanges", new() { ["scheme"] = "smtp" });
    JsonElement firstExchange = recorded.StructuredContent!.Value.GetProperty("exchanges")[0];
    IEnumerable<string> sentData = firstExchange.GetProperty("chunks").EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "sent")
        .Select(chunk => chunk.GetProperty("data").GetString()!);

    long bytesSent = 0;
    foreach (string data in sentData)
    {
        bytesSent += Encoding.UTF8.GetByteCount(data);
        if (data.StartsWith("354"))
        {
            break;
        }
    }

    return bytesSent;
}

async Task PrintFaultsAppliedAndRemainingAsync()
{
    CallToolResult eventsResult = await CallSurlAsync("get_events", new() { ["kinds"] = new[] { "fault_applied" } });
    IEnumerable<string> faultsApplied = eventsResult.StructuredContent!.Value.GetProperty("events").EnumerateArray()
        .Select(applied => $"{applied.GetProperty("rule_id").GetString()} {applied.GetProperty("fault_kind").GetString()}");
    Console.WriteLine($"faults applied: {string.Join(", ", faultsApplied)}");

    CallToolResult faultsResult = await CallSurlAsync("list_faults", new());
    IEnumerable<string> usesRemaining = faultsResult.StructuredContent!.Value.GetProperty("faults").EnumerateArray()
        .Select(rule => $"{rule.GetProperty("fault_id").GetString()} {rule.GetProperty("remaining").GetRawText()}");
    Console.WriteLine($"remaining: {string.Join(", ", usesRemaining)}");
}

// The sender: curl, with or without retries, sending order<n>.eml to Ann.
async Task SendOrderAsync(int order, string[] retries)
{
    string[] sendArguments = [
        "-s", "-S", "--crlf", "-m", "10",
        "-u", "shop@example.com:shoppass",
        "--mail-from", "shop@example.com",
        "--mail-rcpt", "ann@example.com",
        .. retries,
        "-T", $"order{order}.eml",
        "-w", "%{response_code} %{num_retries}",
        smtpUrl + "shop.example.com"];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = sendArguments });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement curlRun = answer.RootElement;
    string[] replyAndRetries = curlRun.GetProperty("standardOutput").GetProperty("content").GetString()!.Split(' ');
    Console.WriteLine($"order {order}: curl exit {curlRun.GetProperty("exitCode").GetInt32()}, reply {replyAndRetries[0]}, retries {replyAndRetries[1]}");
}

// The proof: how many messages in Ann's INBOX carry each order's Message-ID. Answers how many orders were not there exactly once.
async Task<int> CountOrdersNotStoredOnceAsync(int orderCount)
{
    List<string> storedMessageIds = await ReadStoredMessageIdsAsync();
    int ordersNotStoredOnce = 0;
    for (int order = 1; order <= orderCount; order++)
    {
        string messageId = $"<order-{order}@shop.example.com>";
        int copies = storedMessageIds.Count(storedId => storedId == messageId);
        Console.WriteLine($"{messageId} stored {copies} time(s)");
        if (copies != 1)
        {
            ordersNotStoredOnce++;
        }
    }

    return ordersNotStoredOnce;
}

async Task<List<string>> ReadStoredMessageIdsAsync()
{
    CallToolResult listed = await CallSurlAsync("list_messages", new() { ["owner"] = "ann@example.com", ["mailbox"] = "INBOX" });
    JsonElement messages = listed.StructuredContent!.Value.GetProperty("messages");
    var storedMessageIds = new List<string>();
    foreach (JsonElement message in messages.EnumerateArray())
    {
        CallToolResult read = await CallSurlAsync("read_message", new()
        {
            ["owner"] = "ann@example.com",
            ["mailbox"] = "INBOX",
            ["uid"] = message.GetProperty("uid").GetInt64(),
        });
        string text = read.StructuredContent!.Value.GetProperty("text").GetString()!;
        Match messageIdHeader = Regex.Match(text, @"^Message-ID: (\S+)", RegexOptions.Multiline | RegexOptions.IgnoreCase);
        storedMessageIds.Add(messageIdHeader.Groups[1].Value);
    }

    return storedMessageIds;
}

async Task AddFaultAsync(string fault, string? close = null)
{
    var arguments = new Dictionary<string, object?> { ["fault"] = fault };
    if (close is not null)
    {
        arguments["close"] = close;
    }

    await CallSurlAsync("add_fault", arguments);
}

async Task<CallToolResult> CallSurlAsync(string tool, Dictionary<string, object?> arguments)
{
    arguments["server_id"] = serverId;
    return await surl.CallToolAsync(tool, arguments);
}
