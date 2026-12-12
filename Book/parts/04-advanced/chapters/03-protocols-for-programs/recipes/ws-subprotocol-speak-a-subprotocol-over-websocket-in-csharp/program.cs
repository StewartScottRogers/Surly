// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Opens a WebSocket with a subprotocol through Curl.Api and shows what a small in-process server
// received and what it sent back.
// Run: dotnet run program.cs [-- "<subprotocol value>"]
//   (no argument)         graphql-transport-ws with the operation: subscription { tick }
//   "<subprotocol value>" the value of --ws-subprotocol, such as "v12.stomp /topic/ticks"
#:package Surly.Curl.Api@0.4.0-preview.19

using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;

string subprotocolValue = args.Length > 0 ? args[0] : "graphql-transport-ws subscription { tick }";

int port = PickFreePort();
string serverUrl = $"ws://127.0.0.1:{port}/";
var messagesTheServerReceived = new ConcurrentQueue<string>();
string offeredSubprotocol = "";

using var listener = new HttpListener();
listener.Prefixes.Add($"http://127.0.0.1:{port}/");
listener.Start();
Task serving = ServeOneConnectionAsync();

await using CurlClient client = CurlClient.Create();
var request = new CurlRequest(HttpMethod.Get, serverUrl)
{
    ExtensionOptions = [new("ws-subprotocol", subprotocolValue)],
};

using var stopListening = new CancellationTokenSource();
try
{
    CurlResponse response = await client.SendAsync(request, stopListening.Token);
    string eventsFromServer = await ReadUntilCompleteAsync(response.Body);
    await Task.Delay(300);

    Console.WriteLine($"status: {response.StatusCode}");
    Console.WriteLine($"server saw Sec-WebSocket-Protocol: {offeredSubprotocol}");
    foreach (string message in messagesTheServerReceived)
    {
        Console.WriteLine($"server received: {MakeVisible(message)}");
    }
    Console.WriteLine($"client received: {MakeVisible(eventsFromServer)}");
}
catch (CurlException refusal)
{
    Console.WriteLine($"refused: {refusal.Code} ({(int)refusal.Code}): {refusal.Message}");
}
finally
{
    stopListening.Cancel();
    listener.Stop();
}

return 0;

// STOMP frames hold line feeds and end in a NUL byte; show them as | and <NUL> to keep one line.
static string MakeVisible(string text) =>
    text.Replace("\0", "<NUL>").Replace("\n", "|");

static int PickFreePort()
{
    var probe = new TcpListener(IPAddress.Loopback, 0);
    probe.Start();
    int port = ((IPEndPoint)probe.LocalEndpoint).Port;
    probe.Stop();
    return port;
}

// The body is every message the server sends, back to back. Nothing ends the transfer when a
// subscription completes, so stop reading at the complete message, or after a second and a half.
static async Task<string> ReadUntilCompleteAsync(Stream body)
{
    var received = new StringBuilder();
    var buffer = new byte[1024];
    using var giveUp = new CancellationTokenSource(TimeSpan.FromMilliseconds(1_500));
    try
    {
        while (!received.ToString().Contains("\"type\":\"complete\""))
        {
            int count = await body.ReadAsync(buffer, giveUp.Token);
            if (count == 0)
            {
                break;
            }
            received.Append(Encoding.UTF8.GetString(buffer, 0, count));
        }
    }
    catch (OperationCanceledException)
    {
    }
    return received.ToString();
}

// A graphql-transport-ws server in outline: it acknowledges the connection, answers the one
// subscription with one event and completes it. For any other subprotocol it sends each message
// back, as surl --ws-echo does.
async Task ServeOneConnectionAsync()
{
    HttpListenerContext context = await listener.GetContextAsync();
    offeredSubprotocol = context.Request.Headers["Sec-WebSocket-Protocol"] ?? "";
    HttpListenerWebSocketContext accepted = await context.AcceptWebSocketAsync(offeredSubprotocol);
    WebSocket socket = accepted.WebSocket;
    bool isGraphQl = offeredSubprotocol == "graphql-transport-ws";
    var buffer = new byte[4096];

    while (socket.State == WebSocketState.Open)
    {
        WebSocketReceiveResult result = await socket.ReceiveAsync(buffer, CancellationToken.None);
        if (result.MessageType != WebSocketMessageType.Text)
        {
            return;
        }
        string message = Encoding.UTF8.GetString(buffer, 0, result.Count);
        messagesTheServerReceived.Enqueue(message);

        if (!isGraphQl)
        {
            await SendTextAsync(socket, message);
        }
        if (isGraphQl && message.Contains("\"type\":\"connection_init\""))
        {
            await SendTextAsync(socket, """{"type":"connection_ack"}""");
        }
        if (isGraphQl && message.Contains("\"type\":\"subscribe\""))
        {
            await SendTextAsync(socket, """{"id":"1","type":"next","payload":{"data":{"tick":1}}}""");
            await SendTextAsync(socket, """{"id":"1","type":"complete"}""");
        }
    }
}

static Task SendTextAsync(WebSocket socket, string text) =>
    socket.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, CancellationToken.None);
