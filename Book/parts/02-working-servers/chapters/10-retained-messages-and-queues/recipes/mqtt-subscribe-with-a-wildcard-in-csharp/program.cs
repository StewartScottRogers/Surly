// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Seeds retained readings on several topics of an in-process MQTT broker with Surl.Api and checks, through Curl.Api,
// which ones a wildcard subscription receives and which it misses.
// Run: dotnet run program.cs [-- filter ...]
//   (no argument)  sensors/+/temp
//   <filter>       any filter, written as a subscriber writes it: sensors/#, sensors/kitchen/+, ...
//   <filter> raw   the same, with a # left as it is in the URL, not written %23
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string filter = args.Length > 0 ? args[0] : "sensors/+/temp";
bool shouldLeaveHashUnescaped = args.Length > 1 && args[1] == "raw";

// The broker: no login needed, and six readings seeded as retained. PublishAsync sets the retain flag itself.
var brokerOptions = new SurlServerOptions { ListenUrls = { "mqtt://127.0.0.1:0" }, AllowAnonymous = true };
await using SurlServer broker = await SurlServer.StartAsync(brokerOptions);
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
    byte[] payload = Encoding.UTF8.GetBytes(reading);
    await broker.Messages.PublishAsync(topic, payload, true, CancellationToken.None);
}

// The subscriber: one Curl.Api client. A GET of mqtt://host:port/<filter> subscribes to it; a # is written %23,
// since a plain one would be taken as the start of a URL fragment.
await using CurlClient client = CurlClient.Create();
string filterInUrl = shouldLeaveHashUnescaped ? filter : filter.Replace("#", "%23");
try
{
    Dictionary<string, string> receivedReadings = await SubscribeAsync(filterInUrl);
    IEnumerable<string> missedTopics = seededReadings.Keys.Except(receivedReadings.Keys);
    Console.WriteLine($"{filter} receives: {ListReadings(receivedReadings.Keys, receivedReadings)}");
    Console.WriteLine($"{filter} misses: {ListReadings(missedTopics, seededReadings)}");
    return 0;
}
catch (CurlException failure)
{
    int curlErrorCode = (int)failure.Code;
    Console.WriteLine($"{filter}: curl error {curlErrorCode}: {failure.Message}");
    return curlErrorCode;
}

// Topics in ordinal order, each with its reading, or nothing.
static string ListReadings(IEnumerable<string> topics, Dictionary<string, string> readingsByTopic)
{
    string[] readings = topics
        .Order(StringComparer.Ordinal)
        .Select(topic => $"{topic}={readingsByTopic[topic]}")
        .ToArray();
    if (readings.Length == 0)
    {
        return "nothing";
    }

    return string.Join(", ", readings);
}

async Task<Dictionary<string, string>> SubscribeAsync(string subscriptionPath)
{
    var subscription = new CurlRequest(HttpMethod.Get, $"{broker.BoundUrl}{subscriptionPath}");
    CurlResponse response = await client.SendAsync(subscription, CancellationToken.None);
    await using Stream body = response.Body;
    using var bodyBytes = new MemoryStream();
    await body.CopyToAsync(bodyBytes);
    return SplitIntoMessages(bodyBytes.ToArray());
}

// The body is every retained message the broker sends: each as the topic's length in two bytes, the topic, and the
// payload, which runs to the next message's zero byte, since the topics here are shorter than 256 bytes.
static Dictionary<string, string> SplitIntoMessages(byte[] body)
{
    var readingsByTopic = new Dictionary<string, string>();
    int messageStart = 0;
    while (messageStart < body.Length)
    {
        int topicLength = (body[messageStart] << 8) | body[messageStart + 1];
        int topicStart = messageStart + 2;
        string topic = Encoding.UTF8.GetString(body, topicStart, topicLength);
        int payloadStart = topicStart + topicLength;
        int payloadEnd = FindPayloadEnd(body, payloadStart);
        readingsByTopic[topic] = Encoding.UTF8.GetString(body, payloadStart, payloadEnd - payloadStart);
        messageStart = payloadEnd;
    }

    return readingsByTopic;
}

// The payload ends at the next message's zero byte, or at the end of the body for the last message.
static int FindPayloadEnd(byte[] body, int payloadStart)
{
    int nextZeroByte = Array.IndexOf(body, (byte)0, payloadStart);
    bool isLastMessage = nextZeroByte < 0;
    return isLastMessage ? body.Length : nextZeroByte;
}
