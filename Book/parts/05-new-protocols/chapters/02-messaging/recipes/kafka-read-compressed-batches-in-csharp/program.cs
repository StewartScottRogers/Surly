// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Hosts a Kafka broker that compresses the batches it serves, using Surl.Api, consumes them with Curl.Api, and looks in
// the server's record of the exchange for the codec's own mark.
// Run: dotnet run program.cs -- <codec>   (codec: gzip, snappy, lz4, zstd, none, or a word surl does not know)
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Surl.Api;

string codec = args[0];

// The bytes each codec starts its data with, as they appear in a Kafka batch.
var codecMarks = new Dictionary<string, byte[]>
{
    ["gzip"] = [0x1F, 0x8B, 0x08],
    ["snappy"] = [0x82, .. "SNAPPY"u8, 0x00],
    ["lz4"] = [0x04, 0x22, 0x4D, 0x18],
    ["zstd"] = [0x28, 0xB5, 0x2F, 0xFD],
};

// Three records of the same text, long enough for compression to show.
string orderLine = string.Concat(Enumerable.Repeat("sku A-17, quantity 1; ", 30));
string[] orders = [$"order 1001: {orderLine}", $"order 1002: {orderLine}", $"order 1003: {orderLine}"];

SurlServer broker;
try
{
    broker = await SurlServer.StartAsync(BrokerOptions(codec));
}
catch (SurlServerStartException refusal)
{
    int exitCode = (int)refusal.ExitCode;
    Console.WriteLine($"broker refused to start: {exitCode} {refusal.ExitCode}");
    return exitCode;
}

await using SurlServer runningBroker = broker;
foreach (string order in orders)
{
    await broker.Messages.PublishAsync("orders", Encoding.UTF8.GetBytes(order));
}

string[] consumedOrders = await ConsumeAsync($"{broker.BoundUrl}orders");
Console.WriteLine($"consumed {consumedOrders.Length} records, as published: {consumedOrders.SequenceEqual(orders)}");

byte[] sentBytes = BytesSentToTheConsumer();
int publishedByteCount = orders.Sum(order => Encoding.UTF8.GetByteCount(order));
Console.WriteLine($"codec marks sent: {CodecsFoundIn(sentBytes)}");
Console.WriteLine($"sent fewer bytes than the records hold: {sentBytes.Length < publishedByteCount}");
return 0;

// SurlServerOptions has no property for --kafka-fetch-compression, so it goes in AdditionalArguments.
static SurlServerOptions BrokerOptions(string codec)
{
    return new SurlServerOptions
    {
        ListenUrls = { "kafka://127.0.0.1:0" },
        AllowAnonymous = true,
        RecordExchanges = true,
        AdditionalArguments = { "--kafka-fetch-compression", codec },
    };
}

// The consumer under test: put your own here. Curl.Api answers each record's value and a newline.
static async Task<string[]> ConsumeAsync(string topicUrl)
{
    await using CurlClient client = CurlClient.Create(new CurlClientOptions { Timeout = TimeSpan.FromSeconds(20) });
    var request = new CurlRequest(HttpMethod.Get, topicUrl);
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string recordLines = await new StreamReader(body).ReadToEndAsync();
    return recordLines.Split('\n', StringSplitOptions.RemoveEmptyEntries);
}

// RecordExchanges keeps the bytes of every connection; Sent is what the broker sent on one.
byte[] BytesSentToTheConsumer()
{
    return broker.Exchanges
        .SelectMany(exchange => exchange.Sent.ToArray())
        .ToArray();
}

string CodecsFoundIn(byte[] bytes)
{
    string[] foundCodecs = codecMarks
        .Where(mark => bytes.AsSpan().IndexOf(mark.Value) >= 0)
        .Select(mark => mark.Key)
        .ToArray();
    return foundCodecs.Length == 0 ? "none" : string.Join(", ", foundCodecs);
}
