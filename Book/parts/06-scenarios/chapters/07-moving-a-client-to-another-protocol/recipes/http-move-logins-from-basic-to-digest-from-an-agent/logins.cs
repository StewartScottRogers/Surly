// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent moves HTTP logins from Basic to Digest: surl-mcp runs a server that accepts both during the
// move, curl-mcp logs in each way, and the server's login events name the clients still on Basic, over
// the official MCP SDK.
// Run: dotnet run logins.cs [-- challenge|wrong|any|cutover]
//   (no argument) the old client with Basic, the new one with Digest, and what the server recorded
//   challenge     what a request with no login is offered during the move
//   wrong         a Basic login with the wrong password during the move
//   any           a client that lets curl pick the method from the challenge
//   cutover       a server that takes Digest only, which is surl's default over plain HTTP
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string BillingLogin = "billing:b1lling";
const string SearchLogin = "search:s3arch";

string scenario = args.Length > 0 ? args[0] : "move";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: one account per client, in surl's own words. Basic over plain HTTP is refused unless
// --allow-plaintext-auth says otherwise, so the move is the loosened server and "cutover" is not.
bool shouldAllowPlaintextPasswords = scenario != "cutover";
var surlArguments = new List<string> { "--user", BillingLogin, "--user", SearchLogin };
if (shouldAllowPlaintextPasswords)
{
    surlArguments.Add("--allow-plaintext-auth");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = surlArguments,
    ["files"] = new Dictionary<string, string> { ["report.txt"] = "quarterly report\n" },
});
JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string reportUrl = server.GetProperty("bound_urls")[0].GetString()! + "report.txt";

switch (scenario)
{
    case "move":
        await CompareTheTwoClientsAsync();
        break;
    case "challenge":
        Console.WriteLine($"no login offers: {await ReadOfferedSchemesAsync(reportUrl)}");
        break;
    case "wrong":
        Console.WriteLine($"billing, Basic, wrong password: {await FetchStatusAsync("--basic", "-u", "billing:wrong", reportUrl)}");
        await ReportJudgedLoginsAsync();
        break;
    case "any":
        Console.WriteLine($"billing, --anyauth: {await FetchStatusAsync("--anyauth", "-u", BillingLogin, reportUrl)}");
        await ReportJudgedLoginsAsync();
        break;
    case "cutover":
        await TryEveryClientAfterCutoverAsync();
        break;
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

// During the move: surl's warning on start, one client on each method, and what the server recorded.
async Task CompareTheTwoClientsAsync()
{
    string plaintextWarning = server
        .GetProperty("log_lines")
        .EnumerateArray()
        .Select(line => line.GetString()!)
        .First(line => line.Contains("warning"));
    Console.WriteLine(plaintextWarning);
    Console.WriteLine($"billing, Basic: {await FetchStatusAsync("--basic", "-u", BillingLogin, reportUrl)}");
    Console.WriteLine($"search, Digest: {await FetchStatusAsync("--digest", "-u", SearchLogin, reportUrl)}");

    string loginEvents = await ReportJudgedLoginsAsync();
    Console.WriteLine($"still sending Basic: {string.Join(", ", AccountsAcceptedWith(loginEvents, "Basic"))}");
    Console.WriteLine($"moved to Digest: {string.Join(", ", AccountsAcceptedWith(loginEvents, "Digest"))}");

    bool doEventsHoldAPassword = loginEvents.Contains("b1lling") || loginEvents.Contains("s3arch");
    Console.WriteLine($"events hold a password: {(doEventsHoldAPassword ? "yes" : "no")}");
}

// After the cutover: every kind of client, then how many Basic logins were judged and arrived.
async Task TryEveryClientAfterCutoverAsync()
{
    Console.WriteLine($"billing, Basic: {await FetchStatusAsync("--basic", "-u", BillingLogin, reportUrl)}");
    Console.WriteLine($"billing, Basic, offers: {await ReadOfferedSchemesAsync(reportUrl, "--basic", "-u", BillingLogin)}");
    Console.WriteLine($"no login offers: {await ReadOfferedSchemesAsync(reportUrl)}");
    Console.WriteLine($"search, Digest: {await FetchStatusAsync("--digest", "-u", SearchLogin, reportUrl)}");
    Console.WriteLine($"billing, --anyauth: {await FetchStatusAsync("--anyauth", "-u", BillingLogin, reportUrl)}");

    string loginEvents = await ReadLoginEventsAsync();
    Console.WriteLine($"Basic logins judged: {AccountsAcceptedWith(loginEvents, "Basic").Count()}");
    Console.WriteLine($"requests that arrived with Basic: {await CountRequestsThatArrivedWithBasicAsync()}");
}

// One curl-mcp call: what curl wrote to standard output. curl-mcp answers in text, as JSON.
async Task<string> RunCurlAsync(params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    return answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
}

// The status code of one GET; the body goes to a file in the folder.
async Task<string> FetchStatusAsync(params string[] loginAndUrl) =>
    await RunCurlAsync(["-s", "-o", "reply.txt", "-w", "%{http_code}", .. loginAndUrl]);

// The schemes the WWW-Authenticate headers of one answer offer, in order, read from curl -i.
async Task<string> ReadOfferedSchemesAsync(string url, params string[] login)
{
    string reply = await RunCurlAsync(["-s", "-i", .. login, url]);
    string[] replyLines = reply.Split('\n');
    List<string> offeredSchemes = replyLines
        .Where(line => line.StartsWith("WWW-Authenticate:", StringComparison.OrdinalIgnoreCase))
        .Select(line => line.Split(' ')[1])
        .ToList();
    string status = replyLines[0].Split(' ')[1];
    string offered = offeredSchemes.Count == 0 ? "nothing" : string.Join(", ", offeredSchemes);
    return $"{status} {offered}";
}

// surl-mcp's login_judged events, as the JSON text get_events answers.
async Task<string> ReadLoginEventsAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    return result.StructuredContent!.Value.GetRawText();
}

static IEnumerable<JsonElement> EventsIn(string loginEvents) =>
    JsonDocument.Parse(loginEvents).RootElement
        .GetProperty("events")
        .EnumerateArray();

// Every login the server judged: method, account, verdict; and the events' text.
async Task<string> ReportJudgedLoginsAsync()
{
    string loginEvents = await ReadLoginEventsAsync();
    foreach (JsonElement login in EventsIn(loginEvents))
    {
        string mechanism = login.GetProperty("mechanism").GetString()!;
        string account = login.GetProperty("account").GetString()!;
        string verdict = login.GetProperty("is_accepted").GetBoolean() ? "accepted" : "refused";
        Console.WriteLine($"login judged: {mechanism} {account} {verdict}");
    }

    return loginEvents;
}

// The accounts whose logins with one method were accepted: the clients that use it.
static IEnumerable<string> AccountsAcceptedWith(string loginEvents, string mechanism) =>
    EventsIn(loginEvents)
        .Where(login => login.GetProperty("mechanism").GetString() == mechanism)
        .Where(login => login.GetProperty("is_accepted").GetBoolean())
        .Select(login => login.GetProperty("account").GetString()!)
        .Distinct();

// The exchanges whose received bytes carry a Basic Authorization header.
async Task<int> CountRequestsThatArrivedWithBasicAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    return result.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .Count(HasArrivedWithBasic);
}

static bool HasArrivedWithBasic(JsonElement exchange) =>
    exchange
        .GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(DecodeChunk)
        .Any(received => received.Contains("Authorization: Basic "));

static string DecodeChunk(JsonElement chunk)
{
    string data = chunk.GetProperty("data").GetString()!;
    bool isBase64 = chunk.GetProperty("encoding").GetString() == "base64";
    return isBase64 ? Encoding.ASCII.GetString(Convert.FromBase64String(data)) : data;
}
