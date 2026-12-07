// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent checks how a mail client logs in over plain SMTP: surl-mcp runs the server, curl-mcp's
// curl tool is the client, and surl-mcp's events and exchanges show what the server judged and saw.
// Run: dotnet run log-in.cs -- <case>
//   cram   curl's own choice, CRAM-MD5, with the right password (the default)
//   wrong  CRAM-MD5 with a wrong password
//   plain  the client insists on PLAIN (--login-options AUTH=PLAIN)
//   raw    a client that writes AUTH PLAIN and AUTH LOGIN whatever is offered (plain.smtp over telnet)
//   loose  AUTH=PLAIN against a server started with --allow-plaintext-auth
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string caseName = args.Length > 0 ? args[0] : "cram";
bool shouldAllowPlaintextLogin = caseName == "loose";
bool shouldSendWrongPassword = caseName == "wrong";
bool shouldInsistOnPlain = caseName is "plain" or "loose";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// SMTP for example.com with two mailboxes; secure by default unless the case loosens it.
var surlArguments = new List<string>
{
    "--mail-domain", "example.com",
    "--mailbox", "ann@example.com:annpass",
    "--mailbox", "bob@example.com:bobpass",
};
if (shouldAllowPlaintextLogin)
{
    surlArguments.Insert(0, "--allow-plaintext-auth");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0" },
    ["arguments"] = surlArguments.ToArray(),
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string smtpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

if (caseName == "raw")
{
    await LogInByHandWhateverIsOfferedAsync();
    return 0;
}

int sendExitCode = await SendOneMailAsync();
await ShowWhatTheServerJudgedAsync();
await WaitForEveryExchangeToEndAsync();
await ShowWhatTheClientPutOnTheWireAsync();
return sendExitCode == 0 ? 0 : 1;

// curl's telnet:// writes plain.smtp to the port as it is and prints what comes back: the offer and the verdicts.
async Task LogInByHandWhateverIsOfferedAsync()
{
    string telnetUrl = smtpUrl.Replace("smtp://", "telnet://");
    JsonElement answer = await RunCurlAsync("-T", "plain.smtp", telnetUrl);
    IEnumerable<string> offersAndVerdicts = answer.GetProperty("standardOutput").GetProperty("content").GetString()!
        .Split("\r\n")
        .Where(line => line.StartsWith("250 ") || line.StartsWith("235") || line.StartsWith("538"));
    foreach (string line in offersAndVerdicts)
    {
        Console.WriteLine(line);
    }
}

// The client's send: the login, the envelope and the message from a file in this folder.
async Task<int> SendOneMailAsync()
{
    string password = shouldSendWrongPassword ? "wrong" : "annpass";
    var curlArguments = new List<string> { "--crlf", "-u", $"ann@example.com:{password}" };
    if (shouldInsistOnPlain)
    {
        curlArguments.AddRange(["--login-options", "AUTH=PLAIN"]);
    }

    curlArguments.AddRange(["--mail-from", "ann@example.com", "--mail-rcpt", "bob@example.com", "-T", "hi.eml", smtpUrl + "example.com"]);
    JsonElement sent = await RunCurlAsync([.. curlArguments]);
    Console.WriteLine($"curl exit {sent.GetProperty("exitCode")}");
    return sent.GetProperty("exitCode").GetInt32();
}

// What the server judged: one login_judged event per login it decided.
async Task ShowWhatTheServerJudgedAsync()
{
    CallToolResult judged = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    foreach (JsonElement login in judged.StructuredContent!.Value.GetProperty("events").EnumerateArray())
    {
        Console.WriteLine($"login_judged: {login.GetProperty("mechanism")} {login.GetProperty("account")} is_accepted {login.GetProperty("is_accepted").GetRawText()}");
    }
}

// What the client put on the wire: the AUTH line, and whether the password is there as is or in base64.
async Task ShowWhatTheClientPutOnTheWireAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId, ["scheme"] = "smtp" });
    IEnumerable<string?> receivedChunks = recorded.StructuredContent!.Value.GetProperty("exchanges")[0].GetProperty("chunks").EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(chunk => chunk.GetProperty("data").GetString());
    string sentByClient = string.Concat(receivedChunks);
    string authLine = sentByClient.Split("\r\n").FirstOrDefault(line => line.StartsWith("AUTH ")) ?? "(no AUTH)";
    bool isPasswordOnTheWire = sentByClient.Contains("annpass") || sentByClient.Contains("AGFubkBleGFtcGxlLmNvbQBhbm5wYXNz");
    Console.WriteLine($"get_exchanges: {authLine}; password on the wire: {isPasswordOnTheWire}");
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
