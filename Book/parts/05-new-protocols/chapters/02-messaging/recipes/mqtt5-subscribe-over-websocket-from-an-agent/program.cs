// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent has surl-mcp's broker serve MQTT 5 over TCP and over WebSocket, publishes over one and reads over the other
// with the curl tool, over the official MCP SDK. Run: dotnet run program.cs -- <case>
//   solution    a message published over TCP is read over WebSocket (the default)
//   to-tcp      a message published over WebSocket is read over TCP
//   later       the same message is read twice, by two clients
//   wildcard    two topics are read with one filter
//   outside     a topic outside the filter keeps nothing
//   clear       an empty publish over WebSocket clears a topic
//   plain       a WebSocket client that is not an MQTT client
//   other-path  a WebSocket upgrade to another path
//   no-login    an account broker, a client with no login
//   clear-text  an account broker, the right password over the WebSocket
//   allowed     the same, with --allow-plaintext-auth
//   wrong       the same, with a wrong password
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";
bool hasAccounts = scenario is "no-login" or "clear-text" or "allowed" or "wrong";
bool shouldAllowPlaintextLogin = scenario is "allowed" or "wrong";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "mqtt5://127.0.0.1:0", "mqtt5+ws://127.0.0.1:0" },
    ["arguments"] = BrokerArguments(),
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string tcpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string webSocketUrl = startedServer.GetProperty("bound_urls")[1].GetString()!;
string plainWebSocketUrl = webSocketUrl.Replace("mqtt5+ws://", "ws://");
long lastEventSequence = 0;

switch (scenario)
{
    case "to-tcp":
        await PublishAsync(webSocketUrl, "dash/humidity", "22");
        await SubscribeAsync("device", tcpUrl, "dash/humidity");
        break;
    case "later":
        await PublishAsync(tcpUrl, "dash/temp", "21");
        await SubscribeAsync("first", webSocketUrl, "dash/temp");
        await SubscribeAsync("second", webSocketUrl, "dash/temp");
        break;
    case "wildcard":
        await PublishAsync(tcpUrl, "dash/temp", "21");
        await PublishAsync(tcpUrl, "dash/humidity", "22");
        await SubscribeAsync("dashboard", webSocketUrl, "dash/%23", shouldSortPayloads: true);
        break;
    case "outside":
        await PublishAsync(tcpUrl, "lab/temp", "5");
        await SubscribeAsync("dashboard", webSocketUrl, "lab/temp");
        break;
    case "clear":
        await PublishAsync(tcpUrl, "dash/temp", "21");
        await PublishAsync(webSocketUrl, "dash/temp", "");
        await SubscribeAsync("device", tcpUrl, "dash/temp");
        break;
    case "plain":
        await TryUpgradeAsync("mqtt-less client", plainWebSocketUrl + "mqtt");
        break;
    case "other-path":
        await TryUpgradeAsync("other path", plainWebSocketUrl + "other");
        break;
    case "no-login":
        await SubscribeAsync("anonymous", webSocketUrl, "dash/temp");
        break;
    case "clear-text":
        await SubscribeAsync("ann", webSocketUrl, "dash/temp", "ann:s3cret");
        break;
    case "allowed":
        await PublishAsync(webSocketUrl, "dash/temp", "21", "ann:s3cret");
        await SubscribeAsync("ann", webSocketUrl, "dash/temp", "ann:s3cret");
        break;
    case "wrong":
        await SubscribeAsync("ann", webSocketUrl, "dash/temp", "ann:wrong");
        break;
    default:
        await PublishAsync(tcpUrl, "dash/temp", "21");
        await SubscribeAsync("dashboard", webSocketUrl, "dash/temp");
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

// One broker on two listen URLs, one message bus: MQTT 5 over TCP for the devices and over WebSocket for the dashboard.
// --mqtt5-disconnect-after-retained ends a subscription once the retained messages are sent, so the curl tool returns.
List<string> BrokerArguments()
{
    var brokerArguments = new List<string> { "--topic", "dash/#;retain", "--mqtt5-disconnect-after-retained" };
    if (hasAccounts)
    {
        brokerArguments.AddRange(["--user", "ann:s3cret"]);
    }
    else
    {
        brokerArguments.Add("--allow-anonymous");
    }

    if (shouldAllowPlaintextLogin)
    {
        brokerArguments.Add("--allow-plaintext-auth");
    }

    return brokerArguments;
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

// A publish at quality of service 0 is not answered, so curl can return before the broker has applied it. The broker
// records the end of the client's connection after, and that is what the agent waits for, with a bound, not a sleep.
async Task PublishAsync(string listenerUrl, string topic, string payload, string? login = null)
{
    await RunCurlAsync(login, "-d", payload, listenerUrl + topic);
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

// A subscription: the retained messages, the payloads alone. A refusal is an exit code and a message, not a tool error.
async Task SubscribeAsync(string clientName, string listenerUrl, string topic, string? login = null, bool shouldSortPayloads = false)
{
    JsonElement answer = await RunCurlAsync(login, listenerUrl + topic);
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    if (exitCode != 0)
    {
        Console.WriteLine($"{clientName} refused: exit {exitCode}, {ErrorMessageIn(answer)}");
        return;
    }

    string payloads = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    if (shouldSortPayloads)
    {
        payloads = SortTwoCharacterPayloads(payloads);
    }

    string shownPayloads = payloads.Length == 0 ? "nothing" : payloads;
    Console.WriteLine($"{clientName} reads {shownPayloads}");
}

// Two payloads arrive one after the other, in no promised order: show them in a fixed one.
static string SortTwoCharacterPayloads(string payloads)
{
    IEnumerable<string> sortedPayloads = Enumerable
        .Range(0, payloads.Length / 2)
        .Select(index => payloads.Substring(index * 2, 2))
        .Order();
    return string.Concat(sortedPayloads);
}

// A WebSocket client that is not an MQTT client: the upgrade is refused, and the refusal is an exit code.
async Task TryUpgradeAsync(string clientName, string url)
{
    JsonElement answer = await RunCurlAsync(null, url);
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    Console.WriteLine($"{clientName} refused: exit {exitCode}, {ErrorMessageIn(answer)}");
}

static string ErrorMessageIn(JsonElement answer)
{
    return answer.GetProperty("standardError").GetProperty("content").GetString()?.TrimEnd() ?? "";
}
