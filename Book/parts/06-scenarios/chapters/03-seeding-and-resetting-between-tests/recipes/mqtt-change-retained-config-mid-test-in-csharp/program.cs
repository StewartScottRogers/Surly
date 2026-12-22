// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Seeds a device's retained config through Surl.Api, changes it mid-test, and reads it as the device would through Curl.Api.
// Run: dotnet run program.cs [-- case]
//   (no argument)    seed, device reads, change, device reads again
//   twice            two changes in a row, then a device connects
//   topics           a change to one topic leaves another's
//   clear            an empty message clears the config
//   filter           a topic outside --topic, with a curl publish and with a seeded one
//   no-retain        a broker with no ;retain at all
//   restart          a broker with a data directory, stopped and started again
//   closed           a broker with no --allow-anonymous
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "change";

await using SurlServer server = await SurlServer.StartAsync(BrokerOptions());

// The device: one Curl.Api client, and its read of a config topic is a GET of the topic's URL.
await using CurlClient client = CurlClient.Create();

switch (scenario)
{
    case "twice":
        await SeedAsync("devices/door/config", "interval=30");
        await SeedAsync("devices/door/config", "interval=5");
        await DeviceAsync("devices/door/config");
        break;
    case "topics":
        await SeedAsync("devices/lamp/config", "interval=15");
        await SeedAsync("devices/door/config", "interval=5");
        await SeedAsync("devices/door/config", "interval=10");
        await DeviceAsync("devices/lamp/config");
        await DeviceAsync("devices/door/config");
        break;
    case "clear":
        await SeedAsync("devices/lamp/config", "interval=60");
        await SeedAsync("devices/lamp/config", "");
        await DeviceAsync("devices/lamp/config");
        Console.WriteLine($"kept: {await KeptAsync("devices/lamp/config")}");
        break;
    case "filter":
        await PublishThenSeedAsync("lab/lamp/config");
        break;
    case "no-retain":
        await PublishThenSeedAsync("devices/lamp/config");
        break;
    case "restart":
        return await RestartAsync();
    case "closed":
        return await ClosedAsync();
    default:
        await SeedThenChangeMidTestAsync();
        break;
}

return 0;

// The broker: it keeps what is published under devices/ and lets a device in with no login.
SurlServerOptions BrokerOptions()
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "mqtt://127.0.0.1:0" },
        AllowAnonymous = scenario != "closed",
        RecordExchanges = true,
    };
    if (scenario != "no-retain")
    {
        options.Topics.Add("devices/#;retain");
    }

    return options;
}

async Task SeedThenChangeMidTestAsync()
{
    // The seed, before the test: the retain flag is set by the call itself.
    await SeedAsync("devices/lamp/config", "interval=60");
    await DeviceAsync("devices/lamp/config");

    // The change, in the middle of the test: the new message replaces the old on the topic.
    await SeedAsync("devices/lamp/config", "interval=15");
    await DeviceAsync("devices/lamp/config");
    Console.WriteLine($"kept: {await KeptAsync("devices/lamp/config")}");
}

// A client's publish has the retain flag clear, so only the filter keeps it; a seed sets the flag itself.
async Task PublishThenSeedAsync(string topic)
{
    await PublishAsync(topic, "interval=60");
    Console.WriteLine($"curl publish, kept: {await KeptAsync(topic)}");
    await SeedAsync(topic, "interval=60");
    Console.WriteLine($"seeded, kept: {await KeptAsync(topic)}");
}

// Seeds a retained message as a client's publish with RETAIN set would, with no client and no login.
async Task SeedAsync(string topic, string text, SurlServer? targetServer = null)
{
    SurlServer broker = targetServer ?? server;
    await broker.Messages.PublishAsync(topic, Encoding.UTF8.GetBytes(text), true, CancellationToken.None);
}

// What the device reads: every message the broker sends when it subscribes, as the text after the topic's two-byte length and name.
async Task DeviceAsync(string topic)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{topic}");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    using var bytes = new MemoryStream();
    await body.CopyToAsync(bytes);

    string text = Encoding.UTF8.GetString(bytes.ToArray());
    int header = 2 + topic.Length;
    string message = text.Length == 0 ? "nothing" : text[header..];
    Console.WriteLine($"{topic}: device reads {message}");
}

// A publish as the device's own client makes it, with the retain flag clear. It is QoS 0, never
// acknowledged, so the test waits for the broker to end that first exchange before reading the store.
async Task PublishAsync(string topic, string text)
{
    var request = new CurlRequest(HttpMethod.Post, $"{server.BoundUrl}{topic}")
    {
        Body = CurlContent.FromBytes(Encoding.UTF8.GetBytes(text)),
    };
    await client.SendAsync(request, CancellationToken.None);

    var firstExchangeEnded = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded, AfterSequence = 0 };
    await server.WaitForEventAsync(firstExchangeEnded, TimeSpan.FromSeconds(10));
}

// What the broker holds for a topic, read without a client and without dropping it.
async Task<string> KeptAsync(string topic)
{
    SurlRetainedMessage? kept = await server.Messages.ReadRetainedAsync(topic, CancellationToken.None);
    if (kept is null)
    {
        return "nothing";
    }

    return $"{Encoding.UTF8.GetString(kept.Payload.Span)} at QoS {kept.QualityOfService}";
}

// With a data directory the retained messages are on disk: a second server on the same directory still has them.
async Task<int> RestartAsync()
{
    string dataDirectory = Directory.CreateTempSubdirectory("retained-").FullName;
    try
    {
        await SeedABrokerThatThenStopsAsync(dataDirectory);

        SurlServerOptions restartedOptions = BrokerOptions();
        restartedOptions.DataDirectory = dataDirectory;
        await using SurlServer restarted = await SurlServer.StartAsync(restartedOptions);
        SurlRetainedMessage? kept = await restarted.Messages.ReadRetainedAsync("devices/lamp/config", CancellationToken.None);
        string keptText = kept is null ? "nothing" : Encoding.UTF8.GetString(kept.Payload.Span);
        Console.WriteLine($"after the restart: {keptText}");
        return 0;
    }
    finally
    {
        Directory.Delete(dataDirectory, true);
    }
}

async Task SeedABrokerThatThenStopsAsync(string dataDirectory)
{
    SurlServerOptions firstOptions = BrokerOptions();
    firstOptions.DataDirectory = dataDirectory;
    await using SurlServer first = await SurlServer.StartAsync(firstOptions);
    await SeedAsync("devices/lamp/config", "interval=60", first);
}

// The seed needs no login, but the device does: a broker with no AllowAnonymous refuses its connection.
async Task<int> ClosedAsync()
{
    await SeedAsync("devices/lamp/config", "interval=60");
    try
    {
        await DeviceAsync("devices/lamp/config");
        return 0;
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"curl error {(int)failure.Code}: {failure.Message}");
        return (int)failure.Code;
    }
}
