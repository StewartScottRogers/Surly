// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts the test environment test-env.conf describes with surl-mcp, which does not read
// config files itself, tries each server once with curl-mcp, and checks what the server recorded.
// Run: dotnet run test-env-from-file.cs -- <case>
//   start    read the file into start_server's arguments and try the servers (the default)
//   config   pass --config test-env.conf to start_server instead
//   <file>   read another file in place of test-env.conf, such as outside.conf
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "start";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The file, read the way surl reads it: url lines are listen URLs, every other line an option.
string configFile = scenario is "start" or "config" ? "test-env.conf" : scenario;
List<string> listenUrls = [];
List<string> serverArguments = [];
foreach (string line in File.ReadLines(configFile).Select(line => line.Trim()))
{
    bool isBlankOrComment = line.Length == 0 || line.StartsWith('#');
    if (isBlankOrComment)
    {
        continue;
    }

    (string name, string value) = ParseConfigLine(line);
    if (name == "url")
    {
        listenUrls.Add(value);
        continue;
    }

    serverArguments.Add("--" + name);
    if (value.Length > 0)
    {
        serverArguments.Add(value);
    }
}

List<string> argumentsToPass = scenario == "config" ? ["--config", "test-env.conf"] : serverArguments;
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = listenUrls,
    ["arguments"] = argumentsToPass,
});
if (started.IsError == true)
{
    Console.WriteLine(started.Content.OfType<TextContentBlock>().Single().Text);
    Console.WriteLine("tool error: yes");
    return 1;
}

JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string[] boundUrls = startedServer
    .GetProperty("bound_urls")
    .EnumerateArray()
    .Select(url => url.GetString()!)
    .ToArray();
string httpUrl = boundUrls[0];
string ftpUrl = boundUrls[1];
string smtpUrl = boundUrls[2];
Console.WriteLine($"started {listenUrls.Count} listeners with: {string.Join(" ", serverArguments)}");

// The tests, with curl-mcp's curl tool: HTTP and FTP share the directory; SMTP takes the app's mail.
int messageCountBefore = await InboxMessageCountAsync();

string hello = await CurlAsync(["-fsS", "-u", "tester:secret", httpUrl + "hello.txt"]);
Console.WriteLine(hello.TrimEnd());

await CurlAsync(["-sS", "-u", "tester:secret", "-T", "-", ftpUrl + "upload.txt"], "uploaded over FTP\n");
string uploaded = await CurlAsync(["-fsS", "-u", "tester:secret", httpUrl + "upload.txt"]);
Console.WriteLine(uploaded.TrimEnd());

await CurlAsync(
    ["-sS", "-u", "app@example.com:secret", "--mail-from", "app@example.com", "--mail-rcpt", "app@example.com",
     "-T", "-", smtpUrl + "example.com"],
    "Subject: Ready\r\n\r\nThe environment is up.\r\n");
int messageCountAfter = await InboxMessageCountAsync();
Console.WriteLine($"stored: {messageCountAfter - messageCountBefore} more message in INBOX");
return 0;

// A line is a name, then a space, tab or "=", then a value: quoted, or up to a "#" comment.
static (string Name, string Value) ParseConfigLine(string line)
{
    int separatorIndex = line.IndexOfAny([' ', '\t', '=']);
    if (separatorIndex < 0)
    {
        return (line, "");
    }

    string name = line[..separatorIndex];
    string rest = line[separatorIndex..].TrimStart(' ', '\t', '=');
    if (rest.StartsWith('"'))
    {
        int closingQuoteIndex = rest.IndexOf('"', 1);
        return (name, rest[1..closingQuoteIndex]);
    }

    string valueBeforeComment = rest.Split('#')[0].Trim();
    return (name, valueBeforeComment);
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

// One curl command line; curl-mcp answers in text, as JSON. A failure stops the run.
async Task<string> CurlAsync(string[] curlArguments, string? standardInput = null)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments,
        ["stdin"] = standardInput,
    });
    JsonElement answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    if (exitCode != 0)
    {
        string errorText = answer.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
        Console.WriteLine($"curl exit {answer.GetProperty("exitCode")}: {errorText}");
        Environment.Exit(exitCode);
    }

    return answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
}

// The app's INBOX, read from the server's side; the directory keeps mail from earlier runs.
async Task<int> InboxMessageCountAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "app@example.com",
    });
    JsonElement inbox = listed.StructuredContent!.Value.GetProperty("mailboxes")[0];
    return inbox.GetProperty("message_count").GetInt32();
}
