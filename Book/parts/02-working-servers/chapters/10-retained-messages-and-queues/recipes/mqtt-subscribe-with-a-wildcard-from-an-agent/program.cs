// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent seeds retained readings on several topics of surl-mcp's MQTT broker and works out, from subscriptions
// made with the curl tool, which topics each filter receives and which it misses, over the official MCP SDK.
// Run: dotnet run program.cs -- [filter] [raw]
//   (no argument)  sensors/+/temp
//   <filter>       any filter, written as a subscriber writes it: sensors/#, sensors/kitchen/+, ...
//   <filter> raw   the same, with a # left as it is in the URL, not written %23
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string filter = args.Length > 0 ? args[0] : "sensors/+/temp";
bool shouldLeaveHashUnescaped = args.Length > 1 && args[1] == "raw";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The broker: no login needed.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "mqtt://127.0.0.1:0" },
    ["arguments"] = new[] { "--allow-anonymous" },
});
JsonElement startedBroker = started.StructuredContent!.Value;
string serverId = startedBroker.GetProperty("server_id").GetString()!;
string brokerUrl = startedBroker.GetProperty("bound_urls")[0].GetString()!;

// Six readings, seeded as retained: publish_message with retain true sets the flag itself, so no --topic is needed.
var seededReadings = new Dictionary<string, string>
{
    ["sensors/kitchen/temp"] = "21",
    ["sensors/hall/temp"] = "19",
    ["sensors/kitchen/humidity"] = "40",
    ["sensors/kitchen/oven/temp"] = "180",
    ["sensors/temp"] = "5",
    ["sensors"] = "up",
};
foreach ((string topic, string reading) in seededReadings)
{
    await surl.CallToolAsync("publish_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
        ["payload"] = reading,
        ["retain"] = true,
    });
}

// The subscriber is the curl tool. A # is written %23, since a plain one would be taken as the start of a URL fragment.
string filterInUrl = shouldLeaveHashUnescaped ? filter : filter.Replace("#", "%23");
CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
{
    ["args"] = new[] { "-s", "-S", brokerUrl + filterInUrl },
});
string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
JsonElement curlAnswer = JsonDocument.Parse(answerText).RootElement;

int exitCode = curlAnswer.GetProperty("exitCode").GetInt32();
if (exitCode != 0)
{
    string errorMessage = curlAnswer.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
    Console.WriteLine($"{filter}: curl exit {exitCode}: {errorMessage}");
    return exitCode;
}

string subscriberOutput = curlAnswer.GetProperty("standardOutput").GetProperty("content").GetString()!;
Dictionary<string, string> receivedReadings = SplitIntoMessages(subscriberOutput);
IEnumerable<string> missedTopics = seededReadings.Keys.Except(receivedReadings.Keys);

Console.WriteLine($"{filter} receives: {ListSeededReadings(receivedReadings.Keys)}");
Console.WriteLine($"{filter} misses: {ListSeededReadings(missedTopics)}");
return 0;

// Topics in ordinal order, each with the reading seeded on it, or nothing.
string ListSeededReadings(IEnumerable<string> topics)
{
    string[] readings = topics
        .Order(StringComparer.Ordinal)
        .Select(topic => $"{topic}={seededReadings[topic]}")
        .ToArray();
    if (readings.Length == 0)
    {
        return "nothing";
    }

    return string.Join(", ", readings);
}

// What came back: each message as the topic's length in two bytes, the topic and the payload, which runs to the
// next message's zero byte, since the topics here are shorter than 256 bytes.
static Dictionary<string, string> SplitIntoMessages(string subscriberOutput)
{
    var readingsByTopic = new Dictionary<string, string>();
    int messageStart = 0;
    while (messageStart < subscriberOutput.Length)
    {
        int topicLength = (subscriberOutput[messageStart] << 8) | subscriberOutput[messageStart + 1];
        int topicStart = messageStart + 2;
        string topic = subscriberOutput.Substring(topicStart, topicLength);
        int payloadStart = topicStart + topicLength;
        int payloadEnd = FindPayloadEnd(subscriberOutput, payloadStart);
        readingsByTopic[topic] = subscriberOutput[payloadStart..payloadEnd];
        messageStart = payloadEnd;
    }

    return readingsByTopic;
}

// The payload ends at the next message's zero byte, or at the end of the output for the last message.
static int FindPayloadEnd(string subscriberOutput, int payloadStart)
{
    int nextZeroByte = subscriberOutput.IndexOf('\0', payloadStart);
    bool isLastMessage = nextZeroByte < 0;
    return isLastMessage ? subscriberOutput.Length : nextZeroByte;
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
