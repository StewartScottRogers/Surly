// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// The old service sends over STOMP and the new one subscribes over MQTT 5, both with Curl.Api, on one in-process surl;
// the test shows a message crossing, and reads what the broker kept.
// Run: dotnet run join.cs -- <case>
//   solution        two orders sent to /topic/orders/created; what the new service on orders/created received
//   whole           the same, every message the new service received
//   kept            the same, then the topic's retained message, read from the broker
//   stomp-retained  the same, then a STOMP subscriber to the topic
//   dotted          the old service sends to /topic/orders.created
//   queue           the old service sends to /queue/orders/created
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Surl.Api;

string chosenCase = args[0];
const string NewServiceTopic = "orders/created";
const string LastOrder = "order 1002\n";

// One broker for both services: STOMP for the old, MQTT 5 for the new, on one message bus. Topics keeps the latest
// message under orders/ (--topic "orders/#;retain").
var options = new SurlServerOptions
{
    ListenUrls = { "stomp://127.0.0.1:0", "mqtt5://127.0.0.1:0" },
    AllowAnonymous = true,
    Topics = { "orders/#;retain" },
};
await using SurlServer server = await SurlServer.StartAsync(options);
string stomp = server.BoundUrls[0].ToString();
string mqtt5 = server.BoundUrls[1].ToString();
await using CurlClient client = CurlClient.Create();

string destination = chosenCase switch
{
    "dotted" => "topic/orders.created",
    "queue" => "queue/orders/created",
    _ => "topic/orders/created",
};
List<string>? received = await JoinAsync(destination, NewServiceTopic);
if (received is null)
{
    Console.WriteLine($"nothing crossed from /{destination} to {NewServiceTopic}");
    return 1;
}

switch (chosenCase)
{
    case "whole":
        PrintLines(received);
        break;
    case "kept":
        await PrintRetainedMessageAsync();
        break;
    case "stomp-retained":
        await PrintWhatAStompSubscriberIsSentAsync();
        break;
    default:
        PrintOrders(received);
        break;
}

return 0;

void PrintLines(IEnumerable<string> lines)
{
    Console.Write(string.Concat(lines.Select(line => line + "\n")));
}

void PrintOrders(IEnumerable<string> lines)
{
    IEnumerable<string> orders = lines.Where(line => line.StartsWith("order "));
    PrintLines(orders);
}

// The broker's own record: the topic's retained message, read from the store without a client. The new
// service has it already, but the store may trail it a moment, so look for at most ten seconds.
async Task PrintRetainedMessageAsync()
{
    SurlRetainedMessage? kept = null;
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed < TimeSpan.FromSeconds(10))
    {
        kept = await server.Messages.ReadRetainedAsync(NewServiceTopic);
        bool isLastOrderKept = kept is not null && Encoding.UTF8.GetString(kept.Payload.Span) == LastOrder;
        if (isLastOrderKept)
        {
            break;
        }

        await Task.Delay(200);
    }

    string keptText = kept is null ? "nothing\n" : Encoding.UTF8.GetString(kept.Payload.Span);
    Console.Write($"kept on {NewServiceTopic}: {keptText}");
}

// A STOMP subscriber to the same topic. Nothing comes, so the test stops waiting after 3 s.
async Task PrintWhatAStompSubscriberIsSentAsync()
{
    using var bytes = new MemoryStream();
    using var ceiling = new CancellationTokenSource(TimeSpan.FromSeconds(3));
    try
    {
        var subscribe = new CurlRequest(HttpMethod.Get, stomp + "topic/orders/created");
        CurlResponse response = await client.SendAsync(subscribe, ceiling.Token);
        await using Stream body = response.Body;
        await body.CopyToAsync(bytes, ceiling.Token);
    }
    catch (OperationCanceledException)
    {
    }

    Console.WriteLine($"STOMP subscriber was sent {bytes.Length} bytes in 3 s");
}

// The test: starts the new service, has the old one send ping until the new one has it (ten tries a second apart at
// most), then two orders, and waits, ten seconds at most, for the second. Answers every line the new service
// received, or null if nothing crossed.
async Task<List<string>?> JoinAsync(string from, string topic)
{
    var lines = new List<string>();
    using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(60));
    Task service = RunNewServiceAsync(topic, lines, stop.Token);

    bool hasJoined = await SendPingsUntilReceivedAsync(from, lines);
    if (hasJoined)
    {
        await SendAsync(from, "order 1001\n");
        await SendAsync(from, LastOrder);
        await WaitForAsync(() => HasReceived(lines, "order 1002"), TimeSpan.FromSeconds(10));
    }

    await StopNewServiceAsync(service, stop);

    lock (lines)
    {
        return hasJoined ? [.. lines] : null;
    }
}

// The new service: an MQTT 5 subscriber stays subscribed, and its body is each message as it arrives.
Task RunNewServiceAsync(string topic, List<string> lines, CancellationToken stopToken)
{
    return Task.Run(async () =>
    {
        var subscribe = new CurlRequest(HttpMethod.Get, mqtt5 + topic);
        CurlResponse response = await client.SendAsync(subscribe, stopToken);
        await using Stream body = response.Body;
        using var reader = new StreamReader(body);
        while (await reader.ReadLineAsync(stopToken) is string line)
        {
            lock (lines)
            {
                lines.Add(line);
            }
        }
    });
}

async Task StopNewServiceAsync(Task service, CancellationTokenSource stop)
{
    stop.Cancel();
    try
    {
        await service;
    }
    catch (Exception) when (stop.IsCancellationRequested)
    {
    }
}

async Task<bool> SendPingsUntilReceivedAsync(string from, List<string> lines)
{
    for (int attempt = 0; attempt < 10; attempt++)
    {
        await SendAsync(from, "ping\n");
        bool hasPing = await WaitForAsync(() => HasReceived(lines, "ping"), TimeSpan.FromSeconds(1));
        if (hasPing)
        {
            return true;
        }
    }

    return false;
}

bool HasReceived(List<string> lines, string line)
{
    lock (lines)
    {
        return lines.Contains(line);
    }
}

// Checks every 50 ms until the condition holds or the limit passes; answers whether it held.
async Task<bool> WaitForAsync(Func<bool> condition, TimeSpan limit)
{
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed < limit)
    {
        if (condition())
        {
            return true;
        }

        await Task.Delay(50);
    }

    return false;
}

// The old service: a STOMP send is a POST of the message to the destination.
async Task SendAsync(string to, string message)
{
    var request = new CurlRequest(HttpMethod.Post, stomp + to)
    {
        Body = CurlContent.FromBytes(Encoding.UTF8.GetBytes(message)),
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream ignored = response.Body;
}
