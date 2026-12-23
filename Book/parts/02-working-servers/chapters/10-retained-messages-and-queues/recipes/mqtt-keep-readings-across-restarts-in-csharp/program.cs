// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that retained readings survive a restart: an in-process MQTT broker keeps them in DataDirectory, a client
// publishes, the test waits for the broker, stops it and starts another on the same folder, and reads the same
// readings back as a subscriber would and with Messages.ReadRetainedAsync.
// Run: dotnet run program.cs [-- case]
//   (no argument)  publish two readings, restart, a subscriber reads the kitchen's
//   every-topic    the restart, then a subscription to sensors/# reads both
//   on-disk        the folder's files, while the broker runs and after it stops
//   outside        a publish outside the declared filter is not there after the restart
//   seeded         a reading seeded with Messages.PublishAsync is there after the restart
//   twice          a new reading after the restart, a second restart, and the subscription
//   memory-holds   the same broker with no DataDirectory, before the restart
//   memory         the same, after the restart
//   in-use         a second broker on the folder while the first runs
//   missing        a DataDirectory that does not exist
//   closed         a broker with no AllowAnonymous
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

const string KitchenTopic = "sensors/kitchen/temp";
const string HallTopic = "sensors/hall/temp";
const string OutsideTopic = "lab/kitchen/temp";

string caseName = args.Length > 0 ? args[0] : "restart";

// The folder the retained messages live in: it must exist before the broker starts.
DirectoryInfo dataFolder = Directory.CreateTempSubdirectory("surl-readings-");
string retainedFile = Path.Combine(dataFolder.FullName, ".surl", "bus", "retained");
string lockFile = Path.Combine(dataFolder.FullName, ".surl", "lock");
long lastSeenSequence = 0;

bool isKeptOnDisk = !caseName.StartsWith("memory");
string? brokerFolder = isKeptOnDisk ? dataFolder.FullName : null;

try
{
    SurlServer broker = await StartBrokerAsync(brokerFolder, allowAnonymous: caseName != "closed");
    return caseName switch
    {
        "missing" => await StartOnMissingFolderAsync(broker),
        "closed" => await PublishToClosedBrokerAsync(broker),
        _ => await PublishRestartAndReadAsync(broker),
    };
}
finally
{
    dataFolder.Delete(true);
}

async Task<int> StartOnMissingFolderAsync(SurlServer broker)
{
    try
    {
        await using SurlServer neverStarted = await StartBrokerAsync(Path.Combine(dataFolder.FullName, "nosuch"), allowAnonymous: true);
        Console.WriteLine("started");
    }
    catch (SurlServerStartException refusal)
    {
        bool couldNotOpen = refusal.Lines[0].Contains("Could not open directory");
        Console.WriteLine($"exit {(int)refusal.ExitCode}, could not open: {couldNotOpen}");
    }

    await broker.DisposeAsync();
    return 0;
}

async Task<int> PublishToClosedBrokerAsync(SurlServer broker)
{
    int curlErrorCode = 0;
    try
    {
        await PublishAsClientAsync(broker, KitchenTopic, "21.5");
    }
    catch (CurlException refusal)
    {
        curlErrorCode = (int)refusal.Code;
        Console.WriteLine($"curl error {curlErrorCode}: {refusal.Message}");
    }

    // The folder is released before the program deletes it.
    await broker.DisposeAsync();
    return curlErrorCode;
}

async Task<int> PublishRestartAndReadAsync(SurlServer broker)
{
    await PublishReadingsAsync(broker);

    switch (caseName)
    {
        case "memory-holds":
            await SubscribeAndShowAsync(broker, KitchenTopic);
            await broker.DisposeAsync();
            return 0;
        case "in-use":
            await StartSecondBrokerOnFolderAsync();
            await broker.DisposeAsync();
            return 0;
        case "on-disk":
            await ShowFilesWhileRunningAndStoppedAsync(broker);
            return 0;
    }

    // The restart: stop the broker, start another on the same folder, with the same options.
    SurlServer restarted = await RestartAsync(broker);

    if (caseName == "twice")
    {
        // The restarted broker keeps what is published to it: replace the hall's reading, restart again.
        await PublishAsClientAsync(restarted, HallTopic, "20.0");
        restarted = await RestartAsync(restarted);
    }

    await ReadAfterRestartAsync(restarted);
    await restarted.DisposeAsync();
    return 0;
}

async Task PublishReadingsAsync(SurlServer broker)
{
    switch (caseName)
    {
        case "seeded":
            // A seed is not a client's publish: the call sets the retain flag itself, and the broker writes it to disk.
            byte[] payload = Encoding.UTF8.GetBytes("21.5");
            await broker.Messages.PublishAsync(KitchenTopic, payload, true, CancellationToken.None);
            break;
        case "outside":
            await PublishAsClientAsync(broker, OutsideTopic, "22.0");
            await PublishAsClientAsync(broker, KitchenTopic, "21.5");
            break;
        default:
            await PublishAsClientAsync(broker, KitchenTopic, "21.5");
            await PublishAsClientAsync(broker, HallTopic, "19.0");
            break;
    }
}

async Task ReadAfterRestartAsync(SurlServer broker)
{
    switch (caseName)
    {
        case "every-topic":
        case "twice":
            await SubscribeToEveryTopicAsync(broker);
            break;
        case "outside":
            Console.WriteLine($"{OutsideTopic}, kept: {await DescribeRetainedMessageAsync(broker, OutsideTopic)}");
            await SubscribeAndShowAsync(broker, OutsideTopic);
            Console.WriteLine($"{KitchenTopic}, kept: {await DescribeRetainedMessageAsync(broker, KitchenTopic)}");
            break;
        case "seeded":
            Console.WriteLine($"{KitchenTopic}, kept: {await DescribeRetainedMessageAsync(broker, KitchenTopic)}");
            await SubscribeAndShowAsync(broker, KitchenTopic);
            break;
        default:
            await SubscribeAndShowAsync(broker, KitchenTopic);
            Console.WriteLine($"kept: {await DescribeRetainedMessageAsync(broker, KitchenTopic)}");
            break;
    }
}

async Task StartSecondBrokerOnFolderAsync()
{
    try
    {
        await using SurlServer secondBroker = await StartBrokerAsync(dataFolder.FullName, allowAnonymous: true);
        Console.WriteLine("second broker: started");
    }
    catch (SurlServerStartException refusal)
    {
        bool isFolderInUse = refusal.Lines[0].Contains("is in use by another surl process");
        Console.WriteLine($"second broker: exit {(int)refusal.ExitCode}, in use: {isFolderInUse}");
    }
}

async Task ShowFilesWhileRunningAndStoppedAsync(SurlServer broker)
{
    Console.WriteLine($"running: lock {File.Exists(lockFile)}, retained {File.Exists(retainedFile)}");
    await broker.DisposeAsync();
    Console.WriteLine($"stopped: lock {File.Exists(lockFile)}, retained {File.Exists(retainedFile)}");
}

// The same options every time; the folder is what is kept. RecordExchanges lets the test wait for the broker.
async Task<SurlServer> StartBrokerAsync(string? folder, bool allowAnonymous)
{
    var brokerOptions = new SurlServerOptions
    {
        ListenUrls = { "mqtt://127.0.0.1:0" },
        AllowAnonymous = allowAnonymous,
        RecordExchanges = true,
        DataDirectory = folder,
    };
    brokerOptions.Topics.Add("sensors/#;retain");
    return await SurlServer.StartAsync(brokerOptions);
}

// A restart: the old broker is disposed, which releases the folder, and the new one is a new server with its own port
// and its own record of events, so the sequence the test waits after starts again at zero.
async Task<SurlServer> RestartAsync(SurlServer oldBroker)
{
    await oldBroker.DisposeAsync();
    lastSeenSequence = 0;
    return await StartBrokerAsync(brokerFolder, allowAnonymous: true);
}

// The app's publish, as a client sends it: Curl.Api publishes with the retain flag clear. It gets no answer at QoS 0,
// so the test waits for the broker to record the end of the exchange, with a bound that only a failure reaches,
// before it stops the broker.
async Task PublishAsClientAsync(SurlServer broker, string topic, string reading)
{
    await using CurlClient client = CurlClient.Create();
    var publish = new CurlRequest(HttpMethod.Post, $"{broker.BoundUrl}{topic}")
    {
        Body = CurlContent.FromBytes(Encoding.UTF8.GetBytes(reading)),
    };
    CurlResponse sent = await client.SendAsync(publish, CancellationToken.None);
    await sent.Body.DisposeAsync();

    var exchangeEndedQuery = new SurlEventQuery
    {
        Kind = SurlEventKind.ExchangeEnded,
        AfterSequence = lastSeenSequence,
    };
    SurlEvent exchangeEnded = await broker.WaitForEventAsync(exchangeEndedQuery, TimeSpan.FromSeconds(10));
    lastSeenSequence = exchangeEnded.Sequence;
}

// A subscriber: a GET of the topic's URL answers every retained message, as the topic's two-byte length, the topic
// and the text, and returns by itself once they are sent.
async Task<string> SubscribeAsync(SurlServer broker, string topicInUrl)
{
    await using CurlClient client = CurlClient.Create();
    var subscription = new CurlRequest(HttpMethod.Get, $"{broker.BoundUrl}{topicInUrl}");
    CurlResponse response = await client.SendAsync(subscription, CancellationToken.None);
    await using Stream body = response.Body;
    using var bodyBytes = new MemoryStream();
    await body.CopyToAsync(bodyBytes);
    return Encoding.UTF8.GetString(bodyBytes.ToArray());
}

async Task SubscribeAndShowAsync(SurlServer broker, string topic)
{
    string subscriberOutput = await SubscribeAsync(broker, topic);
    Console.WriteLine($"{topic}: subscriber reads {ReadingAfterTopic(subscriberOutput, topic)}");
}

// A subscription to sensors/#, which is sensors/%23 in a URL: every kept topic, one after the other.
async Task SubscribeToEveryTopicAsync(SurlServer broker)
{
    string subscriberOutput = await SubscribeAsync(broker, "sensors/%23");
    string hallReading = caseName == "twice" ? "20.0" : "19.0";
    // Each message starts with its topic's length: 17 (\u0011) for the hall's topic, 20 (\u0014) for the kitchen's.
    bool hasHallReading = subscriberOutput.Contains("\u0011sensors/hall/temp" + hallReading);
    bool hasKitchenReading = subscriberOutput.Contains("\u0014sensors/kitchen/temp21.5");
    Console.WriteLine($"sensors/#: {subscriberOutput.Length} bytes, hall {hasHallReading}, kitchen {hasKitchenReading}");
}

// What the broker holds for a topic, read from its store with no client: null when nothing is kept.
async Task<string> DescribeRetainedMessageAsync(SurlServer broker, string topic)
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
