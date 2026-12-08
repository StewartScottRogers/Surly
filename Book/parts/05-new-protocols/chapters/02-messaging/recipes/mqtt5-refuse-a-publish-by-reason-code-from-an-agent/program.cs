// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent has surl-mcp's MQTT 5 broker refuse publishes and subscribes by topic grant and reads the reason codes from
// the curl tool's answers, over the official MCP SDK. Run: dotnet run program.cs -- <case>
//   solution       ann publishes 21, bob reads it (the default)
//   outside        ann subscribes outside every grant
//   pub-only       dan, granted pub, subscribes
//   no-grant       cy, with no grant, subscribes
//   sub-only       bob, granted sub, publishes: dropped
//   no-grant-pub   cy publishes: dropped
//   wrong-password a wrong password
//   no-login       no login at all
//   clear          a right password, with no --allow-plaintext-auth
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

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "mqtt5://127.0.0.1:0" },
    ["arguments"] = BrokerArguments(),
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string brokerUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
long lastEventSequence = 0;

switch (scenario)
{
    case "outside":
        await SubscribeAsync("ann:annpw", "office/desk");
        break;
    case "pub-only":
        await SubscribeAsync("dan:danpw", Topic);
        break;
    case "no-grant":
        await SubscribeAsync("cy:cypw", Topic);
        break;
    case "sub-only":
        await ShowUngrantedPublishDroppedAsync("bob:bobpw", "99");
        break;
    case "no-grant-pub":
        await ShowUngrantedPublishDroppedAsync("cy:cypw", "77");
        break;
    case "wrong-password":
        await SubscribeAsync("ann:wrong", Topic);
        break;
    case "no-login":
        await SubscribeAsync(null, Topic);
        break;
    case "clear":
        await SubscribeAsync("ann:annpw", Topic);
        break;
    default:
        await PublishAsync("ann:annpw", "21");
        await SubscribeAsync("bob:bobpw", Topic);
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

// The broker: four accounts and one grant line that gives each its right. --mqtt5-disconnect-after-retained ends a
// subscription once the retained messages are sent, so the curl tool returns instead of waiting.
List<string> BrokerArguments()
{
    var brokerArguments = new List<string>
    {
        "--user", "ann:annpw", "--user", "bob:bobpw", "--user", "cy:cypw", "--user", "dan:danpw",
        "--topic-access", "plant/#=ann:pubsub,bob:sub,dan:pub",
        "--topic", "plant/#;retain",
        "--mqtt5-disconnect-after-retained",
    };
    bool shouldAllowPlaintextLogin = scenario != "clear";
    if (shouldAllowPlaintextLogin)
    {
        brokerArguments.Add("--allow-plaintext-auth");
    }

    return brokerArguments;
}

// ann publishes 21 first, then an account without the pub right publishes over it; both a subscriber and the store
// show 21 survived.
async Task ShowUngrantedPublishDroppedAsync(string ungrantedLogin, string payload)
{
    await PublishAsync("ann:annpw", "21");
    await PublishAsync(ungrantedLogin, payload);
    await SubscribeAsync("ann:annpw", Topic);
    Console.WriteLine($"kept: {await RetainedTextAsync()}");
}

// The curl tool runs curl's own arguments: -s keeps the progress meter out, -S puts an error message back, and -u is the login.
async Task<JsonElement> RunCurlAsync(string? login, params string[] curlArguments)
{
    var allArguments = new List<string> { "-s", "-S" };
    if (login is not null)
    {
        allArguments.AddRange(["-u", login]);
    }

    allArguments.AddRange(curlArguments);
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = allArguments.ToArray() });
    string answerJson = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerJson).RootElement;
}

// A publish at quality of service 0 is not answered, so curl can return before the broker has applied it or dropped it.
// The broker records the end of the client's connection after, and that is what the agent waits for, with a bound.
async Task PublishAsync(string login, string payload)
{
    await RunCurlAsync(login, "-d", payload, brokerUrl + Topic);
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_sequence"] = lastEventSequence,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 10000,
    });
    JsonElement found = waited.StructuredContent!.Value;
    JsonElement endedEvent = found.TryGetProperty("event", out JsonElement innerEvent) ? innerEvent : found;
    if (!endedEvent.TryGetProperty("sequence", out JsonElement sequence))
    {
        throw new TimeoutException("the broker did not end curl's connection in 10 s");
    }

    lastEventSequence = sequence.GetInt64();
}

// A subscription: the retained message, the payload alone. A refusal is an exit code and a message, not a tool error.
async Task SubscribeAsync(string? login, string topic)
{
    string accountName = login?.Split(':')[0] ?? "anonymous";
    JsonElement answer = await RunCurlAsync(login, brokerUrl + topic);
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    if (exitCode != 0)
    {
        string errorMessage = answer.GetProperty("standardError").GetProperty("content").GetString()?.TrimEnd() ?? "";
        Console.WriteLine($"{accountName} refused: exit {exitCode}, {errorMessage}");
        return;
    }

    string payload = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string shownPayload = payload.Length == 0 ? "nothing" : payload;
    Console.WriteLine($"{accountName} reads {shownPayload}");
}

// What the broker holds for the topic: read_retained_message reads the store without a client, so without a grant.
async Task<string> RetainedTextAsync()
{
    CallToolResult result = await surl.CallToolAsync("read_retained_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = Topic,
    });
    JsonElement retainedMessage = result.StructuredContent!.Value;
    bool isNothingRetained = retainedMessage.TryGetProperty("retained", out JsonElement retained) && !retained.GetBoolean();
    if (isNothingRetained)
    {
        return "nothing";
    }

    return retainedMessage.GetProperty("text").GetString()!;
}
