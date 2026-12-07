// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests that retained readings survive a restart: surl-mcp runs an MQTT broker whose --directory keeps them
// on disk, curl-mcp's curl tool publishes and subscribes, stop_server and a second start_server on the same folder
// restart it, and read_retained_message reads the same reading. Over the official MCP SDK.
// Run: dotnet run program.cs -- <case>
//   restart       publish two readings, restart, a subscriber reads the kitchen's (the default)
//   every-topic   the restart, then a subscription to sensors/# reads both
//   on-disk       the folder's files, while the broker runs and after it stops
//   outside       a publish outside the declared filter is not there after the restart
//   seeded        a reading seeded with publish_message is there after the restart
//   twice         a new reading after the restart, a second restart, and the subscription
//   memory-holds  the same broker with no --directory, before the restart
//   memory        the same, after the restart
//   in-use        a second broker on the folder while the first runs
//   missing       a --directory that does not exist
//   closed        a broker with no --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string KitchenTopic = "sensors/kitchen/temp";
const string HallTopic = "sensors/hall/temp";
const string OutsideTopic = "lab/kitchen/temp";

string caseName = args.Length > 0 ? args[0] : "restart";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. The retained messages go in a
// folder of their own under it, made for this case and removed at the end.
string workingFolder = Directory.GetCurrentDirectory();
string stateFolder = Path.Combine(workingFolder, "state-" + caseName);
Directory.CreateDirectory(stateFolder);
string retainedFile = Path.Combine(stateFolder, ".surl", "bus", "retained");
string lockFile = Path.Combine(stateFolder, ".surl", "lock");

await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

bool isKeptOnDisk = !caseName.StartsWith("memory");
string? brokerFolder = isKeptOnDisk ? stateFolder : null;
string serverId = "";
string brokerUrl = "";
long lastSeenSequence = 0;

try
{
    await StartBrokerAsync(brokerFolder, allowAnonymous: caseName != "closed");
    await RunCaseAsync();
    return 0;
}
finally
{
    // The folder is released before the program deletes it.
    await StopBrokerAsync();
    Directory.Delete(stateFolder, true);
}

async Task RunCaseAsync()
{
    if (caseName == "missing")
    {
        await StartOnMissingFolderAsync();
        return;
    }

    if (caseName == "closed")
    {
        await PublishToClosedBrokerAsync();
        return;
    }

    await PublishReadingsAsync();

    switch (caseName)
    {
        case "memory-holds":
            await SubscribeAndShowAsync(KitchenTopic);
            return;
        case "in-use":
            await StartSecondBrokerOnFolderAsync();
            return;
        case "on-disk":
            await ShowFilesWhileRunningAndStoppedAsync();
            return;
    }

    // The restart: stop the broker, start another on the same folder, with the same options.
    await RestartBrokerAsync();

    if (caseName == "twice")
    {
        // The restarted broker keeps what is published to it: replace the hall's reading, restart again.
        await PublishAsClientAsync(HallTopic, "20.0");
        await RestartBrokerAsync();
    }

    await ReadAfterRestartAsync();
}

async Task PublishReadingsAsync()
{
    switch (caseName)
    {
        case "seeded":
            // A seed is not a client's publish: retain true sets the flag itself, and the broker writes it to disk.
            await SeedAsync(KitchenTopic, "21.5");
            break;
        case "outside":
            await PublishAsClientAsync(OutsideTopic, "22.0");
            await PublishAsClientAsync(KitchenTopic, "21.5");
            break;
        default:
            await PublishAsClientAsync(KitchenTopic, "21.5");
            await PublishAsClientAsync(HallTopic, "19.0");
            break;
    }
}

async Task ReadAfterRestartAsync()
{
    switch (caseName)
    {
        case "every-topic":
        case "twice":
            await SubscribeToEveryTopicAsync();
            break;
        case "outside":
            Console.WriteLine($"{OutsideTopic}, kept: {await DescribeRetainedMessageAsync(OutsideTopic)}");
            await SubscribeAndShowAsync(OutsideTopic);
            Console.WriteLine($"{KitchenTopic}, kept: {await DescribeRetainedMessageAsync(KitchenTopic)}");
            break;
        case "seeded":
            Console.WriteLine($"{KitchenTopic}, kept: {await DescribeRetainedMessageAsync(KitchenTopic)}");
            await SubscribeAndShowAsync(KitchenTopic);
            break;
        default:
            await SubscribeAndShowAsync(KitchenTopic);
            Console.WriteLine($"kept: {await DescribeRetainedMessageAsync(KitchenTopic)}");
            break;
    }
}

async Task StartOnMissingFolderAsync()
{
    CallToolResult attempt = await CallStartServerAsync(Path.Combine(stateFolder, "nosuch"), allowAnonymous: true);
    JsonElement refusal = attempt.StructuredContent!.Value;
    JsonElement exitCode = refusal.GetProperty("exit_code");
    string firstLine = refusal.GetProperty("lines")[0].GetString()!;
    bool couldNotOpen = firstLine.Contains("Could not open directory");
    Console.WriteLine($"exit {exitCode}, could not open: {couldNotOpen}");
}

// The client is refused at its connection: no exchange to wait for, and nothing to read.
async Task PublishToClosedBrokerAsync()
{
    JsonElement curlAnswer = await RunCurlAsync("-d", "21.5", brokerUrl + KitchenTopic);
    JsonElement exitCode = curlAnswer.GetProperty("exitCode");
    string errorMessage = curlAnswer.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
    Console.WriteLine($"client refused: exit {exitCode}, {errorMessage}");
}

async Task StartSecondBrokerOnFolderAsync()
{
    CallToolResult attempt = await CallStartServerAsync(stateFolder, allowAnonymous: true);
    bool wasRefused = attempt.IsError is true;
    if (!wasRefused)
    {
        Console.WriteLine("second broker: started");
        return;
    }

    JsonElement refusal = attempt.StructuredContent!.Value;
    JsonElement exitCode = refusal.GetProperty("exit_code");
    string firstLine = refusal.GetProperty("lines")[0].GetString()!;
    bool isFolderInUse = firstLine.Contains("is in use by another surl process");
    Console.WriteLine($"second broker: exit {exitCode}, in use: {isFolderInUse}");
}

async Task ShowFilesWhileRunningAndStoppedAsync()
{
    Console.WriteLine($"running: lock {File.Exists(lockFile)}, retained {File.Exists(retainedFile)}");
    await StopBrokerAsync();
    Console.WriteLine($"stopped: lock {File.Exists(lockFile)}, retained {File.Exists(retainedFile)}");
}

// The same options every time; the folder is what is kept.
async Task<CallToolResult> CallStartServerAsync(string? dataFolder, bool allowAnonymous)
{
    var brokerArguments = new List<string> { "--topic", "sensors/#;retain" };
    if (allowAnonymous)
    {
        brokerArguments.Add("--allow-anonymous");
    }

    if (dataFolder is not null)
    {
        brokerArguments.AddRange(["--directory", dataFolder]);
    }

    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "mqtt://127.0.0.1:0" },
        ["arguments"] = brokerArguments,
    });
}

// The broker the program works with: its id, for the tools that name a server, and the URL it bound.
async Task StartBrokerAsync(string? dataFolder, bool allowAnonymous)
{
    CallToolResult started = await CallStartServerAsync(dataFolder, allowAnonymous);
    JsonElement startedBroker = started.StructuredContent!.Value;
    serverId = startedBroker.GetProperty("server_id").GetString()!;
    brokerUrl = startedBroker.GetProperty("bound_urls")[0].GetString()!;
}

// stop_server stops the broker, which releases the folder.
async Task StopBrokerAsync()
{
    bool isBrokerRunning = serverId != "";
    if (!isBrokerRunning)
    {
        return;
    }

    await surl.CallToolAsync("stop_server", new Dictionary<string, object?> { ["server_id"] = serverId });
    serverId = "";
}

// A restart: the old broker is stopped, and the new one is a new server with its own id, port and record of events,
// so the sequence the agent waits after starts again at zero.
async Task RestartBrokerAsync()
{
    await StopBrokerAsync();
    lastSeenSequence = 0;
    await StartBrokerAsync(brokerFolder, allowAnonymous: true);
}

async Task SeedAsync(string topic, string reading)
{
    await surl.CallToolAsync("publish_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
        ["payload"] = reading,
        ["retain"] = true,
    });
}

// The app's publish: curl sends it with the retain flag clear. It gets no answer at QoS 0, so the agent waits for the
// broker to record the end of curl's connection, with a bound that only a failure reaches, before it stops the broker.
async Task PublishAsClientAsync(string topic, string reading)
{
    await RunCurlAsync("-d", reading, brokerUrl + topic);
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_sequence"] = lastSeenSequence,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 10000,
    });
    JsonElement waitAnswer = waited.StructuredContent!.Value;
    JsonElement endedEvent = waitAnswer.TryGetProperty("event", out JsonElement wrappedEvent) ? wrappedEvent : waitAnswer;
    bool hasConnectionEnded = endedEvent.TryGetProperty("sequence", out JsonElement endedSequence);
    if (!hasConnectionEnded)
    {
        throw new TimeoutException("the broker did not end curl's connection in 10 s");
    }

    lastSeenSequence = endedSequence.GetInt64();
}

// A subscriber: curl subscribes, and what comes back is each retained message as the topic's two-byte length, the
// topic and the text; the call returns by itself once they are sent.
async Task<string> SubscribeAsync(string topicInUrl)
{
    JsonElement curlAnswer = await RunCurlAsync(brokerUrl + topicInUrl);
    return curlAnswer.GetProperty("standardOutput").GetProperty("content").GetString()!;
}

async Task SubscribeAndShowAsync(string topic)
{
    string subscriberOutput = await SubscribeAsync(topic);
    Console.WriteLine($"{topic}: subscriber reads {ReadingAfterTopic(subscriberOutput, topic)}");
}

// A subscription to sensors/#, which is sensors/%23 in a URL: every kept topic, one after the other.
async Task SubscribeToEveryTopicAsync()
{
    string subscriberOutput = await SubscribeAsync("sensors/%23");
    string hallReading = caseName == "twice" ? "20.0" : "19.0";
    // Each message starts with its topic's length: 17 (\u0011) for the hall's topic, 20 (\u0014) for the kitchen's.
    bool hasHallReading = subscriberOutput.Contains("\u0011sensors/hall/temp" + hallReading);
    bool hasKitchenReading = subscriberOutput.Contains("\u0014sensors/kitchen/temp21.5");
    Console.WriteLine($"sensors/#: {subscriberOutput.Length} bytes, hall {hasHallReading}, kitchen {hasKitchenReading}");
}

// What the broker holds for a topic: read_retained_message answers topic, qos and text, or retained false, which is
// not an error. It reads the store with no client.
async Task<string> DescribeRetainedMessageAsync(string topic)
{
    CallToolResult result = await surl.CallToolAsync("read_retained_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
    });
    JsonElement retainedMessage = result.StructuredContent!.Value;
    bool isNothingRetained = retainedMessage.TryGetProperty("retained", out JsonElement retained) && !retained.GetBoolean();
    if (isNothingRetained)
    {
        return "nothing";
    }

    string reading = retainedMessage.GetProperty("text").GetString()!;
    return $"{reading} at QoS {retainedMessage.GetProperty("qos")}";
}

// The curl tool runs curl's own arguments; -s keeps the progress meter out and -S puts an error message back.
async Task<JsonElement> RunCurlAsync(params string[] curlArguments)
{
    string[] silentButShowErrors = ["-s", "-S", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = silentButShowErrors,
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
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
