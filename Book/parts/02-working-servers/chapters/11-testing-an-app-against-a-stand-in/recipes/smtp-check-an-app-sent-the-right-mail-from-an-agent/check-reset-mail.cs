// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs the app's mail step against surl-mcp (the app's three sends go through curl-mcp's curl
// tool), waits for each delivery, and judges recipient, subject and link from read_message.
// Run: dotnet run check-reset-mail.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// SMTP and IMAP on free ports over one mail store; each stored copy starts with Delivered-To.
var serverArguments = new List<string> { "--mail-delivered-to", "--mail-domain", "example.com" };
string[] mailboxOwners = ["app", "ann", "bob", "carol", "dave"];
foreach (string owner in mailboxOwners)
{
    serverArguments.AddRange(["--mailbox", $"{owner}@example.com:{owner}pass"]);
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0", "imap://127.0.0.1:0" },
    ["arguments"] = serverArguments.ToArray(),
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string smtpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string imapUrl = startedServer.GetProperty("bound_urls")[1].GetString()!;

// The app's three runs: the right mail to ann, a local link to carol, and To: dave sent to bob.
await SendAsync("ann@example.com", "reset.eml");
await SendAsync("carol@example.com", "local-link.eml");
await SendAsync("bob@example.com", "wrong-to.eml");

// Recipient and subject: wait for the delivery into ann's mailbox, then read the stored copy.
string annsMail = await DeliveredAsync("ann@example.com", 10000) ?? "";
Console.WriteLine($"ann: {HeaderFields(annsMail, "Delivered-To", "Subject")}");
Console.WriteLine($"ann's link: {ResetLink(annsMail)}");
Console.WriteLine($"search in ann's INBOX: {await SearchForTheResetMailAsync("ann@example.com")}");

// The local link: delivered, but the search for the right link finds nothing.
string carolsMail = await DeliveredAsync("carol@example.com", 10000) ?? "";
Console.WriteLine($"search in carol's INBOX: {await SearchForTheResetMailAsync("carol@example.com")}");
Console.WriteLine($"carol's link: {ResetLink(carolsMail)}");

// The wrong envelope: nothing reaches dave, so a two-second wait times out; bob has the copy.
string? davesMail = await DeliveredAsync("dave@example.com", 2000);
string daveOutcome = davesMail is null ? "timed_out after 2000 ms" : "delivered";
Console.WriteLine($"dave: {daveOutcome}");
string bobsMail = await DeliveredAsync("bob@example.com", 10000) ?? "";
Console.WriteLine($"bob: {HeaderFields(bobsMail, "Delivered-To", "To")}");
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

// The app's send, through the curl tool: the envelope recipient is the one that counts.
async Task SendAsync(string recipient, string messageFile)
{
    await RunCurlAsync(
        "-u", "app@example.com:apppass",
        "--mail-from", "app@example.com",
        "--mail-rcpt", recipient,
        "-T", messageFile,
        smtpUrl + "app.example.com");
}

// Waits, within the bound, for the first delivery to owner's mailbox; then reads that copy. Null if none came.
async Task<string?> DeliveredAsync(string owner, int timeoutMilliseconds)
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["name"] = owner,
        ["timeout_ms"] = timeoutMilliseconds,
    });
    bool hasArrived = waited.StructuredContent!.Value.TryGetProperty("event", out _);
    if (!hasArrived)
    {
        return null;
    }

    CallToolResult read = await surl.CallToolAsync("read_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = owner,
        ["mailbox"] = "INBOX",
        ["uid"] = 1,
    });
    return read.StructuredContent!.Value.GetProperty("text").GetString();
}

// The named header fields, in the order the message has them.
static string HeaderFields(string message, params string[] fieldNames)
{
    string header = message[..message.IndexOf("\r\n\r\n")];
    IEnumerable<string> wantedLines = header
        .Split("\r\n")
        .Where(line => fieldNames.Any(fieldName => line.StartsWith(fieldName + ": ")));
    return string.Join(" | ", wantedLines);
}

// The first reset link in the message, whatever its scheme and host.
static string ResetLink(string message) => Regex.Match(message, @"https?://\S+/reset/[0-9a-f]+").Value;

// Recipient, subject and link in one IMAP SEARCH, as the owner, through the curl tool.
async Task<string> SearchForTheResetMailAsync(string owner)
{
    string password = owner[..owner.IndexOf('@')] + "pass";
    string searchUrl = imapUrl
        + $"INBOX?TO%20{owner}%20SUBJECT%20%22Reset%20your%20password%22%20BODY%20https://app.example.com/reset/";
    JsonElement answer = await RunCurlAsync("-u", $"{owner}:{password}", searchUrl);
    return answer.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s -S keeps only errors.
async Task<JsonElement> RunCurlAsync(params string[] curlArguments)
{
    string[] quietArguments = ["-s", "-S", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
