// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent triggers an app that mails a little later, then waits on surl-mcp's wait_for_event for the
// delivery instead of polling the mailbox. The app is played by a task that sleeps, then sends with
// curl-mcp's curl tool.
// Run: dotnet run wait-for-mail.cs -- <case>
//   right      the app mails ann after 2 s; the agent waits at most 10 s (the default)
//   too-late   the app mails ann after 4 s; the agent waits at most 1 s, then waits again
//   elsewhere  the app mails bob instead; the agent waits at most 3 s for mail to ann
//   already    the app has mailed ann before the agent starts to wait
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "right";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// SMTP for the app, example.com, three mailboxes.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "smtp://127.0.0.1:0" },
    ["arguments"] = new[]
    {
        "--mail-domain", "example.com",
        "--mailbox", "app@example.com:apppass",
        "--mailbox", "ann@example.com:annpass",
        "--mailbox", "bob@example.com:bobpass",
    },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string smtpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// The agent triggers the app, which mails some time later.
(int sendDelayMilliseconds, string recipient, int timeoutMilliseconds) = scenario switch
{
    "too-late" => (4000, "ann@example.com", 1000),
    "elsewhere" => (0, "bob@example.com", 3000),
    "already" => (0, "ann@example.com", 10000),
    _ => (2000, "ann@example.com", 10000),
};
Task app = RunTheAppAsync(sendDelayMilliseconds, recipient);
if (scenario == "already")
{
    await app;
}

// Wait for the mail store to deliver to ann, at most timeoutMilliseconds.
var clock = Stopwatch.StartNew();
JsonElement waitAnswer = await WaitForMailToAnnAsync(timeoutMilliseconds);
long elapsedMilliseconds = clock.ElapsedMilliseconds;

bool didTheWaitTimeOut = waitAnswer.TryGetProperty("timed_out", out _);
if (didTheWaitTimeOut)
{
    await ReportTheTimeoutAsync();
    return 1;
}

JsonElement mailEvent = waitAnswer.GetProperty("event");
Console.WriteLine($"wait_for_event: {mailEvent.GetProperty("kind")} {mailEvent.GetProperty("change")} {mailEvent.GetProperty("name")}");
ReportHowSoonTheWaitReturned();
await app;
return 0;

async Task ReportTheTimeoutAsync()
{
    bool waitedTheWholeTimeout = elapsedMilliseconds >= timeoutMilliseconds;
    Console.WriteLine($"wait_for_event: {waitAnswer.GetRawText()}, after at least {timeoutMilliseconds} ms: {waitedTheWholeTimeout}");
    await app;
    if (scenario != "too-late")
    {
        return;
    }

    // The event is kept, so a second wait returns it, whenever it is called.
    JsonElement secondWaitAnswer = await WaitForMailToAnnAsync(10000);
    Console.WriteLine($"second wait: {secondWaitAnswer.GetProperty("event").GetProperty("name")}");
}

void ReportHowSoonTheWaitReturned()
{
    if (scenario == "already")
    {
        bool returnedAtOnce = elapsedMilliseconds < 1000;
        Console.WriteLine($"returned at once: {returnedAtOnce}");
        return;
    }

    bool returnedAfterTheSendAndBeforeTheTimeout =
        elapsedMilliseconds >= sendDelayMilliseconds && elapsedMilliseconds < timeoutMilliseconds;
    Console.WriteLine($"returned once the app had sent, before the timeout: {returnedAfterTheSendAndBeforeTheTimeout}");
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

async Task<JsonElement> WaitForMailToAnnAsync(int timeout)
{
    CallToolResult result = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "mail",
        ["name"] = "ann@example.com",
        ["timeout_ms"] = timeout,
    });
    return result.StructuredContent!.Value;
}

// The app under test: after a delay, one mail sent with the curl tool.
async Task RunTheAppAsync(int sendDelay, string mailRecipient)
{
    await Task.Delay(sendDelay);
    await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[]
        {
            "-s", "--crlf", "-u", "app@example.com:apppass",
            "--mail-from", "app@example.com", "--mail-rcpt", mailRecipient,
            "-T", "receipt.eml", smtpUrl + "example.com",
        },
    });
}
