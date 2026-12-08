// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests that a sender retries a temporary refusal: surl-mcp runs the mail server and adds a
// fault rule on RCPT, curl-mcp's curl tool sends as the app would, retried by the agent on a 4xx,
// and surl-mcp's tools show what the server applied and stored.
// Run: dotnet run retry-send.cs -- <case>
//   temporary   the first RCPT is answered 451; the sender retries 4xx refusals (the default)
//   no-retry    the same rule; the sender gives up on the first refusal
//   permanent   every RCPT is answered 550
//   bad-reply   a rule whose reply is not an SMTP error
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "temporary";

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

// The fault rule, added to the running server: one surl --fault item.
CallToolResult added = await surl.CallToolAsync("add_fault", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["fault"] = FaultRuleFor(scenario),
});
if (added.IsError is true)
{
    Console.WriteLine($"add_fault refused: {added.Content.OfType<TextContentBlock>().Single().Text}");
    return 1;
}

Console.WriteLine($"add_fault: {added.StructuredContent!.Value.GetProperty("fault_id")}");

int allowedTries = scenario == "no-retry" ? 1 : 3;
await SendWithRetriesAsync(allowedTries);

await PrintFaultRuleAsync();
await PrintFaultsAppliedAsync();
int storedMessageCount = await CountAnnsMessagesAsync();
Console.WriteLine($"list_mailboxes: {storedMessageCount} message(s) for ann");
return storedMessageCount == 1 ? 0 : 1;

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

string FaultRuleFor(string scenarioName)
{
    return scenarioName switch
    {
        "permanent" => "error;scheme=smtp;command=RCPT;reply=550 5.1.1 mailbox unavailable",
        "bad-reply" => "error;scheme=smtp;command=RCPT;reply=250 OK",
        _ => "error;scheme=smtp;command=RCPT;reply=451 4.3.0 try later;times=1",
    };
}

// The sender: the curl tool sends order.eml; a 4xx refusal is tried again after a second, at most three tries.
async Task SendWithRetriesAsync(int maximumTries)
{
    for (int attempt = 1; attempt <= maximumTries; attempt++)
    {
        JsonElement sent = await CurlAsync("--crlf", "-u", "app@example.com:apppass", "--mail-from", "app@example.com",
            "--mail-rcpt", "ann@example.com", "-T", "order.eml", "-w", "%{response_code}", smtpUrl + "example.com");
        int exitCode = sent.GetProperty("exitCode").GetInt32();
        string replyCode = sent.GetProperty("standardOutput").GetProperty("content").GetString()!;
        Console.WriteLine($"try {attempt}: curl exit {exitCode}, reply {replyCode}");

        bool wasSent = exitCode == 0;
        bool isTemporaryRefusal = replyCode.StartsWith('4');
        if (wasSent || !isTemporaryRefusal)
        {
            return;
        }

        await Task.Delay(TimeSpan.FromSeconds(1));
    }
}

// What the server applied and stored, read without a client.
async Task PrintFaultRuleAsync()
{
    CallToolResult faults = await surl.CallToolAsync("list_faults", new Dictionary<string, object?> { ["server_id"] = serverId });
    JsonElement rule = faults.StructuredContent!.Value.GetProperty("faults")[0];
    Console.WriteLine($"list_faults: {rule.GetProperty("fault_id")} remaining {rule.GetProperty("remaining").GetRawText()}");
}

async Task PrintFaultsAppliedAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
    });
    int appliedCount = events.StructuredContent!.Value.GetProperty("events").GetArrayLength();
    Console.WriteLine($"get_events: {appliedCount} fault_applied");
}

async Task<int> CountAnnsMessagesAsync()
{
    CallToolResult mailboxes = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "ann@example.com",
    });
    JsonElement inbox = mailboxes.StructuredContent!.Value.GetProperty("mailboxes")[0];
    return inbox.GetProperty("message_count").GetInt32();
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s keeps the progress meter out.
async Task<JsonElement> CurlAsync(params string[] arguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = arguments.Prepend("-s").ToArray() });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
