// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent sends over STOMP and reads over MQTT with curl-mcp, against a surl-mcp server that keeps what is sent
// under devices/, over the official MCP SDK. Run: dotnet run program.cs -- <case>
//   transfer              send on to devices/lamp/state, read it over MQTT (the default)
//   latest-wins           send on, then off, to one topic
//   empty-clears          send on, then an empty body, to one topic
//   wildcard              send to two topics, read devices/hall/#
//   outside-the-filter    send to a topic no --topic filter matches
//   no-filter             the same send to a server with no --topic filter
//   queue-is-not-a-topic  send to a /queue/ destination
//   stomp-subscriber      subscribe over STOMP to a topic whose message is kept
//   read-the-store        read the kept message with read_retained_message, no client
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "transfer";
bool shouldKeepMessagesUnderDevices = scenario != "no-filter";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHost("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHost("curl-mcp", "CURL_MCP_ROOT");

// STOMP and MQTT on one bus. --topic keeps what is sent under devices/; --idle-timeout ends a STOMP subscriber
// once nothing arrives; --allow-anonymous lets both clients in without an account, for a test.
var serverArguments = new List<string> { "--allow-anonymous", "--idle-timeout", "1" };
if (shouldKeepMessagesUnderDevices)
{
    serverArguments.AddRange(["--topic", "devices/#;retain"]);
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "stomp://127.0.0.1:0", "mqtt://127.0.0.1:0" },
    ["arguments"] = serverArguments.ToArray(),
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string stompBaseUrl = boundUrls[0].GetString()!;
string mqttBaseUrl = boundUrls[1].GetString()!;
long lastEventSequence = 0;
CallToolResult lastToolResult = started;

switch (scenario)
{
    case "latest-wins":
        await Send("topic/devices/fan/state", "on");
        await Send("topic/devices/fan/state", "off");
        await Read("devices/fan/state");
        break;
    case "empty-clears":
        await Send("topic/devices/door/state", "on");
        await Send("topic/devices/door/state", "");
        await Read("devices/door/state");
        break;
    case "wildcard":
        await Send("topic/devices/hall/temp", "21.5");
        await Send("topic/devices/hall/humidity", "55");
        await Read("devices/hall/%23");
        break;
    case "outside-the-filter":
        await Send("topic/other/lamp", "on");
        await Read("other/lamp");
        break;
    case "queue-is-not-a-topic":
        await Send("queue/devices/jobs", "job");
        await Read("devices/jobs");
        break;
    case "stomp-subscriber":
        await Send("topic/devices/lamp/state", "on");
        await Read("devices/lamp/state");
        await SubscribeOverStomp("topic/devices/lamp/state");
        break;
    case "read-the-store":
        await Send("topic/devices/lamp/state", "on");
        await ReadTheStore("devices/lamp/state");
        break;
    default:
        await Send("topic/devices/lamp/state", "on");
        await Read("devices/lamp/state");
        break;
}

// The exit code says whether the last call was a tool error.
bool wasToolError = lastToolResult.IsError == true;
Console.WriteLine($"tool error: {(wasToolError ? "yes" : "no")}");
return wasToolError ? 1 : 0;

async Task<McpClient> StartHost(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}

// The curl tool runs curl's own arguments; the answer is JSON text with exitCode and the two streams.
async Task<JsonElement> RunCurl(params string[] curlArguments)
{
    lastToolResult = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = lastToolResult.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

// A STOMP send: -d with the body to the destination. curl can return before the broker has applied it, so the agent
// waits for the broker to record the end of the exchange, with a bound.
async Task Send(string destination, string body)
{
    await RunCurl("-s", "-d", body, stompBaseUrl + destination);
    await WaitForTheExchangeToEnd();
}

// An MQTT subscribe: each retained message as a two-byte topic length, the topic and the payload; it ends by itself.
async Task Read(string topic)
{
    JsonElement answer = await RunCurl("-s", mqttBaseUrl + topic);
    await WaitForTheExchangeToEnd();
    byte[] bytes = StandardOutputBytes(answer);
    List<string> messages = DecodeRetainedMessages(bytes);
    foreach (string line in messages.Order())
    {
        Console.WriteLine(line);
    }

    Console.WriteLine($"{messages.Count} retained, {bytes.Length} bytes");
}

async Task SubscribeOverStomp(string destination)
{
    JsonElement subscribed = await RunCurl("-s", "-m", "10", stompBaseUrl + destination);
    await WaitForTheExchangeToEnd();
    int bytesSent = subscribed.GetProperty("standardOutput").GetProperty("content").GetString()!.Length;
    Console.WriteLine($"STOMP subscriber was sent {bytesSent} bytes, exit {subscribed.GetProperty("exitCode")}");
}

async Task ReadTheStore(string topic)
{
    lastToolResult = await surl.CallToolAsync("read_retained_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
    });
    Console.WriteLine($"retained text: {lastToolResult.StructuredContent!.Value.GetProperty("text")}");
}

async Task WaitForTheExchangeToEnd()
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_sequence"] = lastEventSequence,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 10_000,
    });
    JsonElement found = waited.StructuredContent!.Value;
    JsonElement ended = found.TryGetProperty("event", out JsonElement inner) ? inner : found;
    bool hasEnded = ended.TryGetProperty("sequence", out JsonElement sequence);
    if (!hasEnded)
    {
        throw new TimeoutException("the broker did not end the client's connection in 10 s");
    }

    lastEventSequence = sequence.GetInt64();
}

static byte[] StandardOutputBytes(JsonElement answer)
{
    JsonElement output = answer.GetProperty("standardOutput");
    string content = output.GetProperty("content").GetString()!;
    bool isBase64 = output.GetProperty("isBase64").GetBoolean();
    if (isBase64)
    {
        return Convert.FromBase64String(content);
    }

    return Encoding.UTF8.GetBytes(content);
}

// Each message is a two-byte topic length, the topic and the payload; a zero byte or the end closes the payload.
static List<string> DecodeRetainedMessages(byte[] bytes)
{
    var messages = new List<string>();
    int messageStart = 0;
    while (messageStart < bytes.Length)
    {
        int topicLength = (bytes[messageStart] << 8) | bytes[messageStart + 1];
        int topicStart = messageStart + 2;
        int payloadStart = topicStart + topicLength;
        int payloadEnd = Array.IndexOf(bytes, (byte)0, payloadStart);
        if (payloadEnd < 0)
        {
            payloadEnd = bytes.Length;
        }

        string topic = Encoding.UTF8.GetString(bytes, topicStart, topicLength);
        string payload = Encoding.UTF8.GetString(bytes, payloadStart, payloadEnd - payloadStart);
        messages.Add($"{topic}: {payload}");
        messageStart = payloadEnd;
    }

    return messages;
}
