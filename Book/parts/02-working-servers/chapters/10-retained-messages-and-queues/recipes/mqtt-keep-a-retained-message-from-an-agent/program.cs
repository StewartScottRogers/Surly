// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent keeps a retained reading on surl-mcp's MQTT broker, by seeding it with publish_message or by a
// client's publish under a declared topic, and reads it as a later subscriber would through curl-mcp, over the
// official MCP SDK. Run: dotnet run program.cs -- <case>
//   seed       seed a reading, a later subscriber reads it twice (the default)
//   filter     a client publishes under the declared filter, and a later subscriber reads it
//   replaced   a second publish to a topic replaces the first
//   topics     each topic keeps its own reading
//   outside    a topic outside the filter: a client's publish is not kept, a seeded one is
//   no-filter  a broker with no --topic: the same
//   clear      an empty message clears the topic
//   closed     a broker with no --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string KitchenTopic = "sensors/kitchen/temp";
const string HallTopic = "sensors/hall/temp";

string caseName = args.Length > 0 ? args[0] : "seed";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The broker: it keeps what is published under sensors/ and lets a client in with no login.
bool isOpenToAnonymousClients = caseName != "closed";
bool hasTopicFilter = caseName != "no-filter";
var brokerArguments = new List<string>();
if (isOpenToAnonymousClients)
{
    brokerArguments.Add("--allow-anonymous");
}

if (hasTopicFilter)
{
    brokerArguments.AddRange(["--topic", "sensors/#;retain"]);
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "mqtt://127.0.0.1:0" },
    ["arguments"] = brokerArguments,
});
JsonElement startedBroker = started.StructuredContent!.Value;
string serverId = startedBroker.GetProperty("server_id").GetString()!;
string brokerUrl = startedBroker.GetProperty("bound_urls")[0].GetString()!;
long lastSeenSequence = 0;

Task scenario = caseName switch
{
    "filter" => KeepAClientPublishUnderTheFilterAsync(),
    "replaced" => ReplaceAReadingAsync(),
    "topics" => KeepOneReadingPerTopicAsync(),
    "outside" => CompareClientPublishWithSeedAsync("lab/kitchen/temp"),
    "no-filter" => CompareClientPublishWithSeedAsync(KitchenTopic),
    "clear" => ClearWithAnEmptyMessageAsync(),
    "closed" => SeedThenSubscribeAsync(),
    _ => SeedThenSubscribeTwiceAsync(),
};
await scenario;
return 0;

async Task KeepAClientPublishUnderTheFilterAsync()
{
    await PublishAsClientAsync(KitchenTopic, "21.5");
    Console.WriteLine($"kept: {await DescribeRetainedMessageAsync(KitchenTopic)}");
    await SubscribeAndShowAsync(KitchenTopic);
}

async Task ReplaceAReadingAsync()
{
    await PublishAsClientAsync(KitchenTopic, "21.5");
    await PublishAsClientAsync(KitchenTopic, "22.0");
    await SubscribeAndShowAsync(KitchenTopic);
}

async Task KeepOneReadingPerTopicAsync()
{
    await PublishAsClientAsync(KitchenTopic, "22.0");
    await PublishAsClientAsync(HallTopic, "19.0");
    await SubscribeAndShowAsync(HallTopic);
    await SubscribeAndShowAsync(KitchenTopic);
}

async Task CompareClientPublishWithSeedAsync(string topic)
{
    await PublishAsClientAsync(topic, "21.5");
    Console.WriteLine($"client publish, kept: {await DescribeRetainedMessageAsync(topic)}");
    await SeedAsync(topic, "21.5");
    Console.WriteLine($"seeded, kept: {await DescribeRetainedMessageAsync(topic)}");
    await SubscribeAndShowAsync(topic);
}

async Task ClearWithAnEmptyMessageAsync()
{
    await PublishAsClientAsync(HallTopic, "19.0");
    await PublishAsClientAsync(HallTopic, "");
    await SubscribeAndShowAsync(HallTopic);
    Console.WriteLine($"kept: {await DescribeRetainedMessageAsync(HallTopic)}");
}

async Task SeedThenSubscribeAsync()
{
    await SeedAsync(KitchenTopic, "21.5");
    await SubscribeAndShowAsync(KitchenTopic);
}

async Task SeedThenSubscribeTwiceAsync()
{
    // The seed: retain true sets the flag itself, so no filter is needed to keep it.
    await SeedAsync(KitchenTopic, "21.5");
    await SubscribeAndShowAsync(KitchenTopic);
    // A second subscriber is sent it too: reading does not use it up.
    await SubscribeAndShowAsync(KitchenTopic);
    Console.WriteLine($"kept: {await DescribeRetainedMessageAsync(KitchenTopic)}");
}

// publish_message publishes as a client would, with no client and no login; retain keeps it as the topic's message.
async Task SeedAsync(string topic, string reading)
{
    await surl.CallToolAsync("publish_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
        ["payload"] = reading,
        ["retain"] = true,
    });
}

// A publish as a client makes it: curl sends it with the retain flag clear. It is not acknowledged, so curl can
// return before the broker has applied it; the broker records the end of the client's connection after, and
// that is what the agent waits for, with a bound, not a sleep.
async Task PublishAsClientAsync(string topic, string reading)
{
    await RunCurlAsync("-d", reading, brokerUrl + topic);
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_sequence"] = lastSeenSequence,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 10000,
    });
    JsonElement waitAnswer = waited.StructuredContent!.Value;
    JsonElement endedEvent = waitAnswer.TryGetProperty("event", out JsonElement wrappedEvent) ? wrappedEvent : waitAnswer;
    bool hasConnectionEnded = endedEvent.TryGetProperty("sequence", out JsonElement endedSequence);
    if (!hasConnectionEnded)
    {
        throw new TimeoutException("the broker did not end curl's connection in 10 s");
    }

    lastSeenSequence = endedSequence.GetInt64();
}

// A later subscriber: curl subscribes, and what comes back is the topic's two-byte length, the topic and the message.
async Task SubscribeAndShowAsync(string topic)
{
    JsonElement curlAnswer = await RunCurlAsync(brokerUrl + topic);
    int exitCode = curlAnswer.GetProperty("exitCode").GetInt32();
    if (exitCode != 0)
    {
        string errorMessage = curlAnswer.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
        Console.WriteLine($"{topic}: subscriber refused: exit {exitCode}, {errorMessage}");
        return;
    }

    string subscriberOutput = curlAnswer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"{topic}: subscriber reads {ReadingAfterTopic(subscriberOutput, topic)}");
}

// What the broker holds for a topic: read_retained_message answers topic, qos and text, or retained false, which is not an error.
async Task<string> DescribeRetainedMessageAsync(string topic)
{
    CallToolResult result = await surl.CallToolAsync("read_retained_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
    });
    JsonElement retainedMessage = result.StructuredContent!.Value;
    bool isNothingRetained = retainedMessage.TryGetProperty("retained", out JsonElement retained) && !retained.GetBoolean();
    if (isNothingRetained)
    {
        return "nothing";
    }

    string reading = retainedMessage.GetProperty("text").GetString()!;
    return $"{reading} at QoS {retainedMessage.GetProperty("qos")}";
}

// The curl tool runs curl's own arguments; -s keeps the progress meter out and -S puts an error message back.
async Task<JsonElement> RunCurlAsync(params string[] curlArguments)
{
    string[] silentButShowErrors = ["-s", "-S", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = silentButShowErrors,
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

// Nothing sent reads as nothing; otherwise the reading follows the two-byte length and the topic.
static string ReadingAfterTopic(string subscriberOutput, string topic)
{
    if (subscriberOutput.Length == 0)
    {
        return "nothing";
    }

    int readingStart = 2 + topic.Length;
    return subscriberOutput[readingStart..];
}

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
