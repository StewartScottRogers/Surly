// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent joins two teams' names for one stream: surl-mcp runs NATS and MQTT on one bus with a topic
// map from the NATS subject orders.created to the MQTT topic shop/orders/new, and curl-mcp's curl tool
// plays each team's client.
// Run: dotnet run map-topics.cs -- <case>
//   forth     a NATS publish to orders.created, read back as the MQTT topic shop/orders/new (the default)
//   back      an MQTT publish to shop/orders/new, received by a NATS subscriber to orders.created
//   late      an MQTT publish kept by the bus, then a NATS subscriber that arrives after it
//   nomap     the same NATS publish with no map: where it lands
//   wildcard  a map whose NATS side holds a wildcard
//   locked    the map without --allow-anonymous: a NATS publish with no login
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "forth";
bool shouldAllowAnonymous = scenario != "locked";
bool shouldMapTheTwoNames = scenario != "nomap";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// NATS and MQTT on one bus, every publish kept for a later subscriber, the two names joined.
var serverArguments = new List<string> { "--topic", "#;retain" };
if (shouldAllowAnonymous)
{
    serverArguments.Add("--allow-anonymous");
}

if (shouldMapTheTwoNames)
{
    string topicMap = scenario == "wildcard"
        ? "nats:orders.*=mqtt:shop/orders/new"
        : "nats:orders.created=mqtt:shop/orders/new";
    serverArguments.AddRange(["--topic-map", topicMap]);
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "nats://127.0.0.1:0", "mqtt://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
if (started.IsError == true)
{
    JsonElement refusal = started.StructuredContent!.Value;
    int exitCode = refusal.GetProperty("exit_code").GetInt32();
    string firstLine = refusal.GetProperty("lines")[0].GetString()!;
    Console.WriteLine($"start_server refused, exit {exitCode}: {firstLine}");
    return 2;
}

JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string natsBaseUrl = boundUrls[0].GetString()!;
string mqttBaseUrl = boundUrls[1].GetString()!;

switch (scenario)
{
    case "forth" or "locked":
        bool wasPublished = await PublishOverNatsAndReadOverMqttAsync();
        if (!wasPublished)
        {
            return 1;
        }

        break;
    case "late":
        await PublishOverMqttThenSubscribeLateOverNatsAsync();
        break;
    case "nomap":
        await PublishOverNatsWithNoMapAsync();
        break;
    case "back":
        await PublishOverMqttUntilTheNatsSubscriberHasItAsync();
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

async Task<bool> PublishOverNatsAndReadOverMqttAsync()
{
    JsonElement published = await RunCurlAsync("-s", "-S", "-d", "paid", natsBaseUrl + "orders.created");
    int publishExitCode = ExitCode(published);
    if (publishExitCode != 0)
    {
        string errorText = published.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
        Console.WriteLine($"NATS publish refused: exit {publishExitCode}, {errorText}");
        return false;
    }

    // A NATS publish is not acknowledged: wait for the bus to keep it, then read it two ways.
    await WaitForTheBusToChangeAsync("shop/orders/new");
    Console.WriteLine($"retained on shop/orders/new: {await ReadRetainedTextAsync("shop/orders/new")}");

    JsonElement read = await RunCurlAsync("-s", "-S", mqttBaseUrl + "shop/orders/new");
    // The subscriber writes the topic's length in two bytes, the topic, then the payload.
    string written = StandardOutput(read);
    int topicLength = (written[0] << 8) | written[1];
    int payloadStart = 2 + topicLength;
    string topic = written[2..payloadStart];
    string payload = written[payloadStart..];
    Console.WriteLine($"MQTT subscriber, exit {ExitCode(read)}: topic {topic}, payload {payload}");
    return true;
}

async Task PublishOverMqttThenSubscribeLateOverNatsAsync()
{
    await RunCurlAsync("-s", "-S", "-d", "shipped", mqttBaseUrl + "shop/orders/new");
    await WaitForTheBusToChangeAsync("shop/orders/new");
    Console.WriteLine($"retained on shop/orders/new: {await ReadRetainedTextAsync("shop/orders/new")}");

    JsonElement missed = await RunCurlAsync("-s", "-S", "-m", "3", natsBaseUrl + "orders.created?count=1");
    string sent = StandardOutput(missed);
    string whatArrived = sent.Length > 0 ? sent.TrimEnd() : "(nothing)";
    Console.WriteLine($"late NATS subscriber, exit {ExitCode(missed)}: {whatArrived}");
}

async Task PublishOverNatsWithNoMapAsync()
{
    await RunCurlAsync("-s", "-S", "-d", "paid", natsBaseUrl + "orders.created");
    await WaitForTheBusToChangeAsync(topic: null);
    Console.WriteLine($"retained on orders/created: {await ReadRetainedTextAsync("orders/created")}");
    Console.WriteLine($"retained on shop/orders/new: {await ReadRetainedTextAsync("shop/orders/new")}");
}

// NATS keeps nothing for a late subscriber: start the subscriber, for one message, and publish
// over MQTT every half second until it has one, for at most ten seconds.
async Task PublishOverMqttUntilTheNatsSubscriberHasItAsync()
{
    Task<JsonElement> subscriber = RunCurlAsync("-s", "-S", "-m", "10", natsBaseUrl + "orders.created?count=1");
    for (int publishCount = 0; publishCount < 20; publishCount++)
    {
        if (subscriber.IsCompleted)
        {
            break;
        }

        await RunCurlAsync("-s", "-S", "-d", "shipped", mqttBaseUrl + "shop/orders/new");
        await Task.WhenAny(subscriber, Task.Delay(500));
    }

    JsonElement received = await subscriber;
    Console.Write($"NATS subscriber, exit {ExitCode(received)}: {StandardOutput(received)}");
}

// Waits, at most ten seconds, for the bus to keep a message: on the topic named, or on any topic.
async Task WaitForTheBusToChangeAsync(string? topic)
{
    var waitArguments = new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "bus",
    };
    if (topic is not null)
    {
        waitArguments["name"] = topic;
    }

    waitArguments["timeout_ms"] = 10_000;
    await surl.CallToolAsync("wait_for_event", waitArguments);
}

// The curl tool runs curl's own arguments and answers exitCode, standardOutput and standardError.
async Task<JsonElement> RunCurlAsync(params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

// read_retained_message reads the bus by its MQTT topic name: the text kept, or retained false.
async Task<string> ReadRetainedTextAsync(string topic)
{
    CallToolResult result = await surl.CallToolAsync("read_retained_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
    });
    JsonElement kept = result.StructuredContent!.Value;
    bool hasRetainedMessage = kept.TryGetProperty("text", out JsonElement text);
    if (!hasRetainedMessage)
    {
        return "(nothing)";
    }

    return text.GetString()!;
}

static int ExitCode(JsonElement answer) => answer.GetProperty("exitCode").GetInt32();

static string StandardOutput(JsonElement answer) => answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
