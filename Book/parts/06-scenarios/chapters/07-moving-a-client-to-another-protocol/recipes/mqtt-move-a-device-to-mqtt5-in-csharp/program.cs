// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves MQTT 3.1.1 and MQTT 5 over one bus with Surl.Api and plays an old and a new device against it with Curl.Api.
// Run: dotnet run program.cs -- <case> [version]
//   old-to-new       the old device publishes, the new one subscribes
//   new-to-old       a message from the MQTT 5 side, the old device subscribes
//   replaced         the old device publishes over what the MQTT 5 side left
//   clear            the MQTT 5 side clears the topic, the old device subscribes
//   outside          the old device publishes outside the --topic filter, the new one subscribes
//   login            one account, the same login on both versions
//   wrong-password   mqtt | mqtt5: a wrong password
//   no-login         mqtt | mqtt5: no user name
//   clear-password   mqtt | mqtt5: the right password, with no --allow-plaintext-auth
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

const string HallTemperature = "plant/hall/temp";
const string LampTemperature = "plant/lamp/temp";
const string GardenTemperature = "garden/temp";
const string LampPassword = "s3cret";

string scenario = args[0];
string version = args.Length > 1 ? args[1] : "mqtt";
bool needsAccounts = scenario is "login" or "wrong-password" or "no-login" or "clear-password";

// One broker, two listeners: [0] is MQTT 3.1.1 and [1] is MQTT 5, on one message bus. --topic keeps what a
// device publishes under plant. Exchanges are recorded so that the test waits for the broker, not for a clock.
var options = new SurlServerOptions
{
    ListenUrls = { "mqtt://127.0.0.1:0", "mqtt5://127.0.0.1:0" },
    AllowAnonymous = !needsAccounts,
    RecordExchanges = true,
    Topics = { "plant/#;retain" },
    AdditionalArguments = { "--mqtt5-disconnect-after-retained" },
};
if (needsAccounts)
{
    options.Accounts.Add(new SurlAccount("lamp", LampPassword));
    options.AllowPlaintextAuthentication = scenario != "clear-password";
}

await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();
string oldDeviceUrl = server.BoundUrls[0].ToString();
string newDeviceUrl = server.BoundUrls[1].ToString();
long lastSequence = 0;

try
{
    await PlayScenarioAsync();
}
catch (CurlException refusal)
{
    Console.WriteLine($"{version} refused: curl code {(int)refusal.Code} {refusal.Code}: {refusal.Message}");
    return (int)refusal.Code;
}

return 0;

async Task PlayScenarioAsync()
{
    switch (scenario)
    {
        case "old-to-new":
            await PublishAsync(oldDeviceUrl, HallTemperature, "68");
            Console.WriteLine($"mqtt5 subscriber reads: {DescribePayload(await SubscribeAsync(newDeviceUrl, HallTemperature))}");
            Console.WriteLine($"broker keeps: {await ReadRetainedAsync(HallTemperature)}");
            break;
        case "new-to-old":
            await PublishFromMqtt5SideAsync(HallTemperature, "71");
            byte[] oldDeviceMessage = await SubscribeAsync(oldDeviceUrl, HallTemperature);
            Console.WriteLine($"mqtt subscriber reads: {DescribeMqtt311Message(oldDeviceMessage)}");
            break;
        case "replaced":
            await PublishFromMqtt5SideAsync(HallTemperature, "71");
            await PublishAsync(oldDeviceUrl, HallTemperature, "72");
            Console.WriteLine($"mqtt5 subscriber reads: {DescribePayload(await SubscribeAsync(newDeviceUrl, HallTemperature))}");
            break;
        case "clear":
            await PublishAsync(oldDeviceUrl, HallTemperature, "71");
            await PublishFromMqtt5SideAsync(HallTemperature, "");
            Console.WriteLine($"mqtt subscriber reads {(await SubscribeAsync(oldDeviceUrl, HallTemperature)).Length} bytes");
            Console.WriteLine($"broker keeps: {await ReadRetainedAsync(HallTemperature)}");
            break;
        case "outside":
            await PublishAsync(oldDeviceUrl, GardenTemperature, "5");
            Console.WriteLine($"mqtt5 subscriber reads: {DescribePayload(await SubscribeAsync(newDeviceUrl, GardenTemperature))}");
            Console.WriteLine($"broker keeps: {await ReadRetainedAsync(GardenTemperature)}");
            break;
        case "login":
            await PublishAsync(oldDeviceUrl, LampTemperature, "21", LampPassword);
            Console.WriteLine($"mqtt5 subscriber reads: {DescribePayload(await SubscribeAsync(newDeviceUrl, LampTemperature, LampPassword))}");
            break;
        default:
            await SubscribeWithTheScenariosLoginAsync();
            break;
    }
}

// wrong-password, no-login and clear-password: one subscribe on the chosen version; "accepted" if it is let in.
async Task SubscribeWithTheScenariosLoginAsync()
{
    string deviceUrl = version == "mqtt5" ? newDeviceUrl : oldDeviceUrl;
    string? password = scenario switch
    {
        "no-login" => null,
        "wrong-password" => "wrong",
        _ => LampPassword,
    };
    await SubscribeAsync(deviceUrl, LampTemperature, password);
    Console.WriteLine("accepted");
}

// A client call, as a device makes it. A publish is not acknowledged and a subscribe is over when the broker has
// sent its retained messages, so each call is followed by the broker's own record of the exchange ending, awaited
// with a bound; the sequence before the call is what the wait starts after.
async Task<byte[]> CallBrokerAsync(HttpMethod method, string deviceUrl, string topic, string? message, string? password)
{
    long sequenceBefore = lastSequence;
    CurlRequest request = BuildRequest(method, $"{deviceUrl}{topic}", message, password);
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        using var received = new MemoryStream();
        await body.CopyToAsync(received);
        return received.ToArray();
    }
    finally
    {
        var exchangeEnded = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded, AfterSequence = sequenceBefore };
        SurlEvent ended = await server.WaitForEventAsync(exchangeEnded, TimeSpan.FromSeconds(10));
        lastSequence = ended.Sequence;
    }
}

static CurlRequest BuildRequest(HttpMethod method, string url, string? message, string? password)
{
    var request = new CurlRequest(method, url);
    if (message is not null)
    {
        request = request with { Body = CurlContent.FromBytes(Encoding.UTF8.GetBytes(message)) };
    }

    if (password is not null)
    {
        request = request with { Authentication = new CurlAuthenticationOptions { UserName = "lamp", Password = password } };
    }

    return request;
}

// Curl.Api in this build does not publish over mqtt5:// (a POST there sends a subscribe, and nothing is kept), so the
// MQTT 5 side of the bus is played by the server's own publish, which sets the retain flag itself.
async Task PublishFromMqtt5SideAsync(string topic, string message) =>
    await server.Messages.PublishAsync(topic, Encoding.UTF8.GetBytes(message), true, CancellationToken.None);

Task PublishAsync(string deviceUrl, string topic, string message, string? password = null) =>
    CallBrokerAsync(HttpMethod.Post, deviceUrl, topic, message, password);

Task<byte[]> SubscribeAsync(string deviceUrl, string topic, string? password = null) =>
    CallBrokerAsync(HttpMethod.Get, deviceUrl, topic, message: null, password);

static string DescribePayload(byte[] payload) => payload.Length == 0 ? "nothing" : Encoding.UTF8.GetString(payload);

// An MQTT 3.1.1 subscriber is written the topic's length in two bytes, the topic, then the payload.
static string DescribeMqtt311Message(byte[] message)
{
    int topicLength = (message[0] << 8) | message[1];
    string topic = Encoding.UTF8.GetString(message, 2, topicLength);
    int payloadStart = 2 + topicLength;
    string payload = Encoding.UTF8.GetString(message, payloadStart, message.Length - payloadStart);
    return $"length {topicLength}, topic {topic}, payload {payload}";
}

// What the broker holds for a topic, read without a client and so without a login.
async Task<string> ReadRetainedAsync(string topic)
{
    SurlRetainedMessage? retained = await server.Messages.ReadRetainedAsync(topic, CancellationToken.None);
    return retained is null ? "nothing" : Encoding.UTF8.GetString(retained.Payload.Span);
}
