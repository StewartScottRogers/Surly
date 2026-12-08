// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts HTTP and SMTP on free ports with surl-mcp, hands the bound URLs to the app
// (here, curl-mcp's curl tool standing in for it), and checks what the server recorded.
// Run: dotnet run hand-ports.cs -- <case>
//   hand         hand bound_urls to the app and read the mailbox afterwards (the default)
//   listen-urls  hand the app listen_urls, port 0 and all, instead
//   list         find the bound URLs again with list_servers
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "hand";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The test environment: a greeting over HTTP and one mailbox over SMTP, both on free ports.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0", "smtp://127.0.0.1:0" },
    ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", "app@example.com:secret" },
    ["files"] = new Dictionary<string, string> { ["greeting.txt"] = "Welcome aboard.\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string urlsProperty = scenario == "listen-urls" ? "listen_urls" : "bound_urls";
string[] urlsForTheApp = startedServer
    .GetProperty(urlsProperty)
    .EnumerateArray()
    .Select(url => url.GetString()!)
    .ToArray();

if (scenario == "list")
{
    await FindTheBoundUrlsAgainAsync();
    return 0;
}

// The app, handed the URLs: it fetches the greeting over HTTP, then mails it over SMTP.
string httpUrl = urlsForTheApp[0].TrimEnd('/') + "/";
string smtpUrl = urlsForTheApp[1].TrimEnd('/') + "/";
Console.WriteLine($"the app gets {httpUrl} and {smtpUrl}");

JsonElement fetched = await CurlAsync(["-fsS", httpUrl + "greeting.txt"]);
int fetchExitCode = fetched.GetProperty("exitCode").GetInt32();
if (fetchExitCode != 0)
{
    string fetchError = fetched.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    Console.WriteLine($"fetch failed: curl exit {fetched.GetProperty("exitCode")}, {fetchError}");
    return 1;
}

string greeting = fetched.GetProperty("standardOutput").GetProperty("content").GetString()!.TrimEnd();
JsonElement mailed = await CurlAsync(
    ["-sS", "-u", "app@example.com:secret", "--mail-from", "app@example.com",
     "--mail-rcpt", "app@example.com", "-T", "-", smtpUrl + "example.com"],
    $"Subject: Welcome\r\n\r\n{greeting}\r\n");
Console.WriteLine($"the app mailed: {greeting} (curl exit {mailed.GetProperty("exitCode")})");

await ShowWhatTheServerStoredAsync();
return 0;

// An agent that lost start_server's answer asks the host again.
async Task FindTheBoundUrlsAgainAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_servers", new Dictionary<string, object?>());
    JsonElement ourServer = listed.StructuredContent!.Value
        .GetProperty("servers")
        .EnumerateArray()
        .Single(server => server.GetProperty("server_id").GetString() == serverId);
    Console.WriteLine($"start_server said: {string.Join(" ", urlsForTheApp)}");
    Console.WriteLine($"list_servers says: {string.Join(" ", ourServer.GetProperty("bound_urls").EnumerateArray())}");
}

// What the server recorded, read from its mail store without a client.
async Task ShowWhatTheServerStoredAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "app@example.com",
        ["mailbox"] = "INBOX",
    });
    foreach (JsonElement message in listed.StructuredContent!.Value.GetProperty("messages").EnumerateArray())
    {
        Console.WriteLine($"stored: UID {message.GetProperty("uid")}, {message.GetProperty("size")} bytes");
    }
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

// curl-mcp's curl tool runs curl's own command line; it answers in text, as JSON.
async Task<JsonElement> CurlAsync(string[] curlArguments, string? standardInput = null)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments,
        ["stdin"] = standardInput,
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
