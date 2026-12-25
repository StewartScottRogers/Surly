// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Produces a Kafka record with Curl.Api and reads it as an MQTT 5 subscriber with Curl.Api, on one in-process surl.
// Run: dotnet run kafka-to-mqtt.cs [-- <case>]
//   (no argument)  produce one record to shop.orders, subscribe to shop/orders
//   latest         produce two records; the subscriber and a Kafka consumer each read the topic
//   names          read the store by each spelling, and consume the MQTT spelling over Kafka
//   no-filter      the same produce to a server with no Topics filter
//   no-filter-log  as no-filter, then a Kafka consumer reads the topic
//   no-anonymous   a producer with no login, on a server without AllowAnonymous
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "transfer";
bool shouldKeepMessagesUnderShop = !scenario.StartsWith("no-filter");
bool shouldProduceASecondRecord = scenario == "latest";
bool shouldAlsoConsumeOverKafka = scenario is "latest" or "no-filter-log";

// Kafka and MQTT 5 on one message bus. Topics keeps the last message under shop/ (--topic); the extra argument
// ends an MQTT 5 subscribe once the kept messages are sent.
var options = new SurlServerOptions
{
    ListenUrls = { "kafka://127.0.0.1:0", "mqtt5://127.0.0.1:0" },
    AllowAnonymous = scenario != "no-anonymous",
    AdditionalArguments = { "--mqtt5-disconnect-after-retained" },
};
if (shouldKeepMessagesUnderShop)
{
    options.Topics.Add("shop/#;retain");
}

await using SurlServer server = await SurlServer.StartAsync(options);
string kafkaBaseUrl = server.BoundUrls[0].ToString();
string mqtt5BaseUrl = server.BoundUrls[1].ToString();
await using CurlClient client = CurlClient.Create();

try
{
    await ProduceAndReadAsync();
}
catch (CurlException refused)
{
    Console.WriteLine($"refused: {(int)refused.Code} {refused.Code}: {refused.Message}");
}

if (scenario == "names")
{
    await ReadTheStoreUnderEachSpellingAsync();
    await ConsumeTheMqttSpellingOverKafkaAsync();
}

return 0;

async Task ProduceAndReadAsync()
{
    await ProduceAsync("order-1001 placed");
    if (shouldProduceASecondRecord)
    {
        await ProduceAsync("order-1002 placed");
    }

    Console.WriteLine($"MQTT subscriber of shop/orders: [{await ReadAsync(mqtt5BaseUrl + "shop/orders")}]");
    if (shouldAlsoConsumeOverKafka)
    {
        string consumed = await ReadAsync(kafkaBaseUrl + "shop.orders");
        Console.WriteLine($"Kafka consumer of shop.orders: [{consumed.Replace("\n", "|")}]");
    }
}

// The store names topics the MQTT way: the Kafka topic shop.orders is shop/orders there.
async Task ReadTheStoreUnderEachSpellingAsync()
{
    SurlLogPage log = await server.Messages.ReadLogAsync("shop/orders", 0, cancellationToken: CancellationToken.None);
    IEnumerable<string> records = log.Records
        .Select(record => $"{record.Offset} {Encoding.UTF8.GetString(record.Payload.Span)}");
    Console.WriteLine($"ReadLogAsync(\"shop/orders\"): {string.Join(", ", records)}");

    try
    {
        await server.Messages.ReadLogAsync("shop.orders", 0, cancellationToken: CancellationToken.None);
    }
    catch (SurlNotFoundException missing)
    {
        Console.WriteLine($"ReadLogAsync(\"shop.orders\"): {missing.Message}");
    }
}

async Task ConsumeTheMqttSpellingOverKafkaAsync()
{
    try
    {
        await ReadAsync(kafkaBaseUrl + "shop/orders");
    }
    catch (CurlException refused)
    {
        Console.WriteLine($"Kafka consumer of shop/orders: {(int)refused.Code} {refused.Code}: {refused.Message}");
    }
}

// A Kafka produce: a POST of the record's value to the topic.
async Task ProduceAsync(string value)
{
    var request = new CurlRequest(HttpMethod.Post, kafkaBaseUrl + "shop.orders")
    {
        Body = CurlContent.FromBytes(Encoding.UTF8.GetBytes(value)),
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await response.Body.DisposeAsync();
}

// A GET: over MQTT 5 a subscribe, which is sent the kept message and ends; over Kafka a consume from offset 0.
async Task<string> ReadAsync(string url)
{
    using var tenSecondLimit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, url), tenSecondLimit.Token);
    using var reader = new StreamReader(response.Body);
    return await reader.ReadToEndAsync(tenSecondLimit.Token);
}
