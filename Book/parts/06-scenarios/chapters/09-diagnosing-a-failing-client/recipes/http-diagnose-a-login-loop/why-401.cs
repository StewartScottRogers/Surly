// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Clients that keep getting 401 run through curl-mcp's curl tool against a surl-mcp server with two accounts. For each
// one the agent reads the logins surl judged (get_events) and, where none was judged, the Authorization the client sent
// and the methods the server offered (get_exchanges), and says whether the method, the user or the password is wrong.
// Run: dotnet run why-401.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string here = Directory.GetCurrentDirectory();
await using McpClient surl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "surl-mcp", Command = "surl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["SURL_MCP_ROOT"] = here },
}));
await using McpClient curl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "curl-mcp", Command = "curl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["CURL_MCP_ROOT"] = here },
}));

// The stand-in: HTTP with two accounts, the agent's own list of who may log in.
string[] accounts = ["app", "reports"];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--user", "app:s3cret", "--user", "reports:r3ports" },
    ["files"] = new Dictionary<string, string> { ["report.csv"] = "id,total\n1,42\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string baseUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
long lastSequence = 0;
long lastExchangeId = 0;

// Each client fails as it is configured, retrying as an app in a loop would: -f with --retry-all-errors retries a 401.
string[] retryLoop = ["-s", "-S", "-m", "10", "-f", "--retry", "2", "--retry-all-errors", "--retry-delay", "1"];
await DiagnoseAsync("wrong password", [.. retryLoop, "--digest", "-u", "app:S3cret"]);
await DiagnoseAsync("wrong user", [.. retryLoop, "--digest", "-u", "ap:s3cret"]);
await DiagnoseAsync("wrong method", [.. retryLoop, "--ntlm", "-u", "app:s3cret"]);
await DiagnoseAsync("no login", [.. retryLoop]);
await DiagnoseAsync("fixed", [.. retryLoop, "--digest", "-u", "app:s3cret"]);
return 0;

async Task DiagnoseAsync(string clientName, string[] curlOptions)
{
    string[] arguments = [.. curlOptions, "-o", "report.csv", baseUrl + "report.csv"];
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = arguments });
    JsonElement curlAnswer = JsonDocument.Parse(ran.Content.OfType<TextContentBlock>().Single().Text).RootElement;
    Console.WriteLine($"{clientName}: curl exit {curlAnswer.GetProperty("exitCode")}");

    List<JsonElement> events = await WaitForEveryExchangeToEndAsync();
    lastSequence = events.Max(serverEvent => serverEvent.GetProperty("sequence").GetInt64());
    List<JsonElement> judgedLogins = events
        .Where(serverEvent => KindOf(serverEvent) == "login_judged")
        .ToList();

    List<JsonElement> exchanges = await NewExchangesAsync();
    lastExchangeId = exchanges[^1].GetProperty("exchange_id").GetInt64();
    IEnumerable<string> finalStatuses = exchanges
        .Select(FinalStatus)
        .Distinct();
    Console.WriteLine($"  {exchanges.Count} connection(s), each ending {string.Join(", ", finalStatuses)}");

    if (judgedLogins.Count > 0)
    {
        ReportJudgedLogins(judgedLogins, accounts);
        return;
    }

    ReportUnjudgedAttempt(exchanges);
}

// The record is whole once every exchange that started has ended: poll for that, at most 10 s.
async Task<List<JsonElement>> WaitForEveryExchangeToEndAsync()
{
    List<JsonElement> events = [];
    for (int attempt = 0; attempt < 50; attempt++)
    {
        events = await EventsAsync(new() { ["server_id"] = serverId, ["after_sequence"] = lastSequence });
        int startedCount = events.Count(serverEvent => KindOf(serverEvent) == "exchange_started");
        int endedCount = events.Count(serverEvent => KindOf(serverEvent) == "exchange_ended");
        bool isRecordWhole = startedCount > 0 && startedCount == endedCount;
        if (isRecordWhole)
        {
            break;
        }

        await Task.Delay(200);
    }
    return events;
}

async Task<List<JsonElement>> NewExchangesAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId, ["after_exchange_id"] = lastExchangeId,
    });
    return recorded.StructuredContent!.Value.GetProperty("exchanges").EnumerateArray().ToList();
}

async Task<List<JsonElement>> EventsAsync(Dictionary<string, object?> query)
{
    CallToolResult result = await surl.CallToolAsync("get_events", query);
    return result.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .Select(serverEvent => serverEvent.Clone())
        .ToList();
}

// A judged login names the account the client claimed and how it logged in.
static void ReportJudgedLogins(List<JsonElement> judgedLogins, string[] accounts)
{
    IEnumerable<IGrouping<(string Account, string Mechanism, bool IsAccepted), JsonElement>> groups = judgedLogins.GroupBy(login => (
        Account: login.GetProperty("account").GetString()!,
        Mechanism: login.GetProperty("mechanism").GetString()!,
        IsAccepted: login.GetProperty("is_accepted").GetBoolean()));
    foreach (IGrouping<(string Account, string Mechanism, bool IsAccepted), JsonElement> group in groups)
    {
        (string account, string mechanism, bool isAccepted) = group.Key;
        bool isKnownAccount = accounts.Contains(account);
        string judgement = isAccepted ? "accepted" : "refused";
        string accountState = isKnownAccount ? "is" : "is not";
        string verdict = Verdict(isAccepted, isKnownAccount);
        Console.WriteLine($"  judged: {account}, {mechanism}, {judgement} x{group.Count()}; {account} {accountState} an account: {verdict}");
    }
}

static string Verdict(bool isAccepted, bool isKnownAccount)
{
    if (isAccepted)
    {
        return "logged in";
    }

    return isKnownAccount ? "the password is wrong" : "the user name is wrong";
}

// No login judged: compare what the client sent with what the server offered.
static void ReportUnjudgedAttempt(List<JsonElement> exchanges)
{
    List<string> sentMethods = SchemesIn(exchanges, "received", "Authorization: ");
    List<string> offeredMethods = SchemesIn(exchanges, "sent", "WWW-Authenticate: ");
    bool hasSentLogin = sentMethods.Count > 0;
    string clientSent = hasSentLogin ? "Authorization " + string.Join(", ", sentMethods) : "no Authorization";
    string verdict = hasSentLogin ? "the method is wrong" : "the client sends no login";
    Console.WriteLine($"  judged: none; client sent {clientSent}; server offered {string.Join(", ", offeredMethods)}: " + verdict);
}

static List<string> SchemesIn(List<JsonElement> exchanges, string direction, string headerPrefix) =>
    exchanges
        .SelectMany(exchange => Lines(exchange, direction))
        .Where(line => line.StartsWith(headerPrefix))
        .Select(line => line.Split(' ')[1])
        .Distinct()
        .ToList();

static string FinalStatus(JsonElement exchange) =>
    Lines(exchange, "sent").Last(line => line.StartsWith("HTTP/1.1 "))[9..12];

static string? KindOf(JsonElement serverEvent) => serverEvent.GetProperty("kind").GetString();

static IEnumerable<string> Lines(JsonElement exchange, string direction) => exchange.GetProperty("chunks").EnumerateArray()
    .Where(chunk => chunk.GetProperty("direction").GetString() == direction)
    .SelectMany(chunk => chunk.GetProperty("data").GetString()!.Split("\r\n"));
