// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a server that speaks GraphQL, WAMP and STOMP over WebSocket, subscribes with one
// curl call, publishes a message with surl-mcp while that call runs, and reads what the subscriber was
// sent and which messages the server recorded.
// Run: dotnet run program.cs -- <case>
//   graphql   subscribe in graphql-transport-ws (the default)
//   wamp      subscribe in wamp.2.json
//   stomp     subscribe in v12.stomp
//   none      open a WebSocket that names no subprotocol
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "graphql";

// What the client opens with, the server's topic for that subscription, the message to publish there,
// and the type of the message that carries it to the client.
(string opening, string topic, string message, string deliveryType) = scenario switch
{
    "wamp" => ("wamp.2.json realm1 com.example.tick", "com/example/tick", "72", "EVENT"),
    "stomp" => ("v12.stomp /topic/ticks", "ticks", "72", "MESSAGE"),
    _ => ("graphql-transport-ws subscription { tick }", "graphql", """{"data":{"tick":1}}""", "next"),
};

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ws://127.0.0.1:0" },
    ["arguments"] = new[]
    {
        "--ws-subprotocol", "graphql-transport-ws",
        "--ws-subprotocol", "wamp.2.json",
        "--ws-subprotocol", "v12.stomp",
        "--ws-subprotocol-required",
    },
});
JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;

if (scenario == "none")
{
    JsonElement refusal = AnswerOf(await CallCurlAsync(["-sS", "-m", "10", serverUrl]));
    Console.WriteLine($"exitCode {refusal.GetProperty("exitCode").GetInt32()}");
    Console.WriteLine(refusal.GetProperty("standardError").GetProperty("content").GetString()!.Trim());
    return 0;
}

// The subscriber: one curl call that listens for 10 seconds. It runs while the agent goes on.
Task<CallToolResult> subscriber = CallCurlAsync(["-sS", "-m", "10", "--ws-subprotocol", opening, serverUrl]);

// A subscription is sent only what is published after it, so wait for it first. The server records it
// just before it acts on it, so a message that is not passed on in 3 seconds is published again.
await IsRecordedWithinAsync("subscribe", TimeSpan.FromSeconds(10));
bool wasPassedOn = false;
while (!wasPassedOn && !subscriber.IsCompleted)
{
    await PublishAsync();
    wasPassedOn = await IsRecordedWithinAsync(deliveryType, TimeSpan.FromSeconds(3));
}

JsonElement answer = AnswerOf(await subscriber);
string received = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
Console.WriteLine($"exitCode {answer.GetProperty("exitCode").GetInt32()}");
Console.WriteLine($"received: {received.Replace("\0", "<NUL>").Replace("\n", "|")}");
foreach (JsonElement step in await ReadTheRecordedStepsAsync())
{
    Console.WriteLine(Describe(step));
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

Task<CallToolResult> CallCurlAsync(string[] curlArguments) =>
    curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments }).AsTask();

// curl-mcp answers in text, as JSON, also when curl's exit is not 0.
static JsonElement AnswerOf(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

// get_events with this kind lists every step of the conversation, with the messages' types.
async Task<List<JsonElement>> ReadTheRecordedStepsAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "web_socket_subprotocol" },
    });
    return result.StructuredContent!.Value.GetProperty("events").EnumerateArray().ToList();
}

async Task PublishAsync() =>
    await surl.CallToolAsync("publish_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
        ["payload"] = message,
    });

// GraphQL writes its message types in lower case, and WAMP and STOMP in capitals.
async Task<bool> IsRecordedWithinAsync(string messageType, TimeSpan patience)
{
    long startOfWait = Stopwatch.GetTimestamp();
    while (Stopwatch.GetElapsedTime(startOfWait) < patience)
    {
        List<JsonElement> steps = await ReadTheRecordedStepsAsync();
        bool isRecorded = steps.Any(step =>
            step.GetProperty("message_type").GetString()!.Equals(messageType, StringComparison.OrdinalIgnoreCase));
        if (isRecorded)
        {
            return true;
        }

        await Task.Delay(100);
    }

    return false;
}

static string Describe(JsonElement step)
{
    JsonElement messageType = step.GetProperty("message_type");
    return step.GetProperty("phase").GetString() switch
    {
        "negotiated" => $"agreed: {step.GetProperty("subprotocol")}",
        "received_message" => $"client: {messageType}",
        _ => $"server: {messageType}",
    };
}
