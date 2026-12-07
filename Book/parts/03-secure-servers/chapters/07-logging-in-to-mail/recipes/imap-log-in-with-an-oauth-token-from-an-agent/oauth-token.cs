// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests a mail login with an OAuth 2.0 token: surl-mcp runs the IMAP server that holds the token as an
// account, curl-mcp's curl tool is the client, and surl-mcp's events show what the server judged.
// Run: dotnet run oauth-token.cs [-- <case>]
//   (no argument)  the token over imaps and over plain imap, then what the server judged
//   loose          the same token over plain imap on a server started with --allow-plaintext-auth
//   one            a server started with --auth oauthbearer, and a client that insists on XOAUTH2
// server.pem and server.key, a certificate and key for 127.0.0.1, are in this folder.
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string FirstMessage = "INBOX;UID=1;SECTION=TEXT";

string caseName = args.Length > 0 ? args[0] : "default";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// imaps and imap over one mail store. The token is an account with an empty user name (--user :token).
var surlArguments = new List<string>
{
    "--cert", "server.pem", "--key", "server.key",
    "--user", ":tok-abc123",
    "--mail-domain", "example.com",
    "--mailbox", "ann@example.com:annpass",
    "--mailbox", "bob@example.com:bobpass",
};
if (caseName == "loose")
{
    surlArguments.Add("--allow-plaintext-auth");
}

if (caseName == "one")
{
    surlArguments.AddRange(["--auth", "oauthbearer"]);
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "imaps://127.0.0.1:0", "imap://127.0.0.1:0" },
    ["arguments"] = surlArguments.ToArray(),
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string imapsUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string imapUrl = startedServer.GetProperty("bound_urls")[1].GetString()!;

bool hasDelivered = await SeedAnnsInboxAsync();
if (!hasDelivered)
{
    Console.WriteLine("no delivery event within 10 s");
    return 1;
}

switch (caseName)
{
    case "loose":
        await TryTheTokenOverPlainImapAsync();
        break;
    case "one":
        await TryXoauth2AgainstOauthBearerAloneAsync();
        break;
    default:
        await TryEveryLoginAsync();
        break;
}

await ShowWhatTheServerJudgedAsync();
return 0;

// One message in ann's INBOX, and a bounded wait for the delivery event before anyone reads it.
async Task<bool> SeedAnnsInboxAsync()
{
    await surl.CallToolAsync("seed_mail", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["to"] = "ann@example.com",
        ["message"] = "From: ann@example.com\r\nTo: ann@example.com\r\nSubject: Lunch\r\n\r\nNoon at the usual place.\r\n",
    });
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["timeout_ms"] = 10000,
    });
    bool hasTimedOut = waited.StructuredContent!.Value.TryGetProperty("timed_out", out _);
    return !hasTimedOut;
}

async Task TryTheTokenOverPlainImapAsync()
{
    Console.WriteLine(await FetchAsync("imap, token", imapUrl + FirstMessage, "ann@example.com", "tok-abc123"));
    Console.WriteLine(await FetchAsync("imap, wrong token", imapUrl + FirstMessage, "ann@example.com", "wrong-token"));
    Console.WriteLine(await AuthenticateByHandAsync("imap, raw XOAUTH2, right token", "right.imap", imapUrl));
}

async Task TryXoauth2AgainstOauthBearerAloneAsync()
{
    Console.WriteLine(await FetchAsync("imaps, default mechanism", imapsUrl + FirstMessage, "ann@example.com", "tok-abc123"));
    Console.WriteLine(await FetchAsync("imaps, XOAUTH2 insisted on", imapsUrl + FirstMessage, "ann@example.com", "tok-abc123", "--login-options", "AUTH=XOAUTH2"));
    Console.WriteLine($"imaps advertises: {await AdvertisedAsync("imaps")}");
}

async Task TryEveryLoginAsync()
{
    Console.WriteLine(await FetchAsync("imaps, token", imapsUrl + FirstMessage, "ann@example.com", "tok-abc123"));
    Console.WriteLine(await FetchAsync("imaps, XOAUTH2", imapsUrl + FirstMessage, "ann@example.com", "tok-abc123", "--login-options", "AUTH=XOAUTH2"));
    Console.WriteLine(await FetchAsync("imaps, wrong token", imapsUrl + FirstMessage, "ann@example.com", "wrong-token"));
    Console.WriteLine(await FetchAsync("imaps, bob with the token", imapsUrl + FirstMessage, "bob@example.com", "tok-abc123"));
    Console.WriteLine(await FetchAsync("imap, token", imapUrl + FirstMessage, "ann@example.com", "tok-abc123"));
    Console.WriteLine(await AuthenticateByHandAsync("imap, raw XOAUTH2, right token", "right.imap", imapUrl));
    Console.WriteLine(await AuthenticateByHandAsync("imap, raw XOAUTH2, wrong token", "wrong.imap", imapUrl));
    Console.WriteLine(await FetchAsync("imap, token after STARTTLS", imapUrl + FirstMessage, "ann@example.com", "tok-abc123", "--ssl-reqd"));
    Console.WriteLine($"imaps advertises: {await AdvertisedAsync("imaps")}");
    Console.WriteLine($"imap advertises: {await AdvertisedAsync("imap")}");
}

// One curl run with its own login: the exit code, and the body when it worked.
async Task<string> FetchAsync(string label, string url, string userName, string token, params string[] moreCurlArguments)
{
    JsonElement answer = await RunCurlAsync(["--cacert", "server.pem", "-u", userName, "--oauth2-bearer", token, .. moreCurlArguments, url]);
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    if (exitCode != 0)
    {
        return $"{label}: curl exit {exitCode}";
    }

    string body = answer.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
    return $"{label}: curl exit 0, {body}";
}

// Raw IMAP: AUTHENTICATE XOAUTH2 written to the port by curl's telnet:// from a fixture; prints the tagged reply.
async Task<string> AuthenticateByHandAsync(string label, string fixtureFile, string url)
{
    string telnetUrl = url.Replace("imap://", "telnet://");
    JsonElement answer = await RunCurlAsync("-T", fixtureFile, telnetUrl);
    string replies = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string taggedReply = replies.Split("\r\n").First(line => line.StartsWith("a1 "));
    return $"{label}: {taggedReply}";
}

// The mechanisms a listener advertised: the first line the server sent in the first exchange it recorded.
async Task<string> AdvertisedAsync(string scheme)
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["scheme"] = scheme,
        ["max_exchanges"] = 1,
    });
    JsonElement firstSentChunk = recorded.StructuredContent!.Value.GetProperty("exchanges")[0].GetProperty("chunks").EnumerateArray()
        .First(chunk => chunk.GetProperty("direction").GetString() == "sent");
    string greeting = firstSentChunk.GetProperty("data").GetString()!.Split("\r\n")[0];
    IEnumerable<string> mechanisms = greeting
        .Split(' ', ']')
        .Where(word => word.StartsWith("AUTH="));
    return string.Join(" ", mechanisms);
}

// What the server judged, in order and by scheme: one login_judged event per login it decided.
async Task ShowWhatTheServerJudgedAsync()
{
    CallToolResult judged = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    foreach (JsonElement login in judged.StructuredContent!.Value.GetProperty("events").EnumerateArray())
    {
        string scheme = login.GetProperty("scheme").GetString()!;
        string mechanism = login.GetProperty("mechanism").GetString()!;
        string account = login.GetProperty("account").GetString()!;
        string acceptedAsJson = login.GetProperty("is_accepted").GetRawText();
        Console.WriteLine($"login_judged: {scheme} {mechanism} {account} is_accepted {acceptedAsJson}");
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
