// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Two teams' names for one stream: the orders service publishes on the NATS subject orders.created,
// the shop reads the MQTT topic shop/orders/new. One in-process Surl server serves both protocols
// with a topic map that joins the two names, and Curl.Api plays each team's client.
// Run: dotnet run map-topics.cs [-- <case>]
//   (no argument)  a NATS publish to orders.created, read back as the MQTT topic shop/orders/new
//   back           an MQTT publish to shop/orders/new, received by a NATS subscriber to orders.created
//   nomap          the same NATS publish with no map: where it lands
//   wildcard       a map whose NATS side holds a wildcard
//   locked         the map without AllowAnonymous: a NATS publish with no login
//   late           an MQTT publish first, then a NATS subscriber that waits two seconds for it
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "forth";
bool shouldMapTheTwoNames = scenario != "nomap";

// NATS and MQTT on free ports, one message bus, every publish kept for a later MQTT subscriber.
var options = new SurlServerOptions
{
    ListenUrls = { "nats://127.0.0.1:0", "mqtt://127.0.0.1:0" },
    AllowAnonymous = scenario != "locked",
    Topics = { "#;retain" },
};
if (shouldMapTheTwoNames)
{
    string topicMap = scenario == "wildcard"
        ? "nats:orders.*=mqtt:shop/orders/new"
        : "nats:orders.created=mqtt:shop/orders/new";
    options.TopicMaps.Add(topicMap);
}

SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refused)
{
    Console.WriteLine($"refused at start, exit {(int)refused.ExitCode}: {refused.Lines[0]}");
    return 2;
}

await using (server)
{
    string natsBaseUrl = server.BoundUrls[0].ToString();
    string mqttBaseUrl = server.BoundUrls[1].ToString();
    await using CurlClient client = CurlClient.Create();
    switch (scenario)
    {
        case "forth" or "locked":
            bool wasPublished = await PublishOverNatsAndReadOverMqttAsync(client, natsBaseUrl, mqttBaseUrl);
            if (!wasPublished)
            {
                return 1;
            }

            break;
        case "nomap":
            await PublishOverNatsWithNoMapAsync(client, natsBaseUrl, mqttBaseUrl);
            break;
        case "back":
            await PublishOverMqttUntilTheNatsSubscriberHasItAsync(client, natsBaseUrl, mqttBaseUrl);
            break;
        case "late":
            await PublishOverMqttThenSubscribeLateOverNatsAsync(client, natsBaseUrl, mqttBaseUrl);
            break;
    }
}

return 0;

static async Task<bool> PublishOverNatsAndReadOverMqttAsync(CurlClient client, string natsBaseUrl, string mqttBaseUrl)
{
    try
    {
        await PublishAsync(client, natsBaseUrl + "orders.created", "paid");
    }
    catch (CurlException refused)
    {
        Console.WriteLine($"NATS publish refused: curl {(int)refused.Code} {refused.Message}");
        return false;
    }

    Console.WriteLine($"MQTT shop/orders/new: {await SubscribeAsync(client, mqttBaseUrl + "shop/orders/new")}");
    return true;
}

static async Task PublishOverNatsWithNoMapAsync(CurlClient client, string natsBaseUrl, string mqttBaseUrl)
{
    await PublishAsync(client, natsBaseUrl + "orders.created", "paid");
    foreach (string topic in new[] { "orders/created", "shop/orders/new" })
    {
        // A topic with nothing kept answers an empty body.
        string payload = await SubscribeAsync(client, mqttBaseUrl + topic);
        string whatIsKept = payload == "" ? "(nothing)" : payload;
        Console.WriteLine($"MQTT {topic}: {whatIsKept}");
    }
}

// NATS keeps nothing for a late subscriber: subscribe first, for one message, and publish
// over MQTT every 200 ms until it has one, for at most ten seconds.
static async Task PublishOverMqttUntilTheNatsSubscriberHasItAsync(CurlClient client, string natsBaseUrl, string mqttBaseUrl)
{
    using var tenSecondLimit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    var subscribeRequest = new CurlRequest(HttpMethod.Get, natsBaseUrl + "orders.created?count=1");
    Task<CurlResponse> subscriber = client.SendAsync(subscribeRequest, tenSecondLimit.Token);
    while (!subscriber.IsCompleted && !tenSecondLimit.IsCancellationRequested)
    {
        await using CurlClient shop = CurlClient.Create();
        await PublishAsync(shop, mqttBaseUrl + "shop/orders/new", "shipped");
        await Task.WhenAny(subscriber, Task.Delay(200));
    }

    CurlResponse response = await subscriber;
    string body = await new StreamReader(response.Body).ReadToEndAsync(tenSecondLimit.Token);
    // The subscriber writes each payload and a newline, as curl does.
    bool endsWithNewline = body.EndsWith('\n');
    string shownBody = endsWithNewline ? body[..^1] : body + " (no newline)";
    Console.WriteLine($"NATS orders.created: {shownBody}");
}

// The publish comes first and is kept for MQTT. The NATS subscriber arrives after it.
static async Task PublishOverMqttThenSubscribeLateOverNatsAsync(CurlClient client, string natsBaseUrl, string mqttBaseUrl)
{
    await PublishAsync(client, mqttBaseUrl + "shop/orders/new", "shipped");
    using var twoSecondWait = new CancellationTokenSource(TimeSpan.FromSeconds(2));
    try
    {
        var subscribeRequest = new CurlRequest(HttpMethod.Get, natsBaseUrl + "orders.created?count=1");
        CurlResponse response = await client.SendAsync(subscribeRequest, twoSecondWait.Token);
        string body = await new StreamReader(response.Body).ReadToEndAsync(twoSecondWait.Token);
        Console.WriteLine($"NATS orders.created: {body}");
    }
    catch (Exception ended) when (twoSecondWait.IsCancellationRequested && ended is OperationCanceledException or CurlException)
    {
        Console.WriteLine("NATS orders.created: (nothing in two seconds)");
    }
}

// One publish: a POST with the payload as its body (NATS PUB, MQTT PUBLISH).
static async Task PublishAsync(CurlClient client, string url, string payload)
{
    var request = new CurlRequest(HttpMethod.Post, url)
    {
        Body = CurlContent.FromBytes(Encoding.UTF8.GetBytes(payload)),
    };
    CurlResponse sent = await client.SendAsync(request, CancellationToken.None);
    await sent.Body.DisposeAsync();
}

// An MQTT subscribe: the retained message comes as the topic's length in two bytes, the topic and
// the payload, and the server then ends the session. Returns the payload.
static async Task<string> SubscribeAsync(CurlClient client, string url)
{
    CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, url), CancellationToken.None);
    var received = new MemoryStream();
    await response.Body.CopyToAsync(received);
    byte[] bytes = received.ToArray();
    if (bytes.Length == 0)
    {
        return "";
    }

    int topicLength = (bytes[0] << 8) | bytes[1];
    int payloadStart = 2 + topicLength;
    return Encoding.UTF8.GetString(bytes, payloadStart, bytes.Length - payloadStart);
}
