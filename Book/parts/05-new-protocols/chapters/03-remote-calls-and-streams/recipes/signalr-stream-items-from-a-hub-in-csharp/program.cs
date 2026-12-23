// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Hosts a SignalR hub with Surl.Api and consumes its Count stream, item by item, over a WebSocket,
// speaking the hub protocol by hand (Curl.Api does not send the call message for signalr://).
// Run: dotnet run program.cs [-- case]
//   (no argument)    stream Count with 5
//   empty            stream Count with 0
//   unknown-method   stream a method the hub does not have
//   wrong-type       invoke Count as an ordinary call, then stream Echo
//   invalid-argument stream Count with -1
//   refused          negotiate with a hub that allows no anonymous client
#:package Surly.Surl.Api@0.4.0-preview.29

using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json.Nodes;
using Surl.Api;

// The hub protocol's message types, and the record separator that ends each message.
const int InvocationMessage = 1;
const int StreamItemMessage = 2;
const int CompletionMessage = 3;
const int StreamInvocationMessage = 4;
const char RecordSeparator = '\u001e';
const int CurlHttpReturnedError = 22;

string scenario = args.Length > 0 ? args[0] : "count";

// The hub, in-process, on a free port. AllowAnonymous is --allow-anonymous: without it negotiating is refused.
var options = new SurlServerOptions
{
    ListenUrls = { "signalr://127.0.0.1:0" },
    AllowAnonymous = scenario != "refused",
};
await using SurlServer server = await SurlServer.StartAsync(options);
string hostAndPort = $"{server.BoundUrl.Host}:{server.BoundUrl.Port}";

// Negotiate over HTTP: the hub answers a connection token, and the WebSocket opens with it.
using var http = new HttpClient();
HttpResponseMessage negotiated = await http.PostAsync($"http://{hostAndPort}/negotiate?negotiateVersion=1", null);
if (negotiated.StatusCode != HttpStatusCode.OK)
{
    Console.WriteLine($"negotiate: {(int)negotiated.StatusCode} {negotiated.ReasonPhrase}");
    return CurlHttpReturnedError;
}

string negotiateAnswer = await negotiated.Content.ReadAsStringAsync();
string connectionToken = JsonNode.Parse(negotiateAnswer)!["connectionToken"]!.GetValue<string>();
using var socket = new ClientWebSocket();
await socket.ConnectAsync(new Uri($"ws://{hostAndPort}/?id={connectionToken}"), CancellationToken.None);

// Hub messages are JSON texts, each ended by the record separator, U+001E. The first, both ways, is the handshake.
await SendHubMessageAsync("""{"protocol":"json","version":1}""");
Console.WriteLine($"handshake: {await ReceiveHubMessageAsync()}");

int exitCode = scenario switch
{
    "empty" => await StreamFromTheHubAsync("Count", "[0]"),
    "unknown-method" => await StreamFromTheHubAsync("Shout"),
    "wrong-type" => await InvokeThenStreamAsync(),
    "invalid-argument" => await StreamFromTheHubAsync("Count", "[-1]"),
    _ => await StreamFromTheHubAsync("Count", "[5]"),
};

await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
return exitCode;

async Task<int> InvokeThenStreamAsync()
{
    int invokeExitCode = await InvokeOnTheHubAsync("Count", "[3]");
    int streamExitCode = await StreamFromTheHubAsync("Echo", "[\"hi\"]");
    return Math.Max(invokeExitCode, streamExitCode);
}

// A stream invocation, type 4: the hub answers one message of type 2 per item, then a completion, type 3.
async Task<int> StreamFromTheHubAsync(string target, string hubArguments = "[]") =>
    await CallTheHubAsync(StreamInvocationMessage, target, hubArguments);

// An ordinary invocation, type 1.
async Task<int> InvokeOnTheHubAsync(string target, string hubArguments = "[]") =>
    await CallTheHubAsync(InvocationMessage, target, hubArguments);

async Task<int> CallTheHubAsync(int messageType, string target, string hubArguments)
{
    await SendHubMessageAsync($$"""{"type":{{messageType}},"invocationId":"1","target":"{{target}}","arguments":{{hubArguments}}}""");
    int itemCount = 0;
    while (true)
    {
        JsonNode message = JsonNode.Parse(await ReceiveHubMessageAsync())!;
        int answerType = message["type"]!.GetValue<int>();
        if (answerType == StreamItemMessage)
        {
            itemCount++;
            Console.WriteLine($"{target}: item {message["item"]}");
            continue;
        }

        if (answerType != CompletionMessage)
        {
            continue;
        }

        if (message["error"] is JsonNode error)
        {
            Console.WriteLine($"{target}: error after {itemCount} items: {error}");
            return CurlHttpReturnedError;
        }

        Console.WriteLine($"{target}: completed after {itemCount} items");
        return 0;
    }
}

async Task SendHubMessageAsync(string json)
{
    byte[] framed = Encoding.UTF8.GetBytes(json + RecordSeparator);
    await socket.SendAsync(framed, WebSocketMessageType.Text, true, CancellationToken.None);
}

// One hub message: the text of one WebSocket message, without its record separator. Pings, type 6, are skipped.
async Task<string> ReceiveHubMessageAsync()
{
    var buffer = new byte[4096];
    while (true)
    {
        WebSocketReceiveResult received = await socket.ReceiveAsync(buffer, CancellationToken.None);
        string text = Encoding.UTF8.GetString(buffer, 0, received.Count).TrimEnd(RecordSeparator);
        bool isAPing = text.Contains("\"type\":6");
        if (!isAPing)
        {
            return text;
        }
    }
}
