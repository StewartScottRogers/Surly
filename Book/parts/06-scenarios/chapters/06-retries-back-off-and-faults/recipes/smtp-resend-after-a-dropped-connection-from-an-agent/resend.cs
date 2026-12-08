// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests that a sender connects again after a dropped connection and that one copy of the mail
// arrives: surl-mcp runs the mail server and adds a drop rule, curl-mcp's curl tool sends as the app
// would, tried again by the agent on an error, and surl-mcp's tools show what the server stored.
// Run: dotnet run resend.cs -- <case>
//   greeting   the first connection is dropped before the greeting; the sender tries once more
//   events     the same, and the events and exchanges the server kept
//   twice      the first two connections are dropped: a send with no retry, then one with one retry
//   data       the first DATA command drops the connection, before the message is accepted
//   quit       the first QUIT drops the connection, after the message was accepted
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "greeting";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// SMTP on a free port for example.com, a mailbox for the app and one for ann.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0" },
    ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", "app@example.com:apppass", "--mailbox", "ann@example.com:annpass" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string smtpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// The drop rule, added to the running server: one surl --fault item.
string dropRule = scenario switch
{
    "twice" => "drop;scheme=smtp;times=2",
    "data" => "drop;scheme=smtp;stage=command;command=DATA;times=1",
    "quit" => "drop;scheme=smtp;stage=command;command=QUIT;times=1",
    _ => "drop;scheme=smtp;times=1",
};
CallToolResult added = await CallSurlAsync("add_fault", new() { ["fault"] = dropRule });
Console.WriteLine($"add_fault: {added.StructuredContent!.Value.GetProperty("fault_id")}");

// The sequence number of the last delivery event seen, so each wait is for the next one.
long lastDeliverySequence = 0;

bool wasDelivered = scenario == "twice"
    ? await SendOnceWithoutRetryThenWithOneAsync()
    : await SendAsync("send", 1);
if (!wasDelivered)
{
    Console.WriteLine("no delivery within 10 s");
    return 1;
}

// The test: what the store holds and what the server kept, read without a client.
Console.WriteLine($"list_mailboxes: ann@example.com holds {await CountMessagesAnnHoldsAsync()}");
if (scenario == "events")
{
    await PrintEventsAndExchangesAsync();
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

async Task<bool> SendOnceWithoutRetryThenWithOneAsync()
{
    await SendAsync("first send", 0);
    Console.WriteLine($"list_mailboxes: ann@example.com holds {await CountMessagesAnnHoldsAsync()}");
    return await SendAsync("second send", 1);
}

// The app's sender: up to 1 + retries tries, the next one after any error, one second later.
async Task<bool> SendAsync(string label, int retries)
{
    for (int attempt = 1; attempt <= 1 + retries; attempt++)
    {
        int exitCode = await TrySendAsync(label, attempt);
        if (exitCode == 0)
        {
            return await WaitForDeliveryAsync();
        }

        await Task.Delay(TimeSpan.FromSeconds(1));
    }

    return true;
}

async Task<int> TrySendAsync(string label, int attempt)
{
    JsonElement curlRun = await RunCurlAsync(
        "--crlf",
        "-u", "app@example.com:apppass",
        "--mail-from", "app@example.com",
        "--mail-rcpt", "ann@example.com",
        "-T", "order.eml",
        "-w", "%{response_code}",
        smtpUrl + "example.com");
    int exitCode = curlRun.GetProperty("exitCode").GetInt32();
    string reply = curlRun.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"{label}, try {attempt}: curl exit {exitCode}, reply {reply}");
    return exitCode;
}

// Delivery is asynchronous: an accepted send is a delivery event, and the wait for it has a bound.
async Task<bool> WaitForDeliveryAsync()
{
    CallToolResult waited = await CallSurlAsync("wait_for_event", new()
    {
        ["kinds"] = new[] { "store_changed" },
        ["after_sequence"] = lastDeliverySequence,
        ["timeout_ms"] = 10000,
    });
    JsonElement answer = waited.StructuredContent!.Value;
    bool hasTimedOut = answer.TryGetProperty("timed_out", out _);
    if (hasTimedOut)
    {
        return false;
    }

    lastDeliverySequence = answer.GetProperty("event").GetProperty("sequence").GetInt64();
    return true;
}

async Task PrintEventsAndExchangesAsync()
{
    CallToolResult applied = await CallSurlAsync("get_events", new() { ["kinds"] = new[] { "fault_applied" } });
    JsonElement faultEvents = applied.StructuredContent!.Value.GetProperty("events");
    JsonElement firstFault = faultEvents[0];
    Console.WriteLine($"get_events: {faultEvents.GetArrayLength()} fault_applied, {firstFault.GetProperty("fault_kind")} by {firstFault.GetProperty("rule_id")}");

    CallToolResult stored = await CallSurlAsync("get_events", new() { ["kinds"] = new[] { "store_changed" } });
    Console.WriteLine($"get_events: {stored.StructuredContent!.Value.GetProperty("events").GetArrayLength()} store_changed");

    CallToolResult recorded = await CallSurlAsync("get_exchanges", new() { ["scheme"] = "smtp" });
    Console.WriteLine($"get_exchanges: {recorded.StructuredContent!.Value.GetProperty("exchanges").GetArrayLength()} smtp connections");
}

// How many messages ann's INBOX holds, read from the store.
async Task<int> CountMessagesAnnHoldsAsync()
{
    CallToolResult listed = await CallSurlAsync("list_mailboxes", new() { ["owner"] = "ann@example.com" });
    JsonElement inbox = listed.StructuredContent!.Value.GetProperty("mailboxes")[0];
    return inbox.GetProperty("message_count").GetInt32();
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s keeps the progress meter out.
async Task<JsonElement> RunCurlAsync(params string[] curlArguments)
{
    string[] quietArguments = curlArguments.Prepend("-s").ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answer = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answer).RootElement.Clone();
}

async Task<CallToolResult> CallSurlAsync(string tool, Dictionary<string, object?> arguments)
{
    arguments["server_id"] = serverId;
    return await surl.CallToolAsync(tool, arguments);
}
