// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Sends over STOMP with Curl.Api and reads the kept message over MQTT with Curl.Api, on one in-process surl.
// Run: dotnet run program.cs [-- case]
//   (no argument)          send on to devices/lamp/state, read it over MQTT
//   latest-wins            send on, then off, to one topic
//   empty-clears           send on, then an empty body, to one topic
//   wildcard               send to two topics, read devices/hall/#
//   outside-the-filter     send to a topic no --topic filter matches
//   no-filter              the same send to a server with no --topic filter
//   queue-is-not-a-topic   send to a /queue/ destination
//   stomp-subscriber       subscribe over STOMP to a topic whose message is kept
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "transfer";
bool shouldKeepMessagesUnderDevices = scenario != "no-filter";

// The server: STOMP and MQTT on one message bus. --topic keeps what is sent under devices/ (Topics); --idle-timeout
// ends a STOMP subscriber once nothing arrives. No account is set up, so both clients are let in anonymously.
var options = new SurlServerOptions
{
    ListenUrls = { "stomp://127.0.0.1:0", "mqtt://127.0.0.1:0" },
    AllowAnonymous = true,
    RecordExchanges = true,
    AdditionalArguments = { "--idle-timeout", "1" },
};
if (shouldKeepMessagesUnderDevices)
{
    options.Topics.Add("devices/#;retain");
}

await using SurlServer server = await SurlServer.StartAsync(options);
string stompBaseUrl = server.BoundUrls[0].ToString();
string mqttBaseUrl = server.BoundUrls[1].ToString();
await using CurlClient client = CurlClient.Create();

switch (scenario)
{
    case "latest-wins":
        await SendAsync("topic/devices/fan/state", "on");
        await SendAsync("topic/devices/fan/state", "off");
        await ReadAsync("devices/fan/state");
        break;
    case "empty-clears":
        await SendAsync("topic/devices/door/state", "on");
        await SendAsync("topic/devices/door/state", "");
        await ReadAsync("devices/door/state");
        break;
    case "wildcard":
        await SendAsync("topic/devices/hall/temp", "21.5");
        await SendAsync("topic/devices/hall/humidity", "55");
        await ReadAsync("devices/hall/%23");
        break;
    case "outside-the-filter":
        await SendAsync("topic/other/lamp", "on");
        await ReadAsync("other/lamp");
        break;
    case "queue-is-not-a-topic":
        await SendAsync("queue/devices/jobs", "job");
        await ReadAsync("devices/jobs");
        break;
    case "stomp-subscriber":
        await SendAsync("topic/devices/lamp/state", "on");
        await ReadAsync("devices/lamp/state");
        await SubscribeAsync("topic/devices/lamp/state");
        break;
    default:
        await SendAsync("topic/devices/lamp/state", "on");
        await ReadAsync("devices/lamp/state");
        break;
}

return 0;

// A STOMP send: a POST of the body to the destination.
async Task SendAsync(string destination, string body)
{
    var request = new CurlRequest(HttpMethod.Post, stompBaseUrl + destination)
    {
        Body = CurlContent.FromBytes(Encoding.UTF8.GetBytes(body)),
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream ignored = response.Body;
    await WaitForEndsAsync();
}

// An MQTT subscribe: what comes back is each retained message as a two-byte topic length, the topic and the payload,
// and the subscribe ends by itself once they are sent. The program prints one line per message and the byte count.
async Task ReadAsync(string topic)
{
    byte[] bytes = await FetchAsync(mqttBaseUrl + topic);
    List<string> messages = DecodeRetainedMessages(bytes);
    foreach (string line in messages.Order())
    {
        Console.WriteLine(line);
    }

    Console.WriteLine($"{messages.Count} retained, {bytes.Length} bytes");
}

// A STOMP subscribe: surl ends the idle subscription after the idle timeout; the token is only a ceiling.
async Task SubscribeAsync(string destination)
{
    byte[] bytes = await FetchAsync(stompBaseUrl + destination);
    Console.WriteLine($"STOMP subscriber was sent {bytes.Length} bytes");
}

async Task<byte[]> FetchAsync(string url)
{
    using var tenSecondLimit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, url), tenSecondLimit.Token);
    await using Stream body = response.Body;
    using var received = new MemoryStream();
    await body.CopyToAsync(received, tenSecondLimit.Token);
    await WaitForEndsAsync();
    return received.ToArray();
}

// The server records an exchange a moment after the client has gone, so wait (at most 10 s) until every exchange it
// started has ended, before the next call reads what the last one left.
async Task WaitForEndsAsync()
{
    var startedExchanges = new SurlEventQuery { Kind = SurlEventKind.ExchangeStarted };
    var endedExchanges = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded };
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        bool hasEveryExchangeEnded = server.FindEvents(endedExchanges).Count >= server.FindEvents(startedExchanges).Count;
        if (hasEveryExchangeEnded)
        {
            return;
        }

        await Task.Delay(50);
    }
}

// Each message is a two-byte topic length, the topic and the payload; a zero byte or the end closes the payload.
static List<string> DecodeRetainedMessages(byte[] bytes)
{
    var messages = new List<string>();
    int messageStart = 0;
    while (messageStart < bytes.Length)
    {
        int topicLength = (bytes[messageStart] << 8) | bytes[messageStart + 1];
        int topicStart = messageStart + 2;
        int payloadStart = topicStart + topicLength;
        int payloadEnd = Array.IndexOf(bytes, (byte)0, payloadStart);
        if (payloadEnd < 0)
        {
            payloadEnd = bytes.Length;
        }

        string topic = Encoding.UTF8.GetString(bytes, topicStart, topicLength);
        string payload = Encoding.UTF8.GetString(bytes, payloadStart, payloadEnd - payloadStart);
        messages.Add($"{topic}: {payload}");
        messageStart = payloadEnd;
    }

    return messages;
}
