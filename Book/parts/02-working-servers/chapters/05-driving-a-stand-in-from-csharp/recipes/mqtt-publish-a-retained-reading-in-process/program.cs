// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test publishes a retained reading on an in-process MQTT broker with Messages.PublishAsync, and a
// later subscriber, a Curl.Api client, is sent it as soon as it subscribes.
// Run: dotnet run program.cs [-- binary|large|replaced|rooms|cleared|never|curl-publish|closed]
//   (no argument)  a JSON reading, read by the subscriber and from the store
//   binary         a payload of bytes that are not text
//   large          a payload of 100,000 bytes
//   replaced       a second reading on the same topic
//   rooms          one reading per room, read with a wildcard
//   cleared        an empty payload takes the reading away
//   never          a topic nothing was published on
//   curl-publish   a client publishes on the same topic
//   closed         a broker with no AllowAnonymous
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "solution";

// The broker: no --topic filter at all, a client lets in with no login (unless the case is closed),
// and its events are recorded, so that the test can wait for the broker, not for a clock.
var options = new SurlServerOptions
{
    ListenUrls = { "mqtt://127.0.0.1:0" },
    AllowAnonymous = scenario != "closed",
    RecordExchanges = true,
};
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();
const string kitchenTopic = "home/kitchen/temp";

try
{
    await RunScenarioAsync(scenario);
}
catch (CurlException failure)
{
    // The number curl exits with for a refused connection: 8.
    Console.WriteLine($"subscriber: CurlException {(int)failure.Code} {failure.Code}");
}

return 0;

async Task RunScenarioAsync(string scenario)
{
    switch (scenario)
    {
        case "binary":
            await ShowBinaryReadingAsync();
            break;
        case "large":
            await ShowLargeReadingAsync();
            break;
        case "replaced":
            await ShowReplacedReadingAsync();
            break;
        case "rooms":
            await ShowEveryRoomAsync();
            break;
        case "cleared":
            await RetainAsync(kitchenTopic, "21.5"u8.ToArray());
            await RetainAsync(kitchenTopic, []);
            await PrintSubscriberByteCountAsync(kitchenTopic);
            Console.WriteLine($"store: {await DescribeRetainedAsync(kitchenTopic)}");
            break;
        case "never":
            await PrintSubscriberByteCountAsync(kitchenTopic);
            Console.WriteLine($"store: {await DescribeRetainedAsync(kitchenTopic)}");
            break;
        case "curl-publish":
            await ShowClientPublishAsync();
            break;
        case "closed":
            await RetainAsync(kitchenTopic, "21.5"u8.ToArray());
            Console.WriteLine($"store: {await DescribeRetainedAsync(kitchenTopic)}");
            await SubscribeAsync(kitchenTopic);
            break;
        default:
            await ShowJsonReadingAsync();
            break;
    }
}

async Task ShowJsonReadingAsync()
{
    await RetainAsync(kitchenTopic, "{\"room\":\"kitchen\",\"celsius\":21.5}"u8.ToArray());
    byte[] reply = await SubscribeAsync(kitchenTopic);
    string reading = Encoding.UTF8.GetString(PayloadOf(kitchenTopic, reply));
    Console.WriteLine($"subscriber: {kitchenTopic} {reading}");
    Console.WriteLine($"store: {await DescribeRetainedAsync(kitchenTopic)}");
}

async Task ShowBinaryReadingAsync()
{
    byte[] bytes = [0x00, 0xFF, 0x10, 0x80];
    await RetainAsync(kitchenTopic, bytes);
    byte[] reply = await SubscribeAsync(kitchenTopic);
    Console.WriteLine($"subscriber: {Convert.ToHexString(PayloadOf(kitchenTopic, reply))}");
}

async Task ShowLargeReadingAsync()
{
    byte[] largeReading = new byte[100_000];
    new Random(5).NextBytes(largeReading);
    await RetainAsync(kitchenTopic, largeReading);
    byte[] received = PayloadOf(kitchenTopic, await SubscribeAsync(kitchenTopic));
    bool isIdentical = received.SequenceEqual(largeReading);
    Console.WriteLine($"subscriber: {received.Length} bytes, identical: {isIdentical}");
}

async Task ShowReplacedReadingAsync()
{
    await RetainAsync(kitchenTopic, "{\"celsius\":21.5}"u8.ToArray());
    await RetainAsync(kitchenTopic, "{\"celsius\":22.0}"u8.ToArray());
    byte[] reply = await SubscribeAsync(kitchenTopic);
    string reading = Encoding.UTF8.GetString(PayloadOf(kitchenTopic, reply));
    Console.WriteLine($"subscriber: {reply.Length} bytes, {reading}");
}

// The messages of a wildcard subscribe come back without a separator, so only which topics are there is checked.
async Task ShowEveryRoomAsync()
{
    await RetainAsync("home/kitchen/temp", "21.5"u8.ToArray());
    await RetainAsync("home/hall/temp", "19.0"u8.ToArray());
    await RetainAsync("home/cellar/temp", "12.5"u8.ToArray());
    // A # in the URL is a fragment, so the filter is written %23.
    string everyRoom = Encoding.UTF8.GetString(await SubscribeAsync("home/%23"));
    Console.WriteLine($"subscriber: {everyRoom.Length} bytes");
    foreach (string roomTopic in new[] { "home/cellar/temp", "home/hall/temp", "home/kitchen/temp" })
    {
        Console.WriteLine($"{roomTopic}: {everyRoom.Contains(roomTopic)}");
    }
}

// A client's publish has the retain flag clear. It is not acknowledged, so wait for the broker
// to finish with the exchange, with a bound, and only then read the store.
async Task ShowClientPublishAsync()
{
    await RetainAsync(kitchenTopic, "21.5"u8.ToArray());
    long lastSequenceBeforePublish = LastExchangeEndedSequence();
    var publish = new CurlRequest(HttpMethod.Post, $"{server.BoundUrl}{kitchenTopic}")
    {
        Body = CurlContent.FromBytes("99.9"u8.ToArray()),
    };
    await client.SendAsync(publish, CancellationToken.None);

    var publishEnded = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded, AfterSequence = lastSequenceBeforePublish };
    await server.WaitForEventAsync(publishEnded, TimeSpan.FromSeconds(10));
    Console.WriteLine($"store: {await DescribeRetainedAsync(kitchenTopic)}");

    byte[] reply = await SubscribeAsync(kitchenTopic);
    Console.WriteLine($"subscriber: {Encoding.UTF8.GetString(PayloadOf(kitchenTopic, reply))}");
}

async Task PrintSubscriberByteCountAsync(string topic)
{
    byte[] reply = await SubscribeAsync(topic);
    Console.WriteLine($"subscriber: {reply.Length} bytes");
}

// The test's own publish: the call sets the retain flag itself, so the broker keeps the message
// with no client, no login and no filter, and it is kept as soon as the call returns.
async Task RetainAsync(string topic, byte[] payload)
{
    bool shouldRetain = true;
    await server.Messages.PublishAsync(topic, payload, shouldRetain, CancellationToken.None);
}

// A later subscriber: a GET of the topic's URL is answered with every retained message that matches,
// as the topic's two-byte length, the topic and the payload, and it ends by itself.
async Task<byte[]> SubscribeAsync(string topicFilter)
{
    var subscribe = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{topicFilter}");
    CurlResponse response = await client.SendAsync(subscribe, CancellationToken.None);
    await using Stream body = response.Body;
    using var reply = new MemoryStream();
    await body.CopyToAsync(reply);
    return reply.ToArray();
}

// The payload of a single message: what follows the two-byte length and the topic.
static byte[] PayloadOf(string topic, byte[] reply)
{
    int headerLength = 2 + topic.Length;
    return reply[headerLength..];
}

// What the broker holds for a topic, read without a client.
async Task<string> DescribeRetainedAsync(string topic)
{
    SurlRetainedMessage? retained = await server.Messages.ReadRetainedAsync(topic, CancellationToken.None);
    if (retained is null)
    {
        return "nothing";
    }

    return $"{Encoding.UTF8.GetString(retained.Payload.Span)} at QoS {retained.QualityOfService}";
}

long LastExchangeEndedSequence()
{
    var exchangesEnded = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded };
    return server.FindEvents(exchangesEnded)
        .Select(serverEvent => (long)serverEvent.Sequence)
        .DefaultIfEmpty(0)
        .Max();
}
