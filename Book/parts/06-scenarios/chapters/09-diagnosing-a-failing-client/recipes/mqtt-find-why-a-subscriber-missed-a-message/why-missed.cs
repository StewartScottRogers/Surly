// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Sensors publish readings and dashboards subscribe later, all through curl-mcp's curl tool against a surl-mcp MQTT
// broker with grants and a retain filter. For each reading a dashboard missed, the agent checks the subscriber's
// SUBSCRIBE and SUBACK, the retained message, the bus events for the topic and the publisher's PUBLISH, and says why.
// Run: dotnet run why-missed.cs [no-plaintext]   (no-plaintext: a broker without --allow-plaintext-auth, one publish)
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const int ConnackType = 2;
const int PublishType = 3;
const int SubscribeType = 8;
const int SubackType = 9;
const int SubackRefused = 0x80;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string here = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", here);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", here);

bool isPlaintextAuthAllowed = args.Length == 0 || args[0] != "no-plaintext";

// The broker: temperatures are retained; sensor1 may publish on line 1 only; dash may subscribe to the plant; guest to nothing.
var brokerArguments = new List<string> { "--user", "sensor1:s1pass", "--user", "dash:dashpass", "--user", "guest:guestpass" };
if (isPlaintextAuthAllowed)
{
    brokerArguments.Add("--allow-plaintext-auth");
}

brokerArguments.AddRange(["--topic", "plant/+/temp;retain", "--topic-access", "plant/line1/#=sensor1:pub", "--topic-access", "plant/#=dash:sub"]);
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "mqtt://127.0.0.1:0" },
    ["arguments"] = brokerArguments.ToArray(),
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string brokerUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
long lastSequence = 0;

if (!isPlaintextAuthAllowed)
{
    // Without --allow-plaintext-auth a password over mqtt:// is refused unchecked: CONNACK return code 5.
    (JsonElement refused, long exchangeId) = await RunClientAsync("sensor1:s1pass", "plant/line1/temp", "21.5");
    Packet connack = PacketsOf(await GetExchangeAsync(exchangeId)).First(packet => packet.Type == ConnackType);
    string curlError = refused.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    Console.WriteLine($"sensor1 publishing: curl exit {refused.GetProperty("exitCode")}, {curlError}; CONNACK return code {connack.Body[1]}");
    return 0;
}

// The sensor publishes three readings; each publish is one connection. Then the dashboards subscribe.
await RunClientAsync("sensor1:s1pass", "plant/line1/temp", "21.5");
await RunClientAsync("sensor1:s1pass", "plant/line2/temp", "19.0");
await RunClientAsync("sensor1:s1pass", "plant/line1/humidity", "40");
await DiagnoseMissedReadingAsync("plant/line1/temp", "dash:dashpass", "plant/line1/temp");
await DiagnoseMissedReadingAsync("plant/line2/temp", "dash:dashpass", "plant/line2/temp");
await DiagnoseMissedReadingAsync("plant/line1/humidity", "dash:dashpass", "plant/line1/humidity");
await DiagnoseMissedReadingAsync("plant/line1/temp", "guest:guestpass", "plant/line1/temp");
await DiagnoseMissedReadingAsync("plant/line1/temp", "dash:dashpass", "plant/line1/tmp");
return 0;

// One curl call: a publish with -d, else a subscribe. Waits (at most 10 s) for its exchange to end and returns
// curl's answer and the exchange's id.
async Task<(JsonElement CurlAnswer, long ExchangeId)> RunClientAsync(string login, string topic, string? payload)
{
    string[] curlArguments = payload is null
        ? ["-s", "-S", "-m", "10", "-u", login, brokerUrl + topic]
        : ["-s", "-S", "-m", "10", "-u", login, "-d", payload, brokerUrl + topic];
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = ran.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement curlAnswer = JsonDocument.Parse(answerText).RootElement.Clone();

    CallToolResult ended = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["after_sequence"] = lastSequence,
        ["timeout_ms"] = 10000,
    });
    JsonElement endEvent = ended.StructuredContent!.Value.GetProperty("event");
    lastSequence = endEvent.GetProperty("sequence").GetInt64();
    return (curlAnswer, endEvent.GetProperty("exchange_id").GetInt64());
}

// The diagnosis for one reading a subscriber expected on `expectedTopic`.
async Task DiagnoseMissedReadingAsync(string expectedTopic, string login, string filter)
{
    string accountName = login.Split(':')[0];
    (JsonElement curlAnswer, long subscriberExchangeId) = await RunClientAsync(login, filter, null);
    int receivedByteCount = curlAnswer.GetProperty("standardOutput").GetProperty("totalBytes").GetInt32();
    string curlError = curlAnswer.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    string errorSuffix = curlError == "" ? "" : ", " + curlError;
    Console.WriteLine($"{accountName} on {filter}: curl exit {curlAnswer.GetProperty("exitCode")}, {receivedByteCount} bytes{errorSuffix}");

    // 1. The subscriber's side: what it asked for and what the broker granted (SUBACK 0x80 is a refusal).
    List<Packet> subscriberPackets = PacketsOf(await GetExchangeAsync(subscriberExchangeId));
    Packet? subscribe = subscriberPackets.LastOrDefault(packet => packet is { Type: SubscribeType, Direction: "received" });
    Packet? suback = subscriberPackets.LastOrDefault(packet => packet is { Type: SubackType, Direction: "sent" });
    string subscribedFilter = subscribe is null ? "" : TopicAt(subscribe.Body, 2);
    int grantedCode = suback is null ? -1 : suback.Body[2];
    Console.WriteLine($"  SUBSCRIBE {subscribedFilter}, SUBACK 0x{grantedCode:X2}");
    if (grantedCode == SubackRefused)
    {
        Console.WriteLine($"  why: the subscribe was refused; {accountName} may not subscribe to {subscribedFilter}");
        return;
    }

    // 2. The store: is a message kept on the topic it expected?
    CallToolResult retained = await surl.CallToolAsync("read_retained_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = expectedTopic,
    });
    bool hasRetainedMessage = retained.StructuredContent!.Value.TryGetProperty("text", out JsonElement retainedText);
    string retainedDescription = hasRetainedMessage ? retainedText.GetString()! : "nothing";
    Console.WriteLine($"  retained on {expectedTopic}: {retainedDescription}");
    if (subscribedFilter != expectedTopic && hasRetainedMessage)
    {
        Console.WriteLine($"  why: it subscribed to {subscribedFilter}, not {expectedTopic}");
        return;
    }

    if (receivedByteCount > 0)
    {
        Console.WriteLine("  why: nothing missed");
        return;
    }

    // 3. The bus events for the topic, and 4. who published on it, from the PUBLISH packets the broker received.
    List<string?> busChanges = await GetBusChangesAsync(expectedTopic);
    string busChangesDescription = busChanges.Count == 0 ? "none" : string.Join(", ", busChanges);
    Console.WriteLine($"  bus events for {expectedTopic}: {busChangesDescription}");
    string publisher = await FindPublisherAsync(expectedTopic, subscriberExchangeId);
    Console.WriteLine($"  PUBLISH on {expectedTopic} from: {publisher}");
    Console.WriteLine("  why: " + ExplainMiss(publisher, busChanges, expectedTopic));
}

async Task<List<string?>> GetBusChangesAsync(string topic)
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "bus",
        ["name"] = topic,
    });
    return events.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .Select(busEvent => busEvent.GetProperty("change").GetString())
        .ToList();
}

// The last account to publish on the topic in any exchange before the subscriber's, or "nobody".
async Task<string> FindPublisherAsync(string topic, long subscriberExchangeId)
{
    string publisher = "nobody";
    for (long exchangeId = 1; exchangeId < subscriberExchangeId; exchangeId++)
    {
        List<Packet> packets = PacketsOf(await GetExchangeAsync(exchangeId));
        bool hasPublishedOnTopic = packets.Any(packet => packet is { Type: PublishType, Direction: "received" } && TopicAt(packet.Body, 0) == topic);
        if (hasPublishedOnTopic)
        {
            publisher = await GetLoginAccountAsync(exchangeId);
        }
    }

    return publisher;
}

async Task<JsonElement> GetExchangeAsync(long exchangeId)
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_exchange_id"] = exchangeId - 1,
        ["max_exchanges"] = 1,
    });
    return recorded.StructuredContent!.Value.GetProperty("exchanges")[0].Clone();
}

async Task<string> GetLoginAccountAsync(long exchangeId)
{
    CallToolResult judged = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    JsonElement loginEvent = judged.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .First(judgedEvent => judgedEvent.GetProperty("exchange_id").GetInt64() == exchangeId);
    return loginEvent.GetProperty("account").GetString()!;
}

static string ExplainMiss(string publisher, List<string?> busChanges, string topic)
{
    if (publisher == "nobody")
    {
        return "no client published on it";
    }

    if (busChanges.Count == 0)
    {
        return $"the broker dropped the publish; {publisher} may not publish on {topic}";
    }

    if (!busChanges.Contains("written"))
    {
        return "the broker accepted the publish but did not retain it, so a subscriber that comes later gets nothing";
    }

    return "a message is kept; read the subscribe";
}

static async Task<McpClient> StartHostAsync(string hostName, string rootVariable, string root)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = hostName,
        Command = hostName,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = root },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

// MQTT control packets, each way: the chunks' bytes joined in order, then cut at each fixed header.
static List<Packet> PacketsOf(JsonElement exchange)
{
    var packets = new List<Packet>();
    foreach (string direction in new[] { "received", "sent" })
    {
        byte[] bytes = BytesSentOneWay(exchange, direction);
        int packetStart = 0;
        while (packetStart < bytes.Length)
        {
            int packetType = bytes[packetStart] >> 4;
            (int bodyLength, int bodyStart) = ReadRemainingLength(bytes, packetStart + 1);
            packets.Add(new Packet(direction, packetType, bytes[bodyStart..(bodyStart + bodyLength)]));
            packetStart = bodyStart + bodyLength;
        }
    }

    return packets;
}

static byte[] BytesSentOneWay(JsonElement exchange, string direction)
{
    return exchange
        .GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == direction)
        .SelectMany(DecodeChunk)
        .ToArray();
}

static byte[] DecodeChunk(JsonElement chunk)
{
    string data = chunk.GetProperty("data").GetString()!;
    bool isBase64 = chunk.GetProperty("encoding").GetString() == "base64";
    return isBase64 ? Convert.FromBase64String(data) : Encoding.UTF8.GetBytes(data);
}

// The fixed header's remaining length: seven bits a byte, low first, while the top bit says another byte follows.
static (int Length, int NextPosition) ReadRemainingLength(byte[] bytes, int position)
{
    int length = 0;
    int shift = 0;
    bool hasMoreBytes = true;
    while (hasMoreBytes)
    {
        byte encodedByte = bytes[position];
        position++;
        length |= (encodedByte & 0x7F) << shift;
        shift += 7;
        hasMoreBytes = (encodedByte & 0x80) != 0;
    }

    return (length, position);
}

// A topic or filter: two bytes of length, then UTF-8 (in a SUBSCRIBE after the two-byte packet identifier).
static string TopicAt(byte[] body, int position)
{
    int topicLength = body[position] << 8 | body[position + 1];
    return Encoding.UTF8.GetString(body, position + 2, topicLength);
}

record Packet(string Direction, int Type, byte[] Body);
