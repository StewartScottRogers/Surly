// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts one surl-mcp broker that serves MQTT 3.1.1 and MQTT 5 over one bus, plays an old and a new device
// against it with curl-mcp's curl tool, and reads what the broker kept. Run: dotnet run program.cs -- <case> [version]
//   old-to-new       the old device publishes, the new one subscribes
//   new-to-old       the new device publishes, the old one subscribes
//   replaced         the old device publishes over what the new one left
//   clear            the new device clears the topic, the old one subscribes
//   outside          a publish outside the --topic filter, kept by neither
//   login            one account, the same login on both versions
//   wrong-password   mqtt | mqtt5: a wrong password
//   no-login         mqtt | mqtt5: no user name
//   clear-password   mqtt | mqtt5: the right password, with no --allow-plaintext-auth
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string HallTemperature = "plant/hall/temp";
const string LampTemperature = "plant/lamp/temp";
const string GardenTemperature = "garden/temp";
const string LampLogin = "lamp:s3cret";
const string NoLogin = "";

string scenario = args[0];
string version = args.Length > 1 ? args[1] : "mqtt";
bool needsAccounts = scenario is "login" or "wrong-password" or "no-login" or "clear-password";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "mqtt://127.0.0.1:0", "mqtt5://127.0.0.1:0" },
    ["arguments"] = BuildSurlArguments(),
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string oldDeviceUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string newDeviceUrl = startedServer.GetProperty("bound_urls")[1].GetString()!;
long lastSequence = 0;

switch (scenario)
{
    case "old-to-new":
        await PublishAsync("mqtt", oldDeviceUrl + HallTemperature, "68");
        await SubscribeAsync("mqtt5", newDeviceUrl + HallTemperature);
        await ReportRetainedAsync(HallTemperature);
        break;
    case "new-to-old":
        await PublishAsync("mqtt5", newDeviceUrl + HallTemperature, "71");
        await SubscribeAsync("mqtt", oldDeviceUrl + HallTemperature);
        break;
    case "replaced":
        await PublishAsync("mqtt5", newDeviceUrl + HallTemperature, "71");
        await PublishAsync("mqtt", oldDeviceUrl + HallTemperature, "72");
        await SubscribeAsync("mqtt5", newDeviceUrl + HallTemperature);
        break;
    case "clear":
        await PublishAsync("mqtt", oldDeviceUrl + HallTemperature, "71");
        await PublishAsync("mqtt5", newDeviceUrl + HallTemperature, "");
        await SubscribeAsync("mqtt", oldDeviceUrl + HallTemperature);
        await ReportRetainedAsync(HallTemperature);
        break;
    case "outside":
        await PublishAsync("mqtt5", newDeviceUrl + GardenTemperature, "5");
        await SubscribeAsync("mqtt", oldDeviceUrl + GardenTemperature);
        await ReportRetainedAsync(GardenTemperature);
        break;
    case "login":
        await PublishAsync("mqtt", oldDeviceUrl + LampTemperature, "21", LampLogin);
        await SubscribeAsync("mqtt5", newDeviceUrl + LampTemperature, LampLogin);
        break;
    default:
        await PublishWithTheScenariosLoginAsync();
        break;
}

return 0;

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

// One broker, two listeners: bound_urls[0] is MQTT 3.1.1 and [1] is MQTT 5, on one bus. --topic keeps what a device
// publishes under plant, and --mqtt5-disconnect-after-retained ends an MQTT 5 subscription once it has been sent.
List<string> BuildSurlArguments()
{
    var surlArguments = new List<string> { "--topic", "plant/#;retain", "--mqtt5-disconnect-after-retained" };
    if (!needsAccounts)
    {
        surlArguments.Add("--allow-anonymous");
        return surlArguments;
    }

    surlArguments.AddRange(["--user", LampLogin]);
    bool shouldAllowPlaintextPasswords = scenario != "clear-password";
    if (shouldAllowPlaintextPasswords)
    {
        surlArguments.Add("--allow-plaintext-auth");
    }

    return surlArguments;
}

// wrong-password, no-login and clear-password: one publish on the chosen version, then what the broker kept.
async Task PublishWithTheScenariosLoginAsync()
{
    string login = scenario switch
    {
        "no-login" => NoLogin,
        "wrong-password" => "lamp:wrong",
        _ => LampLogin,
    };
    string deviceUrl = version == "mqtt5" ? newDeviceUrl : oldDeviceUrl;
    await PublishAsync(version, deviceUrl + LampTemperature, "1", login);
    await ReportRetainedAsync(LampTemperature);
}

// read_retained_message answers topic, qos and text, or retained false, which is a result and not an error.
async Task ReportRetainedAsync(string topic)
{
    CallToolResult result = await surl.CallToolAsync("read_retained_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
    });
    JsonElement retained = result.StructuredContent!.Value;
    if (!retained.TryGetProperty("text", out JsonElement text))
    {
        Console.WriteLine($"{topic}: nothing retained");
        return;
    }

    Console.WriteLine($"{topic}: text {text.GetString()}, qos {retained.GetProperty("qos")}");
}

static string[] WithLogin(string login, params string[] curlArguments) =>
    login == NoLogin ? curlArguments : ["-u", login, .. curlArguments];

async Task PublishAsync(string versionLabel, string url, string message, string login = NoLogin)
{
    JsonElement answer = await RunCurlAsync(WithLogin(login, "-d", message, url));
    string sent = message == "" ? "an empty message" : message;
    string error = answer.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
    string errorNote = error == "" ? "" : $" ({error})";
    Console.WriteLine($"curl {versionLabel} publish {sent}: exit {answer.GetProperty("exitCode")}{errorNote}");
}

async Task SubscribeAsync(string versionLabel, string url, string login = NoLogin)
{
    JsonElement answer = await RunCurlAsync(WithLogin(login, url));
    string output = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string seen = DescribeSubscriberOutput(versionLabel, output);
    Console.WriteLine($"curl {versionLabel} subscribe: exit {answer.GetProperty("exitCode")}, {seen}");
}

// An MQTT 5 subscriber is written the payload alone; an MQTT 3.1.1 one the topic's length in two bytes, the topic, then the payload.
static string DescribeSubscriberOutput(string versionLabel, string output)
{
    if (output == "")
    {
        return "nothing";
    }

    if (versionLabel != "mqtt")
    {
        return output;
    }

    int topicLength = (output[0] << 8) | output[1];
    string topic = output.Substring(2, topicLength);
    string payload = output[(2 + topicLength)..];
    return $"length {topicLength}, topic {topic}, payload {payload}";
}

// The curl tool runs curl's own arguments; -s keeps the progress meter out and -S puts an error message back.
async Task<JsonElement> RunCurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-S" }.Concat(curlArguments).ToArray(),
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement.Clone();
    await WaitForTheBrokerToEndTheConnectionAsync();
    return answer;
}

// A QoS 0 publish is not acknowledged, so curl can return before the broker has kept it. The broker
// records the end of each client's connection, after what it sent is applied: wait for that, not a sleep.
async Task WaitForTheBrokerToEndTheConnectionAsync()
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_sequence"] = lastSequence,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 10000,
    });
    JsonElement found = waited.StructuredContent!.Value;
    JsonElement ended = found.TryGetProperty("event", out JsonElement wrappedEvent) ? wrappedEvent : found;
    if (!ended.TryGetProperty("sequence", out JsonElement sequence))
    {
        throw new TimeoutException("the broker did not end curl's connection in 10 s");
    }

    lastSequence = sequence.GetInt64();
}
