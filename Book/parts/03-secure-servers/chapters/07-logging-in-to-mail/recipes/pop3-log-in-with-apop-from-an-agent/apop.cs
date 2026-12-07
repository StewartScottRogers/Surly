// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent checks a POP3 login with APOP: surl-mcp runs the server, curl-mcp's curl tool is the client, and
// surl-mcp's events and exchanges show what the server judged and what crossed the wire.
// Run: dotnet run apop.cs [-- <case>]
//   apop     a server started with --auth apop (the default argument)
//   default  the default server: no timestamp, APOP refused, curl logs in with CRAM-MD5
//   both     --auth apop,cram-md5
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string caseName = args.Length > 0 ? args[0] : "apop";
bool isApopAlone = caseName == "apop";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// POP3 for example.com with one mailbox. APOP is not in the default methods: --auth names it.
var surlArguments = new List<string> { "--mail-domain", "example.com", "--mailbox", "ann@example.com:annpass" };
if (isApopAlone)
{
    surlArguments.AddRange(["--auth", "apop"]);
}

if (caseName == "both")
{
    surlArguments.AddRange(["--auth", "apop,cram-md5"]);
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "pop3://127.0.0.1:0" },
    ["arguments"] = surlArguments.ToArray(),
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string pop3Url = startedServer.GetProperty("bound_urls")[0].GetString()!;

// The greeting, and a raw APOP with a made-up digest.
string[] rawReplies = await TalkAsync("apop.pop");
string greeting = rawReplies[0];
bool doesGreetingEndInTimestamp = Regex.IsMatch(greeting, @"^\+OK surl ready <[0-9a-f]+\.\d+@surl>$");
Console.WriteLine($"greeting: {(doesGreetingEndInTimestamp ? "ends in a timestamp" : greeting)}");
Console.WriteLine($"raw APOP: {rawReplies[1]}");

JsonElement login = await RunCurlAsync("-u", "ann@example.com:annpass", pop3Url);
Console.WriteLine($"curl login: exit {login.GetProperty("exitCode")}");
await ShowWhatTheServerJudgedAsync();

if (isApopAlone)
{
    await WaitForEveryExchangeToEndAsync();
    await CheckTheDigestOnTheWireAsync();

    JsonElement wrongPasswordLogin = await RunCurlAsync("-u", "ann@example.com:wrong", pop3Url);
    Console.WriteLine($"wrong password: curl exit {wrongPasswordLogin.GetProperty("exitCode")}");

    string[] userPassReplies = await TalkAsync("userpass.pop");
    Console.WriteLine($"USER: {userPassReplies[1]}");
    string[] capabilities = await TalkAsync("capa.pop");
    Console.WriteLine($"CAPA lists SASL: {capabilities.Any(line => line.StartsWith("SASL"))}");
}

return 0;

// Raw POP3: curl's telnet:// writes a fixture to the port as it is and prints every reply, as lines.
async Task<string[]> TalkAsync(string fixtureFile)
{
    string telnetUrl = pop3Url.Replace("pop3://", "telnet://");
    JsonElement answer = await RunCurlAsync("-T", fixtureFile, telnetUrl);
    string replies = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    return replies.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
}

// What the server judged: one login_judged event per decision.
async Task ShowWhatTheServerJudgedAsync()
{
    CallToolResult judged = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    foreach (JsonElement judgedLogin in judged.StructuredContent!.Value.GetProperty("events").EnumerateArray())
    {
        string mechanism = judgedLogin.GetProperty("mechanism").GetString()!;
        string account = judgedLogin.GetProperty("account").GetString()!;
        string acceptedAsJson = judgedLogin.GetProperty("is_accepted").GetRawText();
        Console.WriteLine($"login_judged: {mechanism} {account} is_accepted {acceptedAsJson}");
    }
}

// The exchange of that login: the timestamp is in what the server sent, the APOP line in what it received.
async Task CheckTheDigestOnTheWireAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId, ["scheme"] = "pop3" });
    JsonElement loginChunks = recorded.StructuredContent!.Value.GetProperty("exchanges").EnumerateArray()
        .Select(exchange => exchange.GetProperty("chunks"))
        .Last(chunks => chunks.EnumerateArray().Any(chunk => chunk.GetProperty("data").GetString()!.Contains("APOP ann@")));
    string sentByServer = JoinChunks(loginChunks, "sent");
    string sentByClient = JoinChunks(loginChunks, "received");

    string timestamp = Regex.Match(sentByServer, "<[^>]+>").Value;
    string digest = Regex.Match(sentByClient, @"APOP ann@example\.com ([0-9a-f]{32})").Groups[1].Value;
    string expectedDigest = Convert.ToHexStringLower(MD5.HashData(Encoding.ASCII.GetBytes(timestamp + "annpass")));
    Console.WriteLine($"digest is MD5 of timestamp and password: {digest == expectedDigest}");
    Console.WriteLine($"password on the wire: {sentByClient.Contains("annpass")}");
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

// Every byte that went one way in one recorded exchange: "sent" by the server or "received" from the client.
static string JoinChunks(JsonElement chunks, string direction)
{
    IEnumerable<string?> data = chunks.EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == direction)
        .Select(chunk => chunk.GetProperty("data").GetString());
    return string.Concat(data);
}
