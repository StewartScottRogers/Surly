// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent collects syslog messages over TLS with surl-mcp and reads them back, while curl-mcp plays the program that
// logs, over the official MCP SDK. Run: dotnet run program.cs -- <case>
//   trusted         curl trusts the collector's certificate
//   untrusted       it does not
//   no-certificate  a collector started without one
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string ErrorTopic = "syslog/local0/error";
string scenario = args.Length > 0 ? args[0] : "trusted";

// Both hosts are confined to this folder, which holds server.pem and server.key.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The collector, over TLS on a free port, open to clients that have no certificate of their own.
string[] certificateArguments = scenario == "no-certificate" ? [] : ["--cert", "server.pem", "--key", "server.key"];
string[] serverArguments = ["--allow-anonymous", .. certificateArguments];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "syslogs://127.0.0.1:0" },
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

bool isSent = await SendMessageAsync("disk full");
CallToolResult log = isSent ? await WaitForLogAsync() : await ReadLogAsync();
if (log.IsError == true)
{
    Console.WriteLine($"read_log {ErrorTopic}: tool error, {TextOf(log)}");
    return 1;
}

foreach (JsonElement record in log.StructuredContent!.Value.GetProperty("records").EnumerateArray())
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

// The program that logs, played by the curl tool: --cacert is the certificate to trust and -d the text.
async Task<bool> SendMessageAsync(string text)
{
    string query = "facility=local0&severity=error&app=backup&host=web1&time=2026-12-25T10:00:00Z";
    string[] trustArguments = scenario == "untrusted" ? [] : ["--cacert", "server.pem"];
    string[] curlArguments = ["-s", "-S", .. trustArguments, "-d", text, $"{collectorUrl}?{query}"];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(TextOf(result));
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    Console.WriteLine($"curl: exit {exitCode}");
    return exitCode == 0;
}

// Syslog has no reply, so a sent message may not have arrived yet: read until it has, for at most ten seconds.
async Task<CallToolResult> WaitForLogAsync()
{
    using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    CallToolResult result = await ReadLogAsync();
    while (result.IsError == true)
    {
        await Task.Delay(100, patience.Token);
        result = await ReadLogAsync();
    }

    return result;
}

async Task<CallToolResult> ReadLogAsync() =>
    await surl.CallToolAsync("read_log", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = ErrorTopic,
    });

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
