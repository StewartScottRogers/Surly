// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent seeds a device's retained config through surl-mcp, changes it mid-test, and reads it as the device would
// through curl-mcp, over the official MCP SDK. Run: dotnet run program.cs -- <case>
//   change     seed, device reads, change, device reads again (the default)
//   twice      two changes in a row, then a device connects
//   topics     a change to one topic leaves another's
//   clear      an empty message clears the config
//   filter     a topic outside --topic, with a curl publish and with a seeded one
//   no-retain  a broker with no ;retain at all
//   restart    a broker with a data directory, stopped and started again
//   closed     a broker with no --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "change";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

List<string> brokerArguments = ChooseBrokerArguments();
(string serverId, string brokerUrl) = await StartAsync();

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
    case "no-retain":
        await PublishThenSeedOneTopicAsync();
        break;
    case "restart":
        await SeedThenRestartTheBrokerAsync();
        break;
    case "closed":
        await SeedAsync("devices/lamp/config", "interval=60");
        await DeviceAsync("devices/lamp/config");
        break;
    default:
        await SeedThenChangeMidTestAsync();
        break;
}

return 0;

// The broker: it keeps what is published under devices/ and lets a device in with no login.
List<string> ChooseBrokerArguments()
{
    var arguments = new List<string>();
    if (scenario != "closed")
    {
        arguments.Add("--allow-anonymous");
    }

    if (scenario != "no-retain")
    {
        arguments.AddRange(["--topic", "devices/#;retain"]);
    }

    if (scenario == "restart")
    {
        // A directory on disk keeps the retained messages: state/ is in the folder the host is confined to.
        arguments.AddRange(["--directory", "state"]);
    }

    return arguments;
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
async Task PublishThenSeedOneTopicAsync()
{
    string topic = scenario == "filter" ? "lab/lamp/config" : "devices/lamp/config";
    await PublishAsync(topic, "interval=60");
    Console.WriteLine($"curl publish, kept: {await KeptAsync(topic)}");
    await SeedAsync(topic, "interval=60");
    Console.WriteLine($"seeded, kept: {await KeptAsync(topic)}");
}

async Task SeedThenRestartTheBrokerAsync()
{
    await SeedAsync("devices/lamp/config", "interval=60");
    await surl.CallToolAsync("stop_server", new Dictionary<string, object?> { ["server_id"] = serverId });
    (serverId, brokerUrl) = await StartAsync();
    Console.WriteLine($"after the restart: {await KeptAsync("devices/lamp/config")}");
}

async Task<(string ServerId, string BrokerUrl)> StartAsync()
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "mqtt://127.0.0.1:0" },
        ["arguments"] = brokerArguments,
    });
    JsonElement startedServer = started.StructuredContent!.Value;
    string startedServerId = startedServer.GetProperty("server_id").GetString()!;
    string startedBrokerUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
    return (startedServerId, startedBrokerUrl);
}

// publish_message publishes as a client would, with no client and no login; retain keeps it as the topic's message.
async Task SeedAsync(string topic, string text)
{
    CallToolResult result = await surl.CallToolAsync("publish_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
        ["payload"] = text,
        ["retain"] = true,
    });
    if (result.IsError == true)
    {
        Console.WriteLine($"publish_message {topic}: error: {result.Content.OfType<TextContentBlock>().Single().Text}");
    }
}

// The curl tool runs curl's own arguments; -s keeps the progress meter out and -S puts an error message back.
async Task<JsonElement> CurlAsync(params string[] curlArguments)
{
    string[] quietArguments = new[] { "-s", "-S" }.Concat(curlArguments).ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

// What the device reads: curl subscribes to the topic, and what comes back is the topic's two-byte length, the topic and the message.
async Task DeviceAsync(string topic)
{
    JsonElement answer = await CurlAsync(brokerUrl + topic);
    bool wasRefused = answer.GetProperty("exitCode").GetInt32() != 0;
    if (wasRefused)
    {
        string error = answer.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
        Console.WriteLine($"{topic}: device refused: exit {answer.GetProperty("exitCode")}, {error}");
        return;
    }

    string text = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string message = text.Length == 0 ? "nothing" : text[(2 + topic.Length)..];
    Console.WriteLine($"{topic}: device reads {message}");
}

// A publish as the device's own client makes it, with the retain flag clear.
async Task PublishAsync(string topic, string text)
{
    await CurlAsync("-d", text, brokerUrl + topic);
}

// What the broker holds for a topic: read_retained_message answers topic, qos and text, or retained false, which is not an error.
async Task<string> KeptAsync(string topic)
{
    CallToolResult result = await surl.CallToolAsync("read_retained_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
    });
    JsonElement kept = result.StructuredContent!.Value;
    bool isNothingRetained = kept.TryGetProperty("retained", out JsonElement retained) && !retained.GetBoolean();
    if (isNothingRetained)
    {
        return "nothing";
    }

    return $"{kept.GetProperty("text")} at QoS {kept.GetProperty("qos")}";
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
