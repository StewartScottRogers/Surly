// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent reads a topic's retained message from an MQTT broker two ways: from the store, with
// surl-mcp's read_retained_message, and as a subscriber, with curl-mcp's curl tool.
// Run: dotnet run program.cs -- <case>
//   solution       publish_message with retain; read_retained_message and a curl subscribe agree
//   binary         a payload that is not text, as payload_base64
//   large          a payload of 100,000 bytes
//   rooms          one message per room, read with a wildcard
//   replaced       a second publish_message on the topic
//   nothing        a topic with no message
//   cleared        an empty payload takes the message away
//   not-retained   publish_message with retain false
//   curl-publish   curl publishes on the topic: wait for the broker, then read the store
//   closed         a broker with no --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

bool isBrokerClosed = scenario == "closed";
JsonElement broker = await StartBrokerAsync(surl, isBrokerClosed);
string serverId = broker.GetProperty("server_id").GetString()!;
string brokerUrl = broker.GetProperty("bound_urls")[0].GetString()!;
var session = new BrokerSession(surl, curl, serverId, brokerUrl, "devices/lamp/state");

switch (scenario)
{
    case "solution":
        await PublishThenCompareAsync(session, "{\"on\":true}", shouldRetain: true);
        break;
    case "binary":
        await PublishBinaryThenCompareAsync(session);
        break;
    case "large":
        await PublishLargeThenCompareAsync(session);
        break;
    case "rooms":
        await PublishRoomsThenSubscribeToAllAsync(session);
        break;
    case "replaced":
        await PublishTwiceThenCompareAsync(session, "on", "off");
        break;
    case "nothing":
        await CompareStoreAndSubscriberAsync(session);
        break;
    case "cleared":
        await PublishTwiceThenCompareAsync(session, "on", "");
        break;
    case "not-retained":
        await PublishThenCompareAsync(session, "on", shouldRetain: false);
        break;
    case "curl-publish":
        await PublishWithCurlThenReadStoreAsync(session);
        break;
    case "closed":
        await PublishThenCompareAsync(session, "on", shouldRetain: true);
        break;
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

// surl-mcp: an MQTT broker on a free port. --allow-anonymous lets a client connect with no user name;
// it is a loosening, and the broker warns of it in log_lines. No --topic filter: nothing needs one.
static async Task<JsonElement> StartBrokerAsync(McpClient surl, bool isBrokerClosed)
{
    string[] brokerOptions = isBrokerClosed ? [] : ["--allow-anonymous"];
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "mqtt://127.0.0.1:0" },
        ["arguments"] = brokerOptions,
    });
    return started.StructuredContent!.Value;
}

static async Task CompareStoreAndSubscriberAsync(BrokerSession session)
{
    Console.WriteLine("store: " + await session.ReadStoreAsync());
    Console.WriteLine("subscriber: " + await session.SubscribeAsync());
}

static async Task PublishThenCompareAsync(BrokerSession session, string payload, bool shouldRetain)
{
    await session.PublishAsync(payload, shouldRetain);
    await CompareStoreAndSubscriberAsync(session);
}

static async Task PublishTwiceThenCompareAsync(BrokerSession session, string firstPayload, string secondPayload)
{
    await session.PublishAsync(firstPayload, shouldRetain: true);
    await session.PublishAsync(secondPayload, shouldRetain: true);
    await CompareStoreAndSubscriberAsync(session);
}

static async Task PublishBinaryThenCompareAsync(BrokerSession session)
{
    string payloadBase64 = Convert.ToBase64String([0x00, 0xFF, 0x10, 0x80]);
    await session.PublishAsync(payloadBase64, shouldRetain: true, isBase64: true);
    await CompareStoreAndSubscriberAsync(session);
}

static async Task PublishLargeThenCompareAsync(BrokerSession session)
{
    byte[] largePayload = new byte[100_000];
    new Random(5).NextBytes(largePayload);
    await session.PublishAsync(Convert.ToBase64String(largePayload), shouldRetain: true, isBase64: true);

    JsonElement kept = await session.ReadRetainedAsync();
    byte[] storedPayload = Convert.FromBase64String(kept.GetProperty("base64").GetString()!);
    Console.WriteLine($"store identical: {storedPayload.SequenceEqual(largePayload)}");

    CurlAnswer answer = await session.CurlAsync("-s", "-S", session.TopicUrl);
    int topicPrefixLength = 2 + session.Topic.Length;
    byte[] receivedPayload = Convert.FromBase64String(answer.Output)[topicPrefixLength..];
    bool isIdentical = receivedPayload.SequenceEqual(largePayload);
    Console.WriteLine($"subscriber: exit {answer.ExitCode}, {receivedPayload.Length} bytes, identical: {isIdentical}");
}

static async Task PublishRoomsThenSubscribeToAllAsync(BrokerSession session)
{
    await session.PublishAsync("21.5", shouldRetain: true, otherTopic: "home/kitchen/temp");
    await session.PublishAsync("19.0", shouldRetain: true, otherTopic: "home/hall/temp");
    await session.PublishAsync("12.5", shouldRetain: true, otherTopic: "home/cellar/temp");

    // A # in the URL is a fragment, so the filter is written %23.
    CurlAnswer answer = await session.CurlAsync("-s", "-S", $"{session.BrokerUrl}home/%23");
    string roomMessages = answer.Output;
    Console.WriteLine($"subscriber: {roomMessages.Length} bytes");
    foreach (string roomTopic in new[] { "home/cellar/temp", "home/hall/temp", "home/kitchen/temp" })
    {
        Console.WriteLine($"{roomTopic}: {roomMessages.Contains(roomTopic)}");
    }
}

static async Task PublishWithCurlThenReadStoreAsync(BrokerSession session)
{
    await session.PublishAsync("on", shouldRetain: true);

    // A client's publish has the retain flag clear, and QoS 0 is not acknowledged: curl returns before
    // the broker has dealt with it. Wait for the broker's record of the exchange, then read the store.
    CurlAnswer published = await session.CurlAsync("-s", "-S", "-d", "off", session.TopicUrl);
    Console.WriteLine("curl publish: exit " + published.ExitCode);
    Console.WriteLine("store: " + await session.ReadStoreAsync());
}

record CurlAnswer(int ExitCode, string Output, string Error, bool IsBase64);

// The broker as the agent drives it, on one topic, with the sequence number of the last event it has seen.
sealed class BrokerSession(McpClient surl, McpClient curl, string serverId, string brokerUrl, string topic)
{
    private long lastSequence = 0;

    public string BrokerUrl => brokerUrl;

    public string Topic => topic;

    public string TopicUrl => $"{brokerUrl}{topic}";

    // surl-mcp's publish_message: the call sets RETAIN itself when retain is true, so the message is kept
    // with no client, no login and no filter, and is kept by the time the tool answers.
    public async Task PublishAsync(string payload, bool shouldRetain, bool isBase64 = false, string? otherTopic = null)
    {
        var publishArguments = new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["topic"] = otherTopic ?? Topic,
            ["retain"] = shouldRetain,
        };
        string payloadKey = isBase64 ? "payload_base64" : "payload";
        publishArguments[payloadKey] = payload;
        CallToolResult result = await surl.CallToolAsync("publish_message", publishArguments);
        if (result.IsError == true)
        {
            IEnumerable<string> errorTexts = result.Content
                .OfType<TextContentBlock>()
                .Select(block => block.Text);
            throw new InvalidOperationException(string.Join(" ", errorTexts));
        }
    }

    public async Task<JsonElement> ReadRetainedAsync()
    {
        var readArguments = new Dictionary<string, object?> { ["server_id"] = serverId, ["topic"] = Topic };
        CallToolResult result = await surl.CallToolAsync("read_retained_message", readArguments);
        return result.StructuredContent!.Value;
    }

    // read_retained_message: the store, with no client and no grants. text for a UTF-8 payload, base64
    // for any other, and {"retained": false} (not a tool error) when nothing is kept.
    public async Task<string> ReadStoreAsync()
    {
        JsonElement kept = await ReadRetainedAsync();
        bool isNothingKept = kept.TryGetProperty("retained", out JsonElement retained) && !retained.GetBoolean();
        if (isNothingKept)
        {
            return "nothing kept";
        }

        string payloadDescription = DescribeKeptPayload(kept);
        return $"{payloadDescription}, QoS {kept.GetProperty("qos").GetInt32()}";
    }

    // curl-mcp as a subscriber: curl with no -d subscribes, and the broker ends the subscribe itself once it
    // has sent what is kept. The answer is the topic's two-byte length, the topic and the payload.
    public async Task<string> SubscribeAsync()
    {
        CurlAnswer answer = await CurlAsync("-s", "-S", TopicUrl);
        if (answer.ExitCode != 0)
        {
            return $"curl exit {answer.ExitCode}, {answer.Error.Trim()}";
        }

        byte[] received = answer.IsBase64 ? Convert.FromBase64String(answer.Output) : Encoding.UTF8.GetBytes(answer.Output);
        if (received.Length == 0)
        {
            return "nothing sent";
        }

        bool startsWithTopicLength = received[0] == 0 && received[1] == Topic.Length;
        if (!startsWithTopicLength)
        {
            return "unexpected answer";
        }

        string receivedTopic = Encoding.ASCII.GetString(received, 2, Topic.Length);
        byte[] payload = received[(2 + Topic.Length)..];
        string payloadDescription = answer.IsBase64 ? "hex " + Convert.ToHexString(payload) : Encoding.UTF8.GetString(payload);
        return $"topic {receivedTopic}, payload {payloadDescription}";
    }

    // One curl call, then wait for the broker to end the client's connection: the exchange ends after it has
    // applied what the client sent. after_sequence moves on with each one.
    public async Task<CurlAnswer> CurlAsync(params string[] curlArguments)
    {
        CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
        string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
        JsonElement answer = JsonDocument.Parse(answerText).RootElement;
        JsonElement standardOutput = answer.GetProperty("standardOutput");
        lastSequence = await WaitForExchangeEndAsync();

        return new CurlAnswer(
            answer.GetProperty("exitCode").GetInt32(),
            standardOutput.GetProperty("content").GetString() ?? "",
            answer.GetProperty("standardError").GetProperty("content").GetString() ?? "",
            standardOutput.GetProperty("isBase64").GetBoolean());
    }

    private async Task<long> WaitForExchangeEndAsync()
    {
        CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["after_sequence"] = lastSequence,
            ["kinds"] = new[] { "exchange_ended" },
            ["timeout_ms"] = 10000,
        });
        JsonElement waitAnswer = waited.StructuredContent!.Value;
        JsonElement endedEvent = waitAnswer.TryGetProperty("event", out JsonElement innerEvent) ? innerEvent : waitAnswer;
        if (!endedEvent.TryGetProperty("sequence", out JsonElement sequence))
        {
            throw new TimeoutException("the broker did not end curl's connection in 10 s");
        }

        return sequence.GetInt64();
    }

    private static string DescribeKeptPayload(JsonElement kept)
    {
        if (kept.TryGetProperty("text", out JsonElement text))
        {
            return $"text {text.GetString()}";
        }

        return $"base64 {kept.GetProperty("base64").GetString()}";
    }
}
