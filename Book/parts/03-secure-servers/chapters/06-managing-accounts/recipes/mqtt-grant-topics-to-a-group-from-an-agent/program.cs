// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent grants MQTT topics to groups of accounts on surl-mcp's broker and checks, with the curl tool, that a member
// of the wrong group is refused, over the official MCP SDK. Run: dotnet run program.cs -- <case>
//   solution        a sensor publishes, a dashboard reads it (the default)
//   second          another member of the sensors group publishes
//   dashboard       a dashboard publishes: dropped; a sensor subscribes: refused
//   outsider        an account in neither group publishes and subscribes
//   grown           the outsider joins the sensors group, and publishes
//   wrong-password  a wrong password
//   no-plaintext    a right password, with no --allow-plaintext-auth
//   bad-grant       three grants that name no account or group
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";
const string Topic = "plant/line1/temp";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

if (scenario == "bad-grant")
{
    await TryToStartWithBadGrantAsync("--group", "sensors=sensor1", "--topic-access", "plant/#=sensors:pub");
    await TryToStartWithBadGrantAsync("--group", "sensors=sensor1", "--topic-access", "plant/#=@robots:pub");
    await TryToStartWithBadGrantAsync("--group", "sensors=sensor1,ghost");
    return 0;
}

// The broker: four accounts, two groups, and one grant line that gives each group its right. sensor3 is in no group,
// until the "grown" case puts it in the sensors group and changes nothing else.
bool hasSensor3JoinedTheSensors = scenario == "grown";
string sensorsGroup = hasSensor3JoinedTheSensors ? "sensors=sensor1,sensor2,sensor3" : "sensors=sensor1,sensor2";
var brokerArguments = new List<string>
{
    "--user", "sensor1:s1pass", "--user", "sensor2:s2pass", "--user", "sensor3:s3pass", "--user", "dash1:d1pass",
    "--group", sensorsGroup,
    "--group", "dashboards=dash1",
    "--topic", "plant/#;retain",
    "--topic-access", "plant/#=@sensors:pub,@dashboards:sub",
};
bool shouldAllowPlaintextLogins = scenario != "no-plaintext";
if (shouldAllowPlaintextLogins)
{
    brokerArguments.Add("--allow-plaintext-auth");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "mqtt://127.0.0.1:0" },
    ["arguments"] = brokerArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string brokerUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
long lastSequence = 0;

switch (scenario)
{
    case "second":
        await PublishAsync("sensor1", "s1pass", "21");
        await PublishAsync("sensor2", "s2pass", "22");
        await ReadAsync("dash1", "d1pass");
        break;
    case "dashboard":
        await PublishAsync("sensor1", "s1pass", "22");
        await PublishAsync("dash1", "d1pass", "99");
        Console.WriteLine($"kept: {await KeptAsync()}");
        await ReadAsync("sensor1", "s1pass");
        break;
    case "outsider":
        await PublishAsync("sensor1", "s1pass", "22");
        await PublishAsync("sensor3", "s3pass", "77");
        Console.WriteLine($"kept: {await KeptAsync()}");
        await ReadAsync("sensor3", "s3pass");
        break;
    case "grown":
        await PublishAsync("sensor3", "s3pass", "23");
        await ReadAsync("dash1", "d1pass");
        break;
    case "wrong-password":
        await ReadAsync("dash1", "nope");
        break;
    case "no-plaintext":
        await ReadAsync("sensor1", "s1pass");
        break;
    default:
        await PublishAsync("sensor1", "s1pass", "21");
        await ReadAsync("dash1", "d1pass");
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

// The curl tool runs curl's own arguments: -s keeps the progress meter out, -S puts an error message back, and -u is the login.
async Task<JsonElement> RunCurlAsync(string login, params string[] curlArguments)
{
    string[] allArguments = ["-s", "-S", "-u", login, .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = allArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

// A publish is not acknowledged, so curl can return before the broker has applied it, or dropped it. The broker records
// the end of the client's connection after, and that is what the agent waits for, with a bound, not a sleep.
async Task PublishAsync(string user, string password, string text)
{
    await RunCurlAsync($"{user}:{password}", "-d", text, brokerUrl + Topic);
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_sequence"] = lastSequence,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 10_000,
    });
    JsonElement found = waited.StructuredContent!.Value;
    // The ended event may come wrapped in an "event" property or as the answer itself.
    JsonElement ended = found.TryGetProperty("event", out JsonElement wrappedEvent) ? wrappedEvent : found;
    if (!ended.TryGetProperty("sequence", out JsonElement sequence))
    {
        throw new TimeoutException("the broker did not end curl's connection in 10 s");
    }

    lastSequence = sequence.GetInt64();
}

// A subscription: what comes back is the topic's two-byte length, the topic and the message. A refusal is an exit code, not a tool error.
async Task ReadAsync(string user, string password)
{
    JsonElement answer = await RunCurlAsync($"{user}:{password}", brokerUrl + Topic);
    JsonElement exitCode = answer.GetProperty("exitCode");
    if (exitCode.GetInt32() != 0)
    {
        string error = answer.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
        Console.WriteLine($"{user} refused: exit {exitCode}, {error}");
        return;
    }

    string text = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"{user} reads {MessageIn(text)}");
}

// Past the topic's two-byte length and the topic itself is the message.
static string MessageIn(string text)
{
    if (text.Length == 0)
    {
        return "nothing";
    }

    int topicLengthAndTopic = 2 + Topic.Length;
    return text[topicLengthAndTopic..];
}

// What the broker holds for the topic: read_retained_message reads the store without a client, so without a grant.
async Task<string> KeptAsync()
{
    CallToolResult result = await surl.CallToolAsync("read_retained_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = Topic,
    });
    JsonElement kept = result.StructuredContent!.Value;
    bool isNothingRetained = kept.TryGetProperty("retained", out JsonElement retained) && !retained.GetBoolean();
    if (isNothingRetained)
    {
        return "nothing";
    }

    return kept.GetProperty("text").GetString()!;
}

// Grants and groups are checked as the broker starts, so a bad one is a tool error carrying surl's exit code and message.
async Task TryToStartWithBadGrantAsync(params string[] groupAndGrantOptions)
{
    string[] arguments = ["--user", "sensor1:s1pass", .. groupAndGrantOptions];
    CallToolResult failed = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "mqtt://127.0.0.1:0" },
        ["arguments"] = arguments,
    });
    JsonElement detail = failed.StructuredContent!.Value;
    bool isToolError = failed.IsError == true;
    string toolErrorAnswer = isToolError ? "yes" : "no";
    JsonElement exitCode = detail.GetProperty("exit_code");
    JsonElement exitCodeName = detail.GetProperty("exit_code_name");
    Console.WriteLine($"tool error: {toolErrorAnswer}, exit_code {exitCode} ({exitCodeName})");
    Console.WriteLine(failed.Content.OfType<TextContentBlock>().Single().Text);
}
