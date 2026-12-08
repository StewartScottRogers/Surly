// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent loses an SMTP server's final reply on purpose: surl-mcp runs the mail server and cuts the
// next connection one byte into the reply after the message; curl-mcp's curl tool is the sender, with
// a retry; the agent then counts the copies of the order's Message-ID and the deliveries behind them.
// Run: dotnet run lost-reply.cs [-- <case>]
//   (no argument)  the sender with one retry
//   tries          the same, then what the server sent from its 354 on in each exchange
//   no-retry       the sender without a retry
//   cut-before     the cut one byte sooner, at the end of the 354
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "retry";
const string OrderMessageId = "<order-1042@shop.example.com>";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// SMTP for the shop to send, IMAP to search Ann's mailbox, one mail store.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0", "imap://127.0.0.1:0" },
    ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", "shop@example.com:shoppass", "--mailbox", "ann@example.com:annpass" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string smtpUrl = boundUrls[0].GetString()!;
string imapUrl = boundUrls[1].GetString()!;

// The fault: cut the next SMTP connection cleanly once the server has sent 320 bytes, one past its 354.
int cutAfterBytes = scenario == "cut-before" ? 319 : 320;
string dropRule = $"drop;scheme=smtp;after-bytes={cutAfterBytes};times=1";
CallToolResult added = await CallSurlAsync("add_fault", new() { ["fault"] = dropRule, ["close"] = "graceful" });
Console.WriteLine($"add_fault: {added.StructuredContent!.Value.GetProperty("fault_id").GetString()}");

// The sender: curl with one retry on any error, or none.
string[] retryOptions = scenario == "no-retry" ? [] : ["--retry", "1", "--retry-all-errors", "--retry-delay", "1"];
JsonElement sendRun = await RunCurlAsync([
    "-s", "-S", "--crlf", "-m", "10",
    "-u", "shop@example.com:shoppass",
    "--mail-from", "shop@example.com",
    "--mail-rcpt", "ann@example.com",
    .. retryOptions,
    "-T", "order.eml",
    "-w", "%{response_code} %{num_retries}",
    smtpUrl + "shop.example.com"]);
string[] replyAndRetries = StandardOutputOf(sendRun).Split(' ');
Console.WriteLine($"curl exit {sendRun.GetProperty("exitCode").GetInt32()}, reply {replyAndRetries[0]}, retries {replyAndRetries[1]}");

// The count: the UIDs whose Message-ID header is the order's, by an IMAP search through the curl tool.
JsonElement searchRun = await RunCurlAsync([
    "-s", "-S",
    "-u", "ann@example.com:annpass",
    "-X", $"UID SEARCH HEADER Message-ID {OrderMessageId}",
    imapUrl + "INBOX"]);
string searchReply = StandardOutputOf(searchRun).Trim();
string[] matchingUids = searchReply["* SEARCH".Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
Console.WriteLine($"{OrderMessageId}: UIDs {string.Join(" ", matchingUids)}");

// The deliveries behind them, from the server's events, and the exchange each came from.
JsonElement storeEvents = await GetEventsAsync(new() { ["kinds"] = new[] { "store_changed" }, ["store"] = "mail" });
List<string> deliveringExchangeIds = storeEvents.EnumerateArray()
    .Where(storeEvent => storeEvent.GetProperty("change").GetString() == "delivered")
    .Select(storeEvent => storeEvent.GetProperty("exchange_id").GetRawText())
    .ToList();
int distinctExchangeCount = deliveringExchangeIds.Distinct().Count();
Console.WriteLine($"deliveries: {deliveringExchangeIds.Count}, from {distinctExchangeCount} exchange(s)");

bool wasStoredOnce = matchingUids.Length == 1;
Console.WriteLine(wasStoredOnce ? "PASS" : $"FAIL: the order was stored {matchingUids.Length} times");

if (scenario == "tries")
{
    await WaitForBothExchangesToEndAsync();
    await PrintWhatEachExchangeSentAfterThe354Async();
}

return wasStoredOnce ? 0 : 1;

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

// Both exchanges must have ended before their records are read; wait with a bound.
async Task WaitForBothExchangesToEndAsync()
{
    for (int poll = 0; poll < 100; poll++)
    {
        JsonElement endedEvents = await GetEventsAsync(new() { ["kinds"] = new[] { "exchange_ended" }, ["scheme"] = "smtp" });
        if (endedEvents.GetArrayLength() >= 2)
        {
            return;
        }

        await Task.Delay(100);
    }
}

async Task PrintWhatEachExchangeSentAfterThe354Async()
{
    CallToolResult recorded = await CallSurlAsync("get_exchanges", new() { ["scheme"] = "smtp" });
    JsonElement exchanges = recorded.StructuredContent!.Value.GetProperty("exchanges");
    foreach (JsonElement exchange in exchanges.EnumerateArray())
    {
        PrintSentAfterThe354(exchange);
    }
}

// For one SMTP exchange: the bytes the server had sent by the end of its 354, and what it sent after.
static void PrintSentAfterThe354(JsonElement exchange)
{
    IEnumerable<string> sentData = exchange.GetProperty("chunks").EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "sent")
        .Select(chunk => chunk.GetProperty("data").GetString()!);

    long bytesSent = 0;
    long bytesSentByThe354 = -1;
    var repliesAfterThe354 = new List<string>();
    foreach (string data in sentData)
    {
        bytesSent += Encoding.UTF8.GetByteCount(data);
        bool hasThe354BeenSent = bytesSentByThe354 >= 0;
        if (hasThe354BeenSent)
        {
            repliesAfterThe354.Add(data.TrimEnd('\r', '\n'));
            continue;
        }

        if (data.StartsWith("354 "))
        {
            bytesSentByThe354 = bytesSent;
        }
    }

    string exchangeId = exchange.GetProperty("exchange_id").GetRawText();
    Console.WriteLine($"exchange {exchangeId}: {bytesSentByThe354} bytes to the end of the 354, then {string.Join(" | ", repliesAfterThe354)}");
}

// The curl tool: curl's own arguments; it answers exitCode, standardOutput and standardError as JSON.
async Task<JsonElement> RunCurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answer = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answer).RootElement.Clone();
}

static string StandardOutputOf(JsonElement curlRun) =>
    curlRun.GetProperty("standardOutput").GetProperty("content").GetString()!;

async Task<JsonElement> GetEventsAsync(Dictionary<string, object?> query)
{
    CallToolResult result = await CallSurlAsync("get_events", query);
    return result.StructuredContent!.Value.GetProperty("events");
}

async Task<CallToolResult> CallSurlAsync(string tool, Dictionary<string, object?> arguments)
{
    arguments["server_id"] = serverId;
    return await surl.CallToolAsync(tool, arguments);
}
