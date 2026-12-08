// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs a mail flow with an OAuth 2.0 token, end to end: surl-mcp runs a server that accepts only
// OAUTHBEARER and XOAUTH2, curl-mcp's curl tool sends and reads mail with the token and tries every way in that
// should stay shut, and surl-mcp shows what the server stored and judged.
// Run: dotnet run token-mail.cs [-- why]   (why: ordinary mailboxes, to show what protocols=http closes)
// server.pem and server.key, a certificate and key for 127.0.0.1, are in this folder.
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string Token = "tok-abc123";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// With the argument "why" the mailboxes are ordinary ones, to show what protocols=http closes.
bool shouldShowWhy = args.Length > 0 && args[0] == "why";
string mailboxRestriction = shouldShowWhy ? "" : ";protocols=http";

// smtps and imaps over TLS, smtp and imap without, over one mail store. --auth names the two token mechanisms;
// the mailboxes take mail but log in on no mail protocol (protocols=http), so a password is no way in.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtps://127.0.0.1:0", "imaps://127.0.0.1:0", "smtp://127.0.0.1:0", "imap://127.0.0.1:0" },
    ["arguments"] = new[]
    {
        "--cert", "server.pem", "--key", "server.key",
        "--auth", "oauthbearer,xoauth2",
        "--user", $":{Token}",
        "--mail-domain", "example.com",
        "--mailbox", "ann@example.com:annpass" + mailboxRestriction,
        "--mailbox", "bob@example.com:bobpass" + mailboxRestriction,
    },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string smtpsUrl = boundUrls[0].GetString()!;
string imapsUrl = boundUrls[1].GetString()!;
string smtpUrl = boundUrls[2].GetString()!;
string imapUrl = boundUrls[3].GetString()!;

if (shouldShowWhy)
{
    await ShowAPasswordLoginWithoutTheRestrictionAsync();
    return 0;
}

// The happy path: bob sends with the token, the agent waits for the delivery, ann reads.
Console.WriteLine($"bob sends over smtps with the token: {await SendAsync(smtpsUrl, TokenLogin("bob@example.com"))}");
(long firstDelivery, string deliveredName) = await WaitForDeliveryAsync(0);
Console.WriteLine($"delivered: {deliveredName}");
Console.WriteLine($"ann reads over imaps with the token: {await ReadAsync(imapsUrl, TokenLogin("ann@example.com"))}");

await PrintHowTheMessageWasStoredAsync();

// XOAUTH2 on request, then every way in that stays shut.
Console.WriteLine($"bob sends with XOAUTH2: {await SendAsync(smtpsUrl, [.. TokenLogin("bob@example.com"), "--login-options", "AUTH=XOAUTH2"])}");
await WaitForDeliveryAsync(firstDelivery);
Console.WriteLine($"bob's password over smtps: {FirstPart(await SendAsync(smtpsUrl, ["-u", "bob@example.com:bobpass"]))}");
Console.WriteLine($"ann's password over imaps: {await ReadAsync(imapsUrl, ["-u", "ann@example.com:annpass"])}");
Console.WriteLine($"wrong token over smtps: {FirstPart(await SendAsync(smtpsUrl, ["-u", "bob@example.com", "--oauth2-bearer", "wrong-token"]))}");
Console.WriteLine($"token over plain smtp: {await SendAsync(smtpUrl, TokenLogin("bob@example.com"))}");
Console.WriteLine($"token over plain imap: {await ReadAsync(imapUrl, TokenLogin("ann@example.com"))}");
Console.WriteLine($"token to a recipient outside the domain: {await SendAsync(smtpsUrl, TokenLogin("bob@example.com"), "carol@elsewhere.org")}");

// What the server recorded: how many messages are in ann's INBOX, and every login it judged.
await PrintAnnsInboxCountAsync();
await PrintJudgedLoginsAsync();
return 0;

async Task ShowAPasswordLoginWithoutTheRestrictionAsync()
{
    JsonElement listing = await CurlAsync("--cacert", "server.pem", "-u", "ann@example.com:annpass", imapsUrl);
    string mailboxList = StandardOutput(listing).Trim();
    Console.WriteLine($"ann's password over imaps, no protocols=http: curl exit {listing.GetProperty("exitCode")}, {mailboxList}");
}

string[] TokenLogin(string user) => ["-u", user, "--oauth2-bearer", Token];

// The text before the first colon: the outcome without curl's message.
string FirstPart(string outcome) => outcome.Split(':')[0];

// What the server stored: the message as it holds it.
async Task PrintHowTheMessageWasStoredAsync()
{
    CallToolResult stored = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "ann@example.com",
        ["mailbox"] = "INBOX",
        ["uid"] = 1,
    });
    string storedText = stored.StructuredContent!.Value.GetProperty("text").GetString()!;
    bool wasSentWithALogin = storedText.Contains("with ESMTPSA;");
    bool isFromBob = storedText.StartsWith("Return-Path: <bob@example.com>");
    Console.WriteLine($"stored with ESMTPSA, from bob: {wasSentWithALogin && isFromBob}");
}

async Task PrintAnnsInboxCountAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "ann@example.com",
    });
    JsonElement inbox = listed.StructuredContent!.Value
        .GetProperty("mailboxes")
        .EnumerateArray()
        .Single(mailbox => mailbox.GetProperty("name").GetString() == "INBOX");
    Console.WriteLine($"list_mailboxes: INBOX holds {inbox.GetProperty("message_count")} messages");
}

async Task PrintJudgedLoginsAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    foreach (JsonElement login in recorded.StructuredContent!.Value.GetProperty("events").EnumerateArray())
    {
        string scheme = login.GetProperty("scheme").GetString()!;
        string mechanism = login.GetProperty("mechanism").GetString()!;
        string account = login.GetProperty("account").GetString()!;
        string acceptedText = login.GetProperty("is_accepted").GetRawText();
        Console.WriteLine($"login_judged: {scheme} {mechanism} {account} is_accepted {acceptedText}");
    }
}

// A send of lunch.eml as bob, with the token or a password: the SMTP reply code, or curl's exit and error.
async Task<string> SendAsync(string url, string[] loginArguments, string recipient = "ann@example.com")
{
    JsonElement result = await CurlAsync([
        "--cacert", "server.pem", "--crlf", .. loginArguments,
        "--mail-from", "bob@example.com", "--mail-rcpt", recipient,
        "-T", "lunch.eml", "-w", "%{response_code}", url + "example.com"]);
    int curlExitCode = result.GetProperty("exitCode").GetInt32();
    if (curlExitCode != 0)
    {
        string errorMessage = result.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
        return $"curl exit {curlExitCode}: {errorMessage}";
    }

    return $"SMTP {StandardOutput(result)}";
}

// A read of ann's message 1, with the token or a password: its text, or curl's exit code.
async Task<string> ReadAsync(string url, string[] loginArguments)
{
    JsonElement result = await CurlAsync(["--cacert", "server.pem", .. loginArguments, url + "INBOX;UID=1;SECTION=TEXT"]);
    int curlExitCode = result.GetProperty("exitCode").GetInt32();
    if (curlExitCode != 0)
    {
        return $"curl exit {curlExitCode}";
    }

    return StandardOutput(result).Trim();
}

// Waits, for at most ten seconds, for the first delivery after the given event; returns its sequence and name.
async Task<(long Sequence, string Name)> WaitForDeliveryAsync(long afterSequence)
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["after_sequence"] = afterSequence,
        ["timeout_ms"] = 10_000,
    });
    if (!waited.StructuredContent!.Value.TryGetProperty("event", out JsonElement delivery))
    {
        return (afterSequence, "no delivery event within 10 s");
    }

    return (delivery.GetProperty("sequence").GetInt64(), delivery.GetProperty("name").GetString()!);
}

string StandardOutput(JsonElement curlResult)
{
    return curlResult.GetProperty("standardOutput").GetProperty("content").GetString()!;
}

// One curl run: the exit code, and the output when it worked. -sS keeps the progress meter out and the error message in.
async Task<JsonElement> CurlAsync(params string[] curlArguments)
{
    string[] quietArguments = ["-sS", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    return answer.RootElement.Clone();
}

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
