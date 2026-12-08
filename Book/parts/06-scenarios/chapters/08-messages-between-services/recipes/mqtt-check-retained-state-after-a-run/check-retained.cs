// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs a few devices against surl-mcp's MQTT broker, then checks the state each left
// behind by reading every topic's retained message, over the official MCP SDK.
// Run: dotnet run check-retained.cs -- <case>
//   ok         every device ends in the state expected (the default)
//   wrong      the heater is left on
//   silent     the pump never reports
//   outside    a device reports on a topic the broker was not told to keep
//   no-retain  a broker started without retain
//   refused    a broker started without --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "ok";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string here = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "mqtt://127.0.0.1:0" },
    ["arguments"] = ChooseBrokerArguments(scenario),
});
JsonElement startedBroker = started.StructuredContent!.Value;
string serverId = startedBroker.GetProperty("server_id").GetString()!;
string broker = startedBroker.GetProperty("bound_urls")[0].GetString()!;

long lastSequence = 0;
foreach ((string topic, string state) in PlanTheRun(scenario))
{
    JsonElement answer = await PublishStateAsync(topic, state);
    if (scenario == "refused")
    {
        Console.WriteLine($"publish {topic}: exitCode {answer.GetProperty("exitCode")}");
    }

    lastSequence = await WaitForTheConnectionToEndAsync(topic, lastSequence);
}

Dictionary<string, string> expectedStates = ChooseExpectedStates(scenario);
int wrongTopicCount = 0;
foreach ((string topic, string expectedState) in expectedStates)
{
    bool isKeptAsExpected = await CheckRetainedStateAsync(topic, expectedState);
    if (!isKeptAsExpected)
    {
        wrongTopicCount++;
    }
}

if (wrongTopicCount > 0)
{
    Console.WriteLine($"{wrongTopicCount} of {expectedStates.Count} topics are wrong");
    return 1;
}

Console.WriteLine("every device left the state it should");
return 0;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = here },
    });
    return await McpClient.CreateAsync(transport);
}

// surl-mcp: an MQTT broker that keeps what is published under devices/ and lets devices in without a login.
static List<string> ChooseBrokerArguments(string scenario) => scenario switch
{
    "no-retain" => ["--allow-anonymous"],
    "refused" => ["--topic", "devices/#;retain"],
    _ => ["--allow-anonymous", "--topic", "devices/#;retain"],
};

// The lamp reports twice, and the second report is the one that counts.
static List<(string Topic, string State)> PlanTheRun(string scenario)
{
    string heaterState = scenario == "wrong" ? "on" : "off";
    var run = new List<(string Topic, string State)>
    {
        ("devices/lamp/state", "on"),
        ("devices/lamp/state", "off"),
        ("devices/door/state", "closed"),
        ("devices/heater/state", heaterState),
    };
    if (scenario == "outside")
    {
        run.Add(("lab/heater/state", "on"));
    }

    return run;
}

// What each topic should hold once the run is over.
static Dictionary<string, string> ChooseExpectedStates(string scenario)
{
    var expected = new Dictionary<string, string>
    {
        ["devices/lamp/state"] = "off",
        ["devices/door/state"] = "closed",
        ["devices/heater/state"] = "off",
    };
    if (scenario == "silent")
    {
        expected["devices/pump/state"] = "off";
    }

    if (scenario == "outside")
    {
        expected["lab/heater/state"] = "off";
    }

    return expected;
}

// A device publishes with curl-mcp's curl tool, as curl -d <state> mqtt://host/<topic>.
async Task<JsonElement> PublishStateAsync(string topic, string state)
{
    CallToolResult sent = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-d", state, broker + topic },
    });
    string answerText = sent.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

// A QoS 0 publish is not acknowledged, so curl can return before the broker has kept it. The broker
// records the end of each device's connection, after what it sent is applied: wait for that, not a sleep.
async Task<long> WaitForTheConnectionToEndAsync(string topic, long afterSequence)
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_sequence"] = afterSequence,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 10000,
    });
    JsonElement found = waited.StructuredContent!.Value;
    JsonElement endedEvent = found.TryGetProperty("event", out JsonElement inner) ? inner : found;
    if (!endedEvent.TryGetProperty("sequence", out JsonElement sequence))
    {
        throw new TimeoutException($"the broker did not end the connection for {topic} in 10 s");
    }

    return sequence.GetInt64();
}

// The check: what the topic should hold, against what the broker kept. Prints one line either way.
async Task<bool> CheckRetainedStateAsync(string topic, string expectedState)
{
    CallToolResult read = await surl.CallToolAsync("read_retained_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
    });
    JsonElement kept = read.StructuredContent!.Value;

    bool isNothingRetained = kept.TryGetProperty("retained", out JsonElement retained) && !retained.GetBoolean();
    if (isNothingRetained)
    {
        Console.WriteLine($"{topic}: nothing retained, expected {expectedState}");
        return false;
    }

    string? keptState = kept.GetProperty("text").GetString();
    if (keptState != expectedState)
    {
        Console.WriteLine($"{topic}: {keptState}, expected {expectedState}");
        return false;
    }

    Console.WriteLine($"{topic}: {expectedState}");
    return true;
}
