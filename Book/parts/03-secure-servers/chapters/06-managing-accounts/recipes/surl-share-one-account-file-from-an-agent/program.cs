// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent's side of the conversation, as a C# file-based app: `dotnet run program.cs -- alice s3cret
// [users-file]`. It starts surl-mcp and curl-mcp over standard input and output with the official MCP
// SDK, logs in on four protocols with one account, and prints what the recipe's claims check.
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string login = $"{args[0]}:{args[1]}";
string userFile = args.Length > 2 ? args[2] : "users.txt";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: one server, four TLS listeners, one account file. --user-file and the certificate are
// surl's own options in `arguments`; the files are read from the confined folder.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0", "ftps://127.0.0.1:0", "imaps://127.0.0.1:0", "mqtts://127.0.0.1:0" },
    ["arguments"] = new[] { "--user-file", userFile, "--cert", "server.pem", "--key", "server.key" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
bool wasStartRefused = started.IsError == true;
if (wasStartRefused)
{
    JsonElement? exitCode = started.StructuredContent?.GetProperty("exit_code");
    string message = started.Content.OfType<TextContentBlock>().Single().Text;
    Console.WriteLine($"start refused: {exitCode} {message}");
    return 1;
}

JsonElement startedServer = started.StructuredContent!.Value;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string serverId = startedServer.GetProperty("server_id").GetString()!;
string httpsUrl = boundUrls[0].GetString()!;
string ftpsUrl = boundUrls[1].GetString()!;
string imapsUrl = boundUrls[2].GetString()!;
string mqttsUrl = boundUrls[3].GetString()!;

// curl-mcp's curl tool takes curl's own arguments: one call, one protocol, the same -u.
await RunCurlAsync("https", "-f", "-u", login, httpsUrl + "hello.txt");
await RunCurlAsync("ftps", "-u", login, ftpsUrl + "hello.txt");
await RunCurlAsync("imaps", "-u", login, "-X", "STATUS INBOX (MESSAGES)", imapsUrl);
await RunCurlAsync("mqtts", "-u", login, "-d", "on", mqttsUrl + "t/lamp");

await PrintJudgedLoginsAsync();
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

// surl-mcp records every login it judges: the account and whether it was accepted, per exchange.
async Task PrintJudgedLoginsAsync()
{
    CallToolResult found = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    JsonElement judgedLogins = found.StructuredContent!.Value.GetProperty("events");
    IEnumerable<string> distinctOutcomes = judgedLogins
        .EnumerateArray()
        .Select(DescribeLogin)
        .Distinct()
        .Order();
    Console.WriteLine($"logins judged: {judgedLogins.GetArrayLength()}; {string.Join(", ", distinctOutcomes)}");
}

static string DescribeLogin(JsonElement login)
{
    string? account = login.GetProperty("account").GetString();
    string verdict = login.GetProperty("is_accepted").GetBoolean() ? "accepted" : "refused";
    return $"{account} {verdict}";
}

// One curl run: prints the protocol, the exit code, then the first line of standard output or error.
async Task RunCurlAsync(string protocolLabel, params string[] curlArguments)
{
    string[] allArguments = ["-s", "-S", "--cacert", "server.pem", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = allArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    JsonElement root = answer.RootElement;
    string output = Content(root, "standardOutput") ?? Content(root, "standardError") ?? "";
    int exitCode = root.GetProperty("exitCode").GetInt32();
    Console.WriteLine($"{protocolLabel}: exit {exitCode} {output.Trim()}".TrimEnd());
}

// The text of one of the tool's output streams, or null when it holds none.
static string? Content(JsonElement root, string streamName)
{
    JsonElement stream = root.GetProperty(streamName);
    if (stream.ValueKind != JsonValueKind.Object)
    {
        return null;
    }

    string? content = stream.GetProperty("content").GetString();
    if (content is not { Length: > 0 })
    {
        return null;
    }

    return content;
}
