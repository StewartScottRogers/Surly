// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent keeps a test mailbox off SMTP: surl-mcp runs the server with the mailbox restricted by
// protocols=imap, curl-mcp's curl tool is the client on each protocol, and surl-mcp's events show
// what the server judged.
// Run: dotnet run keep-off-smtp.cs [-- <case>]
//   (no argument)  the viewer on IMAP, SMTP and POP3; app, with no restriction, on all three
//   wrong          the viewer's IMAP login with a wrong password
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string caseName = args.Length > 0 ? args[0] : "all";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// IMAP, SMTP and POP3 over one mail store; viewer is kept to IMAP, app has no protocols= list.
string[] surlArguments =
[
    "--mail-domain", "example.com",
    "--mailbox", "viewer@example.com:viewpass;protocols=imap",
    "--mailbox", "app@example.com:apppass",
];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "imap://127.0.0.1:0", "smtp://127.0.0.1:0", "pop3://127.0.0.1:0" },
    ["arguments"] = surlArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string imapUrl = boundUrls[0].GetString()!;
string smtpUrl = boundUrls[1].GetString()!;
string pop3Url = boundUrls[2].GetString()!;

if (caseName == "wrong")
{
    Console.WriteLine($"viewer, wrong password, IMAP: curl exit {await RunCurlForExitCodeAsync("-u", "viewer@example.com:wrong", imapUrl)}");
    return 0;
}

await SendTheViewerOneMessageAsync();
await ShowWhereTheViewerMayLogInAsync();
await ShowTheSmtpRefusalsAsync();
await ShowTheAppOnImapAndPop3Async();
await ShowWhatTheServerJudgedAsync();
return 0;

// app sends the viewer one message, then the agent waits up to ten seconds for the delivery event.
async Task SendTheViewerOneMessageAsync()
{
    int sendExitCode = await RunCurlForExitCodeAsync(SmtpSendArguments("app@example.com:apppass", "app@example.com", "viewer@example.com"));
    Console.WriteLine($"app sent over SMTP: curl exit {sendExitCode}");

    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["timeout_ms"] = 10000,
    });
    JsonElement waitAnswer = waited.StructuredContent!.Value;
    bool hasArrived = waitAnswer.TryGetProperty("event", out JsonElement delivery);
    string deliveredMessage = hasArrived ? delivery.GetProperty("name").GetString()! : "no delivery event within 10 s";
    Console.WriteLine($"delivered: {deliveredMessage}");
}

// The viewer on each protocol, with the right password; the IMAP body is printed.
async Task ShowWhereTheViewerMayLogInAsync()
{
    JsonElement read = await RunCurlAsync("-u", "viewer@example.com:viewpass", imapUrl + "INBOX;UID=1;SECTION=TEXT");
    string messageBody = read.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
    Console.WriteLine($"viewer over IMAP: curl exit {read.GetProperty("exitCode")}, {messageBody}");

    int smtpExitCode = await RunCurlForExitCodeAsync(SmtpSendArguments("viewer@example.com:viewpass", "viewer@example.com", "app@example.com"));
    Console.WriteLine($"viewer over SMTP: curl exit {smtpExitCode}");
    Console.WriteLine($"viewer over POP3: curl exit {await RunCurlForExitCodeAsync("-u", "viewer@example.com:viewpass", pop3Url)}");
}

// A wrong password for app, an account that may use SMTP, and the reply every SMTP refusal got on the wire.
async Task ShowTheSmtpRefusalsAsync()
{
    int wrongPasswordExitCode = await RunCurlForExitCodeAsync(SmtpSendArguments("app@example.com:wrong", "app@example.com", "viewer@example.com"));
    Console.WriteLine($"app, wrong password, over SMTP: curl exit {wrongPasswordExitCode}");
    await WaitForEveryExchangeToEndAsync();

    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId, ["scheme"] = "smtp" });
    string[] refusals = recorded.StructuredContent!.Value.GetProperty("exchanges").EnumerateArray()
        .Select(SentByServer)
        .Select(FindRefusalLine)
        .Where(line => line != "")
        .ToArray();
    string theOneRefusal = refusals.Distinct().Single();
    Console.WriteLine($"SMTP refusals on the wire: {refusals.Length}, all \"{theOneRefusal}\"");
}

// app on IMAP and POP3.
async Task ShowTheAppOnImapAndPop3Async()
{
    Console.WriteLine($"app over IMAP: curl exit {await RunCurlForExitCodeAsync("-u", "app@example.com:apppass", imapUrl)}");
    Console.WriteLine($"app over POP3: curl exit {await RunCurlForExitCodeAsync("-u", "app@example.com:apppass", pop3Url)}");
}

// The server's side: how it judged each of the viewer's logins, and what its mailbox holds.
async Task ShowWhatTheServerJudgedAsync()
{
    CallToolResult judged = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    IEnumerable<JsonElement> viewerLogins = judged.StructuredContent!.Value.GetProperty("events").EnumerateArray()
        .Where(login => login.GetProperty("account").GetString() == "viewer@example.com");
    foreach (JsonElement login in viewerLogins)
    {
        Console.WriteLine($"login_judged: {login.GetProperty("mechanism")} {login.GetProperty("account")} is_accepted {login.GetProperty("is_accepted").GetRawText()}");
    }

    CallToolResult listed = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?> { ["server_id"] = serverId, ["owner"] = "viewer@example.com" });
    JsonElement inbox = listed.StructuredContent!.Value.GetProperty("mailboxes").EnumerateArray()
        .Single(mailbox => mailbox.GetProperty("name").GetString() == "INBOX");
    Console.WriteLine($"list_mailboxes: INBOX holds {inbox.GetProperty("message_count")} message");
}

// curl's arguments for a send over SMTP as the given account, with hi.eml as the mail.
string[] SmtpSendArguments(string login, string sender, string recipient)
{
    return ["--crlf", "-u", login, "--mail-from", sender, "--mail-rcpt", recipient, "-T", "hi.eml", smtpUrl + "example.com"];
}

// The server records an exchange's last bytes and its end a moment after curl has its answer: ask
// until every exchange that started has ended, for at most 10 s.
async Task WaitForEveryExchangeToEndAsync()
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (DateTime.UtcNow < deadline)
    {
        CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["kinds"] = new[] { "exchange_started", "exchange_ended" },
        });
        List<string?> eventKinds = events.StructuredContent!.Value.GetProperty("events").EnumerateArray()
            .Select(exchangeEvent => exchangeEvent.GetProperty("kind").GetString())
            .ToList();
        int startedCount = eventKinds.Count(kind => kind == "exchange_started");
        int endedCount = eventKinds.Count(kind => kind == "exchange_ended");
        if (startedCount == endedCount)
        {
            return;
        }

        await Task.Delay(100);
    }
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s keeps the progress meter out.
async Task<JsonElement> RunCurlAsync(params string[] curlArguments)
{
    string[] quietArguments = curlArguments.Prepend("-s").ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}

async Task<int> RunCurlForExitCodeAsync(params string[] curlArguments)
{
    JsonElement answer = await RunCurlAsync(curlArguments);
    return answer.GetProperty("exitCode").GetInt32();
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

// Every byte the server sent in one recorded exchange, joined from its chunks.
static string SentByServer(JsonElement exchange)
{
    IEnumerable<string?> sentChunks = exchange.GetProperty("chunks").EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "sent")
        .Select(chunk => chunk.GetProperty("data").GetString());
    return string.Concat(sentChunks);
}

// The first line of the server's 535 reply, or "" when the login in that exchange was not refused.
static string FindRefusalLine(string sentByServer)
{
    return sentByServer.Split("\r\n").FirstOrDefault(line => line.StartsWith("535")) ?? "";
}
