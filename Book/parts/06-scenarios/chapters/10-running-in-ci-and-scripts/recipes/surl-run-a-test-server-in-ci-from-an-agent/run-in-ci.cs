// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs a CI job's tests against surl-mcp with curl-mcp, over the official MCP SDK:
// start HTTP and SMTP on free ports, report the bound URLs, run the tests, stop the server,
// and exit with a code the job can act on.
// Run: dotnet run run-in-ci.cs [-- pass|wrong-password|port-taken]
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args.Length > 0 ? args[0] : "pass";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// port-taken: something else already holds the HTTP port the run asks for.
using var portHolder = new TcpListener(IPAddress.Loopback, 0);
portHolder.Start();
int heldPort = ((IPEndPoint)portHolder.LocalEndpoint).Port;
string httpListenUrl = mode == "port-taken" ? $"http://127.0.0.1:{heldPort}" : "http://127.0.0.1:0";

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { httpListenUrl, "smtp://127.0.0.1:0" },
    ["arguments"] = new[] { "--mail-domain", "example.com", "--mailbox", "app@example.com:secret" },
    ["files"] = new Dictionary<string, string> { ["greeting.txt"] = "Welcome aboard.\n" },
});
JsonElement server = started.StructuredContent!.Value;

// A server that cannot start is a tool error carrying surl's exit code: fail the run with it.
if (started.IsError is true)
{
    int startExitCode = server.GetProperty("exit_code").GetInt32();
    Console.WriteLine($"server did not start: {server.GetProperty("exit_code_name").GetString()} ({startExitCode})");
    return startExitCode;
}

string serverId = server.GetProperty("server_id").GetString()!;
string httpUrl = server.GetProperty("bound_urls")[0].GetString()!;
string smtpUrl = server.GetProperty("bound_urls")[1].GetString()!;
Console.WriteLine($"HTTP_URL={httpUrl}");
Console.WriteLine($"SMTP_URL={smtpUrl}");

int runExitCode = 0;
try
{
    string password = mode == "wrong-password" ? "wrong" : "secret";
    runExitCode = await RunTestsAsync(password);
    int messageCount = await CountInboxMessagesAsync(shouldWaitForDelivery: runExitCode == 0);
    Console.WriteLine($"server stored {messageCount} message(s)");
}
finally
{
    bool hasStopFailed = await StopServerAndReportAsync();
    if (hasStopFailed && runExitCode == 0)
    {
        runExitCode = 1;
    }
}

return runExitCode;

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

// The tests, through curl-mcp's curl tool; the first failure ends them.
async Task<int> RunTestsAsync(string password)
{
    int fetchExitCode = await CurlAsync("fetch", "-fsS", "-o", "greeting.txt", httpUrl + "greeting.txt");
    if (fetchExitCode != 0)
    {
        return fetchExitCode;
    }

    return await CurlAsync("mail", "-sS", "--crlf", "-u", $"app@example.com:{password}", "--mail-from", "app@example.com",
        "--mail-rcpt", "app@example.com", "-T", "greeting.txt", smtpUrl + "example.com");
}

// What the server recorded: the messages in the mailbox the tests mailed. Delivery follows the
// accepted send a moment later, so after a passing run ask again until the message is in, for up to 10 s.
async Task<int> CountInboxMessagesAsync(bool shouldWaitForDelivery)
{
    var waited = Stopwatch.StartNew();
    while (true)
    {
        int messageCount = await ReadInboxMessageCountAsync();
        bool isDone = !shouldWaitForDelivery || messageCount > 0 || waited.Elapsed.TotalSeconds >= 10;
        if (isDone)
        {
            return messageCount;
        }

        await Task.Delay(100);
    }
}

async Task<int> ReadInboxMessageCountAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_mailboxes", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["owner"] = "app@example.com",
    });
    JsonElement inbox = listed.StructuredContent!.Value
        .GetProperty("mailboxes")
        .EnumerateArray()
        .Single(mailbox => mailbox.GetProperty("name").GetString() == "INBOX");
    return inbox.GetProperty("message_count").GetInt32();
}

// Stop the server whatever happened; then no server of this host is left running.
async Task<bool> StopServerAndReportAsync()
{
    CallToolResult stopped = await surl.CallToolAsync("stop_server", new Dictionary<string, object?> { ["server_id"] = serverId });
    CallToolResult listed = await surl.CallToolAsync("list_servers", new Dictionary<string, object?>());
    bool hasStopFailed = stopped.IsError is true;
    int serversLeft = listed.StructuredContent!.Value.GetProperty("servers").GetArrayLength();
    Console.WriteLine($"stop_server: tool error {hasStopFailed}; servers left: {serversLeft}");
    return hasStopFailed;
}

// One test: the curl tool with these arguments; prints and returns curl's exit code.
async Task<int> CurlAsync(string label, params string[] curlArguments)
{
    CallToolResult answer = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement root = JsonDocument.Parse(answer.Content.OfType<TextContentBlock>().Single().Text).RootElement;
    int exitCode = root.GetProperty("exitCode").GetInt32();
    Console.WriteLine($"{label}: curl exit {exitCode}");
    return exitCode;
}
