// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Keeps a retained reading on an in-process MQTT broker, by seeding it with Surl.Api or by a client's publish
// under a declared topic, and reads it as a later subscriber would through Curl.Api.
// Run: dotnet run program.cs [-- case]
//   (no argument)  seed a reading with Messages.PublishAsync, a later subscriber reads it
//   filter         a client publishes under the declared filter, and a later subscriber reads it
//   replaced       a second publish to a topic replaces the first
//   topics         each topic keeps its own reading
//   outside        a topic outside the filter: a client's publish is not kept, a seeded one is
//   no-filter      a broker with no --topic: the same
//   clear          an empty message clears the topic
//   closed         a broker with no AllowAnonymous
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

const string KitchenTopic = "sensors/kitchen/temp";
const string HallTopic = "sensors/hall/temp";

string caseName = args.Length > 0 ? args[0] : "seed";

// The broker: it keeps what is published under sensors/, lets a client in with no login, and records its
// events so that the test can wait for the broker, not for a clock.
var brokerOptions = new SurlServerOptions
{
    ListenUrls = { "mqtt://127.0.0.1:0" },
    AllowAnonymous = caseName != "closed",
    RecordExchanges = true,
};
bool hasTopicFilter = caseName != "no-filter";
if (hasTopicFilter)
{
    brokerOptions.Topics.Add("sensors/#;retain");
}

await using SurlServer broker = await SurlServer.StartAsync(brokerOptions);
await using CurlClient client = CurlClient.Create();
long lastSeenSequence = 0;

if (caseName == "closed")
{
    return await SeedThenSubscribeWithoutLoginAsync();
}

Task scenario = caseName switch
{
    "filter" => KeepAClientPublishUnderTheFilterAsync(),
    "replaced" => ReplaceAReadingAsync(),
    "topics" => KeepOneReadingPerTopicAsync(),
    "outside" => CompareClientPublishWithSeedAsync("lab/kitchen/temp"),
    "no-filter" => CompareClientPublishWithSeedAsync(KitchenTopic),
    "clear" => ClearWithAnEmptyMessageAsync(),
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

async Task SeedThenSubscribeTwiceAsync()
{
    // The seed: the call sets the retain flag itself, so no filter is needed to keep it.
    await SeedAsync(KitchenTopic, "21.5");
    await SubscribeAndShowAsync(KitchenTopic);
    // A second subscriber is sent it too: reading does not use it up.
    await SubscribeAndShowAsync(KitchenTopic);
    Console.WriteLine($"kept: {await DescribeRetainedMessageAsync(KitchenTopic)}");
}

// The seed needs no login, but the client does: a broker with no AllowAnonymous refuses its connection.
async Task<int> SeedThenSubscribeWithoutLoginAsync()
{
    await SeedAsync(KitchenTopic, "21.5");
    try
    {
        await SubscribeAndShowAsync(KitchenTopic);
        return 0;
    }
    catch (CurlException refusal)
    {
        int curlErrorCode = (int)refusal.Code;
        Console.WriteLine($"curl error {curlErrorCode}: {refusal.Message}");
        return curlErrorCode;
    }
}

// Seeds a retained message as a client's publish with RETAIN set would, with no client and no login.
async Task SeedAsync(string topic, string reading)
{
    byte[] payload = Encoding.UTF8.GetBytes(reading);
    await broker.Messages.PublishAsync(topic, payload, true, CancellationToken.None);
}

// A publish as a client makes it: Curl.Api sends it with the retain flag clear. It is not acknowledged, so the
// call can return before the broker has applied it; the end of the client's exchange is recorded after, and
// that is what the test waits for, with a bound.
async Task PublishAsClientAsync(string topic, string reading)
{
    var publish = new CurlRequest(HttpMethod.Post, $"{broker.BoundUrl}{topic}")
    {
        Body = CurlContent.FromBytes(Encoding.UTF8.GetBytes(reading)),
    };
    await client.SendAsync(publish, CancellationToken.None);

    var exchangeEndedQuery = new SurlEventQuery
    {
        Kind = SurlEventKind.ExchangeEnded,
        AfterSequence = lastSeenSequence,
    };
    SurlEvent exchangeEnded = await broker.WaitForEventAsync(exchangeEndedQuery, TimeSpan.FromSeconds(10));
    lastSeenSequence = exchangeEnded.Sequence;
}

// A later subscriber: a GET of the topic's URL answers every retained message, as the topic's two-byte length, the topic and the text.
async Task SubscribeAndShowAsync(string topic)
{
    var subscription = new CurlRequest(HttpMethod.Get, $"{broker.BoundUrl}{topic}");
    CurlResponse response = await client.SendAsync(subscription, CancellationToken.None);
    await using Stream body = response.Body;
    using var bodyBytes = new MemoryStream();
    await body.CopyToAsync(bodyBytes);
    string subscriberOutput = Encoding.UTF8.GetString(bodyBytes.ToArray());
    Console.WriteLine($"{topic}: subscriber reads {ReadingAfterTopic(subscriberOutput, topic)}");
}

// What the broker holds for a topic, read without a client and without dropping it.
async Task<string> DescribeRetainedMessageAsync(string topic)
{
    SurlRetainedMessage? retainedMessage = await broker.Messages.ReadRetainedAsync(topic, CancellationToken.None);
    if (retainedMessage is null)
    {
        return "nothing";
    }

    string reading = Encoding.UTF8.GetString(retainedMessage.Payload.Span);
    return $"{reading} at QoS {retainedMessage.QualityOfService}";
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
