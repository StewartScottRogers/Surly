// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent collects syslog messages with surl-mcp and reads them back, while curl-mcp plays the program that logs, over
// the official MCP SDK. Run: dotnet run program.cs -- <case>
//   udp             one message over UDP (the default)
//   tcp             the same over TCP
//   nothing-logged  a topic no message has reached
//   closed          a collector without --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string ErrorTopic = "syslog/local0/error";
string scenario = args.Length > 0 ? args[0] : "udp";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The collector, on a free port, over UDP and TCP. Nobody can log in over syslog.
string[] serverArguments = scenario == "closed" ? [] : ["--allow-anonymous"];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "syslog://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startAnswer = started.StructuredContent!.Value;
if (started.IsError == true)
{
    Console.WriteLine($"start_server: exit_code {startAnswer.GetProperty("exit_code")} ({startAnswer.GetProperty("exit_code_name")})");
    return 1;
}

string serverId = startAnswer.GetProperty("server_id").GetString()!;
string collectorUrl = startAnswer.GetProperty("bound_urls")[0].GetString()!;

if (scenario == "nothing-logged")
{
    CallToolResult missing = await ReadLogAsync(ErrorTopic);
    Console.WriteLine($"read_log {ErrorTopic}: tool error, {TextOf(missing)}");
    return 1;
}

await SendMessageAsync(transport: scenario, "disk full");
JsonElement log = await WaitForLogAsync(ErrorTopic);
foreach (JsonElement record in log.GetProperty("records").EnumerateArray())
{
    Console.WriteLine($"read_log {ErrorTopic}: {record.GetProperty("text").GetString()}");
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

// The program that logs, played by the curl tool: -d is the text, and the URL's query sets the rest of the message.
async Task SendMessageAsync(string transport, string text)
{
    string query = "facility=local0&severity=error&app=backup&host=web1&time=2026-12-25T10:00:00Z";
    string[] curlArguments = ["-s", "-S", "--syslog-transport", transport, "-d", text, $"{collectorUrl}?{query}"];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(TextOf(result));
    Console.WriteLine($"curl: exit {answer.RootElement.GetProperty("exitCode")}");
}

// Syslog has no reply, so a sent message may not have arrived yet: read until it has, for at most ten seconds.
async Task<JsonElement> WaitForLogAsync(string topic)
{
    using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    CallToolResult result = await ReadLogAsync(topic);
    while (result.IsError == true)
    {
        if (patience.IsCancellationRequested)
        {
            throw new TimeoutException($"Nothing was logged to {topic} in ten seconds.");
        }

        await Task.Delay(100);
        result = await ReadLogAsync(topic);
    }

    return result.StructuredContent!.Value;
}

async Task<CallToolResult> ReadLogAsync(string topic) =>
    await surl.CallToolAsync("read_log", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
    });

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
