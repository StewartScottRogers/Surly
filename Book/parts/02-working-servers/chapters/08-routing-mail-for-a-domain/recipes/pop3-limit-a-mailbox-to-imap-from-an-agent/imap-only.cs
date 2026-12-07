// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent finds out that a mailbox is IMAP-only: it tries POP3 through curl-mcp's curl tool, reads the
// refusal and what surl-mcp recorded, then switches to IMAP with the same login.
// Run: dotnet run imap-only.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string AnnLogin = "ann@example.com:annpass";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement server = await StartMailServerAsync(surl);
string serverId = server.GetProperty("server_id").GetString()!;
string smtpUrl = server.GetProperty("bound_urls")[0].GetString()!;
string imapUrl = server.GetProperty("bound_urls")[1].GetString()!;
string pop3Url = server.GetProperty("bound_urls")[2].GetString()!;
long lastSequence = 0;

// The shop's mail to ann over SMTP; the agent waits, at most ten seconds, for its delivery.
await RunCurlAsync(curl, "-u", "shop@example.com:shoppass", "--mail-from", "shop@example.com", "--mail-rcpt", "ann@example.com", "-T", "order.eml", smtpUrl + "shop.example.com");
await WaitForDeliveryAsync(surl, serverId, "ann@example.com");

// The agent's first try is POP3; refused, it switches to IMAP with the same login.
string pop3Attempt = await ListOverPop3Async(AnnLogin);
Console.WriteLine($"ann over POP3: {pop3Attempt}");
bool wasLoginDenied = pop3Attempt.StartsWith("exitCode 67");
if (wasLoginDenied)
{
    JsonElement imapSearch = await RunCurlAsync(curl, "-u", AnnLogin, imapUrl + "INBOX?ALL");
    Console.WriteLine($"switched to IMAP: {StandardOutputOf(imapSearch)}");
}

Console.WriteLine($"nobody over POP3: {await ListOverPop3Async("nobody@example.com:annpass")}");
Console.WriteLine($"bob, wrong password, over POP3: {await ListOverPop3Async("bob@example.com:wrong")}");
JsonElement subject = await RunCurlAsync(curl, "-u", AnnLogin, imapUrl + "INBOX;UID=1;SECTION=HEADER.FIELDS%20(SUBJECT)");
Console.WriteLine($"ann over IMAP: {StandardOutputOf(subject)}");

// What the server judged: every POP3 login, alike.
foreach (JsonElement judged in await GetPop3LoginJudgementsAsync(surl, serverId))
{
    string mechanism = judged.GetProperty("mechanism").GetString()!;
    string account = judged.GetProperty("account").GetString()!;
    Console.WriteLine($"judged: {mechanism} {account} is_accepted {judged.GetProperty("is_accepted").GetRawText()}");
}

// What the server said at start about each mailbox's logins.
string annLogLine = server.GetProperty("log_lines")
    .EnumerateArray()
    .Select(line => line.GetString()!)
    .Single(line => line.StartsWith("* Mailbox ann@example.com:"));
Console.WriteLine($"log: {annLogLine}");
return 0;

// A POP3 listing through the curl tool with -v; then a bounded wait until surl has ended the exchange.
async Task<string> ListOverPop3Async(string login)
{
    JsonElement answer = await RunCurlAsync(curl, "-v", "-u", login, pop3Url);
    lastSequence = await WaitUntilPop3ExchangeEndedAsync(surl, serverId, lastSequence);

    string[] verboseLines = StandardErrorOf(answer)
        .Split('\n')
        .Select(line => line.Trim())
        .ToArray();
    string serverRefusal = verboseLines.FirstOrDefault(line => line.Contains("-ERR")) ?? "";
    string curlError = verboseLines.FirstOrDefault(line => line.StartsWith("curl:")) ?? "";
    return $"exitCode {answer.GetProperty("exitCode")}, {curlError}, {serverRefusal}";
}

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

// SMTP, IMAP and POP3 on free ports over one mail store; ann logs in over IMAP alone, bob everywhere.
static async Task<JsonElement> StartMailServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "smtp://127.0.0.1:0", "imap://127.0.0.1:0", "pop3://127.0.0.1:0" },
        ["arguments"] = new[]
        {
            "-v",
            "--mail-domain", "example.com",
            "--mailbox", "ann@example.com:annpass;protocols=imap",
            "--mailbox", "bob@example.com:bobpass",
            "--mailbox", "shop@example.com:shoppass",
        },
    });
    return started.StructuredContent!.Value;
}

static async Task WaitForDeliveryAsync(McpClient surl, string serverId, string mailbox)
{
    await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["name"] = mailbox,
        ["timeout_ms"] = 10000,
    });
}

static async Task<long> WaitUntilPop3ExchangeEndedAsync(McpClient surl, string serverId, long afterSequence)
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["scheme"] = "pop3",
        ["after_sequence"] = afterSequence,
        ["timeout_ms"] = 10000,
    });
    JsonElement endedEvent = waited.StructuredContent!.Value.GetProperty("event");
    return endedEvent.GetProperty("sequence").GetInt64();
}

static async Task<JsonElement[]> GetPop3LoginJudgementsAsync(McpClient surl, string serverId)
{
    CallToolResult judged = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
        ["scheme"] = "pop3",
    });
    return judged.StructuredContent!.Value.GetProperty("events").EnumerateArray().ToArray();
}

static string StandardOutputOf(JsonElement answer)
{
    return answer.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
}

static string StandardErrorOf(JsonElement answer)
{
    return answer.GetProperty("standardError").GetProperty("content").GetString()!;
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s -S keeps only errors.
static async Task<JsonElement> RunCurlAsync(McpClient curl, params string[] curlArguments)
{
    string[] quietArguments = ["-s", "-S", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
