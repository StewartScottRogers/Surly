// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent reads a short JSON spec of the servers a test needs, starts each one with surl-mcp,
// reports the URLs they bound, and checks each answers. If one will not start, it stops the ones
// it already started, so a half-built environment is never left running.
// Run: dotnet run build-from-spec.cs -- <spec.json>
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string specFile = args.Length > 0 ? args[0] : "environment.json";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// 1. Start each server the spec names, in order. Its fields are passed as start_server's arguments.
using JsonDocument spec = JsonDocument.Parse(File.ReadAllText(specFile));
var startedServers = new Dictionary<string, (string Id, string[] Urls)>();
foreach (JsonProperty serverSpec in spec.RootElement.GetProperty("servers").EnumerateObject())
{
    CallToolResult result = await StartServerAsync(serverSpec.Value);
    if (result.IsError == true)
    {
        Console.WriteLine($"{serverSpec.Name}: {result.Content.OfType<TextContentBlock>().Single().Text}");
        await StopEveryStartedServerAsync();
        return 1;
    }

    JsonElement answer = result.StructuredContent!.Value;
    string serverId = answer.GetProperty("server_id").GetString()!;
    string[] boundUrls = answer
        .GetProperty("bound_urls")
        .EnumerateArray()
        .Select(url => url.GetString()!)
        .ToArray();
    startedServers[serverSpec.Name] = (serverId, boundUrls);
}

// 2. The report: each server's name and the URLs it bound, for the test to read.
foreach ((string name, (_, string[] urls)) in startedServers)
{
    Console.WriteLine($"{name}: {string.Join(" ", urls)}");
}

// 3. A smoke check per server: fetch the web server's health file, mail ann, publish an event.
await CheckTheWebServerAsync(startedServers["web"].Urls[0]);
await CheckTheMailServerAsync(startedServers["mail"].Id, startedServers["mail"].Urls[0]);
await CheckTheEventsServerAsync(startedServers["events"].Id, startedServers["events"].Urls[0]);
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

async Task<CallToolResult> StartServerAsync(JsonElement serverFields)
{
    Dictionary<string, object?> startArguments = serverFields
        .EnumerateObject()
        .ToDictionary(field => field.Name, field => (object?)field.Value);
    return await surl.CallToolAsync("start_server", startArguments);
}

// All or nothing: stop what this spec started so far, and show that nothing is left running.
async Task StopEveryStartedServerAsync()
{
    foreach ((string name, (string serverId, _)) in startedServers)
    {
        await surl.CallToolAsync("stop_server", new Dictionary<string, object?> { ["server_id"] = serverId });
        Console.WriteLine($"stopped {name}");
    }

    CallToolResult listed = await surl.CallToolAsync("list_servers", new Dictionary<string, object?>());
    int runningCount = listed.StructuredContent!.Value.GetProperty("servers").GetArrayLength();
    Console.WriteLine($"left running: {runningCount}");
}

async Task CheckTheWebServerAsync(string webUrl)
{
    JsonElement health = await CurlAsync("transfer", new() { ["url"] = webUrl + "health.txt" });
    string healthText = health.GetProperty("body").GetProperty("content").GetString()!.Trim();
    Console.WriteLine($"web health.txt: {health.GetProperty("statusCode")} {healthText}");
}

async Task CheckTheMailServerAsync(string mailServerId, string smtpUrl)
{
    await CurlAsync("curl", new()
    {
        ["args"] = new[]
        {
            "-s", "--crlf", "-u", "app@example.com:apppass",
            "--mail-from", "app@example.com", "--mail-rcpt", "ann@example.com",
            "-T", "hello.eml", smtpUrl + "example.com",
        },
    });
    CallToolResult listed = await surl.CallToolAsync("list_messages", new Dictionary<string, object?>
    {
        ["server_id"] = mailServerId,
        ["owner"] = "ann@example.com",
        ["mailbox"] = "INBOX",
    });
    int messageCount = listed.StructuredContent!.Value.GetProperty("messages").GetArrayLength();
    Console.WriteLine($"mail to ann: {messageCount} in INBOX");
}

async Task CheckTheEventsServerAsync(string eventsServerId, string mqttUrl)
{
    await CurlAsync("curl", new() { ["args"] = new[] { "-s", "-u", "app:apppass", "-d", "ready", mqttUrl + "env/status" } });

    // An MQTT publish at QoS 0 is never acknowledged, so curl is done before the broker has kept it: wait for that.
    await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = eventsServerId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "bus",
        ["name"] = "env/status",
        ["timeout_ms"] = 10000,
    });
    CallToolResult retained = await surl.CallToolAsync("read_retained_message", new Dictionary<string, object?>
    {
        ["server_id"] = eventsServerId,
        ["topic"] = "env/status",
    });
    Console.WriteLine($"events env/status: {retained.StructuredContent!.Value.GetRawText()}");
}

// A curl-mcp tool; it answers in text, as JSON.
async Task<JsonElement> CurlAsync(string tool, Dictionary<string, object?> arguments)
{
    CallToolResult result = await curl.CallToolAsync(tool, arguments);
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
