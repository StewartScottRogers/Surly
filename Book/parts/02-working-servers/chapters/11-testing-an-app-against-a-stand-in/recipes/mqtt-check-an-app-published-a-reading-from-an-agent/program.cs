// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent checks what an app published: surl-mcp runs an MQTT broker that keeps the last reading on a topic,
// curl-mcp's curl tool stands in for the app and publishes, wait_for_event waits for the broker to apply the
// publish, and read_retained_message reads the reading the broker kept. Over the official MCP SDK.
// Run: dotnet run program.cs -- <case>
//   solution       the app publishes 21.5, the check expects 21.5 (the default)
//   wrong          the check expects 22.0
//   twice          the check runs twice: reading does not use the reading up
//   replaced       the app publishes 21.5 and then 22.0; the check expects 22.0
//   earlier        the same, and the check expects 21.5
//   nothing        the app publishes nothing
//   misspelt       the app publishes to sensors/hall/temprature; the check looks at sensors/hall/temp
//   misspelt-kept  the same, and the check looks at the misspelling
//   outside        the app publishes outside the declared filter
//   no-filter      a broker with no --topic
//   closed         a broker with no --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string KitchenTopic = "sensors/kitchen/temp";
const string HallTopic = "sensors/hall/temp";
const string MisspeltHallTopic = "sensors/hall/temprature";

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The broker: it keeps what is published under sensors/ and lets a client in with no login.
var serverArguments = new List<string>();
if (scenario != "closed")
{
    serverArguments.Add("--allow-anonymous");
}

if (scenario != "no-filter")
{
    serverArguments.AddRange(["--topic", "sensors/#;retain"]);
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "mqtt://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string brokerUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
long lastSequence = 0;

switch (scenario)
{
    case "nothing":
        return await CheckAsync(HallTopic, "19.0");
    case "misspelt":
        await AppPublishesAsync(MisspeltHallTopic, "19.0");
        return await CheckAsync(HallTopic, "19.0");
    case "misspelt-kept":
        await AppPublishesAsync(MisspeltHallTopic, "19.0");
        return await CheckAsync(MisspeltHallTopic, "19.0");
    case "outside":
        await AppPublishesAsync("lab/kitchen/temp", "21.5");
        return await CheckAsync("lab/kitchen/temp", "21.5");
    case "replaced":
        await AppPublishesAsync(KitchenTopic, "21.5");
        await AppPublishesAsync(KitchenTopic, "22.0");
        return await CheckAsync(KitchenTopic, "22.0");
    case "earlier":
        await AppPublishesAsync(KitchenTopic, "21.5");
        await AppPublishesAsync(KitchenTopic, "22.0");
        return await CheckAsync(KitchenTopic, "21.5");
    case "closed":
        await ReportTheRefusedAppAsync();
        return 0;
    case "wrong":
        await AppPublishesAsync(KitchenTopic, "21.5");
        return await CheckAsync(KitchenTopic, "22.0");
    case "twice":
        await AppPublishesAsync(KitchenTopic, "21.5");
        int firstCheck = await CheckAsync(KitchenTopic, "21.5");
        int secondCheck = await CheckAsync(KitchenTopic, "21.5");
        return firstCheck | secondCheck;
    default:
        // The app under test: one publish, as the app's own client would send it.
        await AppPublishesAsync(KitchenTopic, "21.5");
        return await CheckAsync(KitchenTopic, "21.5");
}

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}

// The curl tool runs curl's own arguments; -s keeps the progress meter out and -S puts an error message back.
async Task<JsonElement> RunCurlAsync(params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-S" }.Concat(curlArguments).ToArray(),
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

// The app is refused at its connection: no exchange to wait for, and nothing to read.
async Task ReportTheRefusedAppAsync()
{
    JsonElement refused = await RunCurlAsync("-d", "21.5", brokerUrl + KitchenTopic);
    JsonElement exitCode = refused.GetProperty("exitCode");
    string errorText = refused.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
    Console.WriteLine($"app refused: exit {exitCode}, {errorText}");
}

// The app: curl publishes with the retain flag clear. A publish at QoS 0 gets no answer, so the tool can return
// before the broker has applied it; the agent waits for the broker to record the end of that connection, with a
// bound that only a failure reaches, and never sleeps.
async Task AppPublishesAsync(string topic, string reading)
{
    await RunCurlAsync("-d", reading, brokerUrl + topic);
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_sequence"] = lastSequence,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 10000,
    });
    JsonElement found = waited.StructuredContent!.Value;
    JsonElement ended = found.TryGetProperty("event", out JsonElement innerEvent) ? innerEvent : found;
    if (!ended.TryGetProperty("sequence", out JsonElement sequence))
    {
        throw new TimeoutException("the broker did not end the app's connection in 10 s");
    }

    lastSequence = sequence.GetInt64();
}

// What the broker holds for a topic: read_retained_message answers topic, qos and text, or retained false, which is
// not an error. It reads the store with no client and no login; null means nothing is kept.
async Task<string?> KeptReadingAsync(string topic)
{
    CallToolResult result = await surl.CallToolAsync("read_retained_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
    });
    JsonElement kept = result.StructuredContent!.Value;
    bool isNothingKept = kept.TryGetProperty("retained", out JsonElement retained) && !retained.GetBoolean();
    if (isNothingKept)
    {
        return null;
    }

    return $"{kept.GetProperty("text").GetString()} at QoS {kept.GetProperty("qos")}";
}

// The agent's assertion: 0 when the broker holds the expected reading, 1 with a message that names what it holds.
async Task<int> CheckAsync(string topic, string expectedReading)
{
    string? kept = await KeptReadingAsync(topic);
    if (kept is null)
    {
        Console.WriteLine($"FAIL: nothing kept on {topic}");
        return 1;
    }

    if (kept != $"{expectedReading} at QoS 0")
    {
        Console.WriteLine($"FAIL: {topic} is {kept}, expected {expectedReading}");
        return 1;
    }

    Console.WriteLine($"ok: {topic} is {kept}");
    return 0;
}
