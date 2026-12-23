// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of a notification client: the client listens on a SignalR hub, a stand-in hub in this
// process carries what the test sends, and the test checks what the client received.
// Run: dotnet run program.cs [-- <case>]
//   (none)    one notification, from the test to the client (the default)
//   order     three notifications, in the order sent
//   copy      what the sender gets back for its own call
//   two       two clients listening at once
//   missed    a notification sent before the client connected
//   silent    a client that is sent nothing
//   refused   a hub that allows no anonymous client
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using System.Text.Json;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string chosenCase = args.Length > 0 ? args[0] : "notify";
TimeSpan notificationWait = TimeSpan.FromSeconds(30);

// The stand-in hub: Surl's SignalR server, open to anonymous clients unless the case says otherwise.
bool shouldAllowAnonymous = chosenCase != "refused";
var options = new SurlServerOptions { ListenUrls = { "signalr://127.0.0.1:0" }, AllowAnonymous = shouldAllowAnonymous };
await using SurlServer hub = await SurlServer.StartAsync(options);
string hubUrl = hub.BoundUrl.ToString();

// The test's own sender: a call to the hub's Broadcast method, which the hub passes to every client connected.
await using CurlClient sender = CurlClient.Create();
int pingsSent = 0;

switch (chosenCase)
{
    case "notify":
        await ReceiveOneNotificationAsync();
        break;
    case "order":
        await ReceiveThreeInOrderAsync();
        break;
    case "copy":
        await ShowTheSendersCopyAsync();
        break;
    case "two":
        await ReceiveOnTwoClientsAsync();
        break;
    case "missed":
        await MissTheNotificationSentBeforeConnectingAsync();
        break;
    case "silent":
        await ReceiveNothingAsync();
        break;
    case "refused":
        await BeRefusedWithoutAnonymousAccessAsync();
        break;
}

return 0;

async Task ReceiveOneNotificationAsync()
{
    await using NotificationClient client = await NotificationClient.ConnectAsync(hubUrl);
    await WaitUntilListeningAsync(client);
    await SendBroadcastAsync("order 1042 has shipped");
    Console.WriteLine($"received: {await client.NextAsync(notificationWait)}");
}

async Task ReceiveThreeInOrderAsync()
{
    await using NotificationClient client = await NotificationClient.ConnectAsync(hubUrl);
    await WaitUntilListeningAsync(client);
    string[] texts = ["first", "second", "third"];
    foreach (string text in texts)
    {
        await SendBroadcastAsync(text);
    }

    foreach (string _ in texts)
    {
        Console.WriteLine($"received: {await client.NextAsync(notificationWait)}");
    }
}

async Task ShowTheSendersCopyAsync()
{
    Console.WriteLine($"sender got: {await SendBroadcastAsync("order 1042 has shipped")}");
}

async Task ReceiveOnTwoClientsAsync()
{
    await using NotificationClient one = await NotificationClient.ConnectAsync(hubUrl);
    await using NotificationClient two = await NotificationClient.ConnectAsync(hubUrl);
    await WaitUntilListeningAsync(one);
    await WaitUntilListeningAsync(two);

    // The pings sent to make two ready reached one as well, so one reads past them first.
    await ReadUpToLastPingAsync(one, lastRead: null);
    await SendBroadcastAsync("order 1042 has shipped");
    Console.WriteLine($"one received: {await one.NextAsync(notificationWait)}");
    Console.WriteLine($"two received: {await two.NextAsync(notificationWait)}");
}

async Task MissTheNotificationSentBeforeConnectingAsync()
{
    await SendBroadcastAsync("sent before anyone listened");
    await using NotificationClient client = await NotificationClient.ConnectAsync(hubUrl);
    await WaitUntilListeningAsync(client);
    await SendBroadcastAsync("sent after");
    Console.WriteLine($"received: {await client.NextAsync(notificationWait)}");
}

async Task ReceiveNothingAsync()
{
    await using NotificationClient client = await NotificationClient.ConnectAsync(hubUrl);
    string? notification = await client.NextAsync(TimeSpan.FromMilliseconds(1500));
    string description = notification ?? "nothing within 1.5 s";
    Console.WriteLine($"received: {description}");
}

async Task BeRefusedWithoutAnonymousAccessAsync()
{
    try
    {
        await using NotificationClient client = await NotificationClient.ConnectAsync(hubUrl);
        await client.NextAsync(notificationWait);
        Console.WriteLine("connected");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{failure.Code}: {failure.Message}");
    }
}

// The hub keeps no history, so a notification sent before the client is registered is lost. The test
// sends numbered pings until the client has one, then reads up to the last, so what follows starts clean.
async Task WaitUntilListeningAsync(NotificationClient client)
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(30);
    string? firstPingReceived = null;
    while (firstPingReceived is null)
    {
        if (DateTime.UtcNow > deadline)
        {
            throw new TimeoutException("the client never received a ping");
        }

        pingsSent++;
        await SendBroadcastAsync($"ping {pingsSent}");
        firstPingReceived = await client.NextAsync(TimeSpan.FromMilliseconds(500));
    }

    await ReadUpToLastPingAsync(client, firstPingReceived);
}

async Task ReadUpToLastPingAsync(NotificationClient client, string? lastRead)
{
    string lastPing = $"Broadcast: ping {pingsSent}";
    while (lastRead != lastPing)
    {
        lastRead = await client.NextAsync(notificationWait) ?? throw new TimeoutException("a ping did not arrive");
    }
}

async Task<string> SendBroadcastAsync(string text)
{
    // Invocation message type 1; the texts here need no escaping.
    string call = $$"""{"type":1,"target":"Broadcast","arguments":["{{text}}"]}""";
    var request = new CurlRequest(HttpMethod.Post, hubUrl) { Body = Encoding.UTF8.GetBytes(call) };
    CurlResponse response = await sender.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string answer = await new StreamReader(body).ReadToEndAsync();
    return answer.Trim();
}

// The client under test: it connects to a hub and hands out the notifications it receives, one at a time.
class NotificationClient : IAsyncDisposable
{
    private readonly CurlClient http = CurlClient.Create();
    private readonly CancellationTokenSource stop = new();
    private Task<CurlResponse>? connecting;
    private StreamReader? lines;

    // A GET with no body only listens. The response is not complete until the hub sends something,
    // so the connection is made in the background and the first read waits for it.
    public static Task<NotificationClient> ConnectAsync(string hubUrl)
    {
        var client = new NotificationClient();
        var listenRequest = new CurlRequest(HttpMethod.Get, hubUrl);
        client.connecting = client.http.SendAsync(listenRequest, client.stop.Token);
        return Task.FromResult(client);
    }

    // The next notification as "target: argument", or null when none comes within the wait.
    // A refused connection is thrown here as a CurlException.
    public async Task<string?> NextAsync(TimeSpan wait)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        timeout.CancelAfter(wait);
        try
        {
            return await ReadNextNotificationAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
    }

    private async Task<string?> ReadNextNotificationAsync(CancellationToken cancellation)
    {
        CurlResponse response = await connecting!.WaitAsync(cancellation);
        lines ??= new StreamReader(response.Body);
        string? line = await lines.ReadLineAsync(cancellation);
        if (line is null)
        {
            return null;
        }

        JsonElement message = JsonDocument.Parse(line).RootElement;
        string target = message[0].GetString()!;
        string argument = message[1].GetString()!;
        return $"{target}: {argument}";
    }

    public async ValueTask DisposeAsync()
    {
        await stop.CancelAsync();
        try
        {
            await connecting!;
        }
        catch (Exception)
        {
            // Cancelled or refused: either way the connection is over.
        }

        lines?.Dispose();
        await http.DisposeAsync();
    }
}
