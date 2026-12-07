// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent publishes on a surl MQTT broker through surl-mcp, reads back what the broker kept,
// and subscribes with curl through curl-mcp. Run: dotnet run publish.cs -- <case>
//   solution        a retained publish, read back with read_retained_message
//   not-retained    a publish without retain
//   empty-clears    a retained publish with an empty payload after a retained one
//   no-wildcards    a publish to sensors/+
//   client-refused  curl subscribing with no login
//   subscriber      curl subscribing on a broker started with --allow-anonymous
//   client-publish  curl publishing without retain, then read_retained_message
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

bool isBrokerOpen = scenario is "subscriber" or "client-publish";
JsonElement broker = await StartBrokerAsync(surl, isBrokerOpen);
string serverId = broker.GetProperty("server_id").GetString()!;
string brokerUrl = broker.GetProperty("bound_urls")[0].GetString()!;
if (isBrokerOpen)
{
    Console.WriteLine(broker.GetProperty("log_lines")[0].GetString());
}

switch (scenario)
{
    case "solution":
        await PublishRetainedThenReadAsync(surl, serverId);
        break;
    case "not-retained":
        await PublishUnretainedThenReadAsync(surl, serverId);
        break;
    case "empty-clears":
        await ClearRetainedThenReadAsync(surl, serverId);
        break;
    case "no-wildcards":
        await PublishToWildcardAsync(surl, serverId);
        break;
    case "client-refused":
    case "subscriber":
        await PublishRetainedThenSubscribeAsync(surl, curl, serverId, brokerUrl);
        break;
    case "client-publish":
        await PublishWithCurlThenReadAsync(surl, curl, serverId, brokerUrl);
        break;
    default:
        Console.Error.WriteLine($"unknown case {scenario}");
        return 2;
}

return 0;

static async Task<McpClient> StartHostAsync(string command, string rootVariable, string rootFolder)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

// An MQTT broker on a free port. With no accounts it lets no client in, unless --allow-anonymous.
static async Task<JsonElement> StartBrokerAsync(McpClient surl, bool isBrokerOpen)
{
    string[] brokerOptions = isBrokerOpen ? ["--allow-anonymous"] : [];
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "mqtt://127.0.0.1:0" },
        ["arguments"] = brokerOptions,
    });
    return started.StructuredContent!.Value;
}

static async Task PublishRetainedThenReadAsync(McpClient surl, string serverId)
{
    await PublishAsync(surl, serverId, "sensors/1", "21.5", shouldRetain: true);
    await ReadRetainedAsync(surl, serverId, "sensors/1");
}

static async Task PublishUnretainedThenReadAsync(McpClient surl, string serverId)
{
    await PublishAsync(surl, serverId, "sensors/2", "19.0", shouldRetain: false);
    await ReadRetainedAsync(surl, serverId, "sensors/2");
}

static async Task ClearRetainedThenReadAsync(McpClient surl, string serverId)
{
    await PublishAsync(surl, serverId, "sensors/1", "21.5", shouldRetain: true);
    await PublishAsync(surl, serverId, "sensors/1", "", shouldRetain: true);
    await ReadRetainedAsync(surl, serverId, "sensors/1");
}

static async Task PublishToWildcardAsync(McpClient surl, string serverId)
{
    await PublishAsync(surl, serverId, "sensors/+", "0", shouldRetain: false);
}

static async Task PublishRetainedThenSubscribeAsync(McpClient surl, McpClient curl, string serverId, string brokerUrl)
{
    await PublishAsync(surl, serverId, "sensors/1", "21.5", shouldRetain: true);
    await CurlAsync(curl, brokerUrl + "sensors/1");
}

static async Task PublishWithCurlThenReadAsync(McpClient surl, McpClient curl, string serverId, string brokerUrl)
{
    await CurlAsync(curl, "-d", "22.0", brokerUrl + "sensors/3");
    await ReadRetainedAsync(surl, serverId, "sensors/3");
}

// publish_message answers {"published":true}, or is a tool error that says why not.
static async Task PublishAsync(McpClient surl, string serverId, string topic, string payload, bool shouldRetain)
{
    var publishArguments = new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
        ["payload"] = payload,
        ["retain"] = shouldRetain,
    };
    CallToolResult result = await surl.CallToolAsync("publish_message", publishArguments);
    Report("publish_message " + topic, result);
}

// read_retained_message answers the message the broker kept for a topic, or {"retained":false}.
static async Task ReadRetainedAsync(McpClient surl, string serverId, string topic)
{
    var readArguments = new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
    };
    CallToolResult result = await surl.CallToolAsync("read_retained_message", readArguments);
    Report("read_retained_message " + topic, result);
}

static void Report(string toolCall, CallToolResult result)
{
    if (result.IsError == true)
    {
        Console.WriteLine($"{toolCall}: error: {ReadText(result)}");
        return;
    }

    Console.WriteLine($"{toolCall}: {result.StructuredContent!.Value.GetRawText()}");
}

// The curl tool runs curl's own arguments. With an mqtt: URL and no -d, it subscribes to the
// topic in the path; with -d, it publishes. -s keeps the progress meter out of the answer.
static async Task CurlAsync(McpClient curl, params string[] curlArguments)
{
    var toolArguments = new Dictionary<string, object?> { ["args"] = curlArguments.Prepend("-s").ToArray() };
    CallToolResult result = await curl.CallToolAsync("curl", toolArguments);
    using JsonDocument answer = JsonDocument.Parse(ReadText(result));
    JsonElement output = answer.RootElement.GetProperty("standardOutput").GetProperty("content");
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    Console.WriteLine($"curl exit {exitCode}, output {output.GetRawText()}");
}

static string ReadText(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
