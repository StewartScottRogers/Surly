// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent has a device publish its last state to surl-mcp's MQTT 5 broker, then reads the retained message back
// with its QoS, over the official MCP SDK. Run: dotnet run program.cs -- <case>
//   device     the device publishes on, then off; the agent reads the retained message (the default)
//   seeded     the agent seeds a retained message itself, and a client's publish outside the filter is not kept
//   clear      an empty message clears the topic
//   binary     a payload that is not text
//   nothing    a topic never published to, and a topic outside the filter
//   qos        a topic filter with a QoS cap of 0
//   closed     a broker with no --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "device";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// An MQTT 5 broker that keeps what is published under devices/ and ends a subscription once it has sent what it keeps.
string topicFilter = scenario == "qos" ? "devices/#;retain;qos=0" : "devices/#;retain";
var serverArguments = new List<string> { "--topic", topicFilter, "--mqtt5-disconnect-after-retained" };
bool shouldAllowAnonymous = scenario != "closed";
if (shouldAllowAnonymous)
{
    serverArguments.Add("--allow-anonymous");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "mqtt5://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string brokerUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
long lastSequence = 0;

switch (scenario)
{
    case "seeded":
        // The agent's own publish sets RETAIN, so the broker keeps it with no filter to name the topic.
        await SeedRetainedTextAsync("lab/lamp/state", "on");
        await ReadRetainedAsync("lab/lamp/state");
        await RunCurlAsync("-d", "off", brokerUrl + "lab/pump/state");
        await ReadRetainedAsync("lab/pump/state");
        break;
    case "clear":
        await RunCurlAsync("-d", "on", brokerUrl + "devices/lamp/state");
        await RunCurlAsync("-d", "", brokerUrl + "devices/lamp/state");
        await ReadRetainedAsync("devices/lamp/state");
        break;
    case "binary":
        await SeedRetainedBytesAsync("devices/lamp/state", "AP8B");
        await ReadRetainedAsync("devices/lamp/state");
        break;
    case "nothing":
        await ReadRetainedAsync("devices/lamp/state");
        await RunCurlAsync("-d", "on", brokerUrl + "lab/lamp/state");
        await ReadRetainedAsync("lab/lamp/state");
        break;
    case "closed":
        await RunCurlAsync("-d", "on", brokerUrl + "devices/lamp/state");
        await ReadRetainedAsync("devices/lamp/state");
        break;
    default:
        // The device: curl publishes at QoS 1, twice; the broker keeps the last.
        await RunCurlAsync("-d", "on", brokerUrl + "devices/lamp/state");
        await RunCurlAsync("-d", "off", brokerUrl + "devices/lamp/state");
        await ReadRetainedAsync("devices/lamp/state");
        // Reading does not drop it: a second read answers the same.
        await ReadRetainedAsync("devices/lamp/state");
        // And a client that subscribes later is sent the same message.
        await RunCurlAsync(brokerUrl + "devices/lamp/state");
        break;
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

Task SeedRetainedTextAsync(string topic, string text) => PublishRetainedAsync(topic, "payload", text);

Task SeedRetainedBytesAsync(string topic, string payloadBase64) => PublishRetainedAsync(topic, "payload_base64", payloadBase64);

// publish_message publishes as a client would, with no client and no login; retain keeps it as the topic's message.
async Task PublishRetainedAsync(string topic, string payloadParameter, string payload)
{
    await surl.CallToolAsync("publish_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
        ["retain"] = true,
        [payloadParameter] = payload,
    });
}

// read_retained_message answers topic, qos and text (or base64 when the payload is not text), or retained false, which is not an error.
async Task ReadRetainedAsync(string topic)
{
    CallToolResult result = await surl.CallToolAsync("read_retained_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
    });
    JsonElement kept = result.StructuredContent!.Value;
    bool isNothingRetained = kept.TryGetProperty("retained", out JsonElement retained) && !retained.GetBoolean();
    if (isNothingRetained)
    {
        Console.WriteLine($"{topic}: nothing retained");
        return;
    }

    string payloadShown = kept.TryGetProperty("text", out JsonElement text)
        ? $"text {text}"
        : $"base64 {kept.GetProperty("base64")}";
    Console.WriteLine($"{topic}: {payloadShown}, qos {kept.GetProperty("qos")}");
}

// The curl tool runs curl's own arguments; -s keeps the progress meter out and -S puts an error message back.
async Task RunCurlAsync(params string[] curlArguments)
{
    string[] allArguments = ["-s", "-S", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = allArguments,
    });
    JsonElement answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;
    string output = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string error = answer.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
    string outputShown = output == "" ? "" : $", {output}";
    string errorShown = error == "" ? "" : $" ({error})";
    Console.WriteLine($"curl {DescribeCurlAction(curlArguments)}: exit {answer.GetProperty("exitCode")}{outputShown}{errorShown}");

    await WaitForConnectionToEndAsync();
}

static string DescribeCurlAction(string[] curlArguments)
{
    bool isPublish = curlArguments[0] == "-d";
    if (!isPublish)
    {
        return "subscribe";
    }

    string message = curlArguments[1];
    string messageShown = message == "" ? "an empty message" : message;
    return $"publish {messageShown}";
}

// A QoS 0 publish is not acknowledged, so curl can return before the broker has kept it. The broker
// records the end of each client's connection, after what it sent is applied: wait for that, not a sleep.
async Task WaitForConnectionToEndAsync()
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_sequence"] = lastSequence,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 10_000,
    });
    JsonElement found = waited.StructuredContent!.Value;
    JsonElement ended = found.TryGetProperty("event", out JsonElement endedEvent) ? endedEvent : found;
    if (!ended.TryGetProperty("sequence", out JsonElement sequence))
    {
        throw new TimeoutException("the broker did not end curl's connection in 10 s");
    }

    lastSequence = sequence.GetInt64();
}
