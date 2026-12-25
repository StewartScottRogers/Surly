// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Hosts a server that speaks GraphQL, WAMP and STOMP over WebSocket, subscribes with Curl.Api,
// publishes one message in process, and prints the conversation the server recorded.
// Run: dotnet run program.cs [-- <case>]
//   graphql   subscribe in graphql-transport-ws (the default)
//   wamp      subscribe in wamp.2.json
//   stomp     subscribe in v12.stomp
//   none      open a WebSocket that names no subprotocol
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "graphql";

// What the client opens with, the server's topic for that subscription, the message to publish there,
// and the type of the message that carries it to the client.
(string opening, string topic, string message, string deliveryType) = scenario switch
{
    "wamp" => ("wamp.2.json realm1 com.example.tick", "com/example/tick", "72", "EVENT"),
    "stomp" => ("v12.stomp /topic/ticks", "ticks", "72", "MESSAGE"),
    _ => ("graphql-transport-ws subscription { tick }", "graphql", """{"data":{"tick":1}}""", "next"),
};

var options = new SurlServerOptions
{
    ListenUrls = { "ws://127.0.0.1:0" },
    WebSocketSubprotocols = { "graphql-transport-ws", "wamp.2.json", "v12.stomp" },
    RequireWebSocketSubprotocol = true,
    RecordExchanges = true,
};
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();
using var timeLimit = new CancellationTokenSource(TimeSpan.FromSeconds(30));

var subscription = new CurlRequest(HttpMethod.Get, server.BoundUrl.ToString())
{
    ExtensionOptions = scenario == "none" ? [] : [new("ws-subprotocol", opening)],
};

CurlResponse response;
try
{
    response = await client.SendAsync(subscription, timeLimit.Token);
}
catch (CurlException refusal)
{
    Console.WriteLine($"refused: {refusal.Code} ({(int)refusal.Code}): {refusal.Message}");
    return 0;
}

// A subscription is sent only what is published after it, so wait for it first. The server records it
// just before it acts on it, so a message that is not passed on in 5 seconds is published again.
await IsRecordedWithinAsync("subscribe", TimeSpan.FromSeconds(30));
do
{
    await server.Messages.PublishAsync(topic, Encoding.UTF8.GetBytes(message));
}
while (!await IsRecordedWithinAsync(deliveryType, TimeSpan.FromSeconds(5)));

string received = await ReadUntilItHoldsAsync(message);

PrintTheConversation();
Console.WriteLine($"the client received the message: {received.Contains(message)}");
return 0;

// GraphQL writes its message types in lower case, and WAMP and STOMP in capitals.
async Task<bool> IsRecordedWithinAsync(string messageType, TimeSpan patience)
{
    long startOfWait = Stopwatch.GetTimestamp();
    while (!RecordedSteps().Any(step => step.MessageType.Equals(messageType, StringComparison.OrdinalIgnoreCase)))
    {
        if (Stopwatch.GetElapsedTime(startOfWait) > patience)
        {
            return false;
        }

        await Task.Delay(50, timeLimit.Token);
    }

    return true;
}

// The body is every message the server sends, back to back, until one of them holds the text.
async Task<string> ReadUntilItHoldsAsync(string text)
{
    var receivedSoFar = new StringBuilder();
    var buffer = new byte[4096];
    while (!receivedSoFar.ToString().Contains(text))
    {
        int count = await response.Body.ReadAsync(buffer, timeLimit.Token);
        if (count == 0)
        {
            break;
        }

        receivedSoFar.Append(Encoding.UTF8.GetString(buffer, 0, count));
    }

    return receivedSoFar.ToString();
}

IEnumerable<WebSocketSubprotocolEvent> RecordedSteps() =>
    server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.WebSocketSubprotocol })
        .OfType<WebSocketSubprotocolEvent>();

void PrintTheConversation()
{
    foreach (WebSocketSubprotocolEvent step in RecordedSteps())
    {
        string line = step.Phase switch
        {
            WebSocketSubprotocolPhase.Negotiated => $"agreed: {step.Subprotocol}",
            WebSocketSubprotocolPhase.ReceivedMessage => $"client: {step.MessageType}",
            _ => $"server: {step.MessageType}",
        };
        Console.WriteLine(line);
    }
}
