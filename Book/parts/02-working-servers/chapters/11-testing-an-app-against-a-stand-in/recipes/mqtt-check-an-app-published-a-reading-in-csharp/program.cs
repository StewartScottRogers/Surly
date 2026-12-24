// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that checks what an app published: an in-process MQTT broker keeps the last reading on a topic, Curl.Api
// stands in for the app and publishes, the test waits for the broker to apply the publish, and then reads the
// reading the broker kept with Messages.ReadRetainedAsync.
// Run: dotnet run program.cs [-- case]
//   (no argument)  the app publishes 21.5, the check expects 21.5
//   wrong          the check expects 22.0
//   twice          the check runs twice: reading does not use the reading up
//   replaced       the app publishes 21.5 and then 22.0; the check expects 22.0
//   earlier        the same, and the check expects 21.5
//   nothing        the app publishes nothing
//   misspelt       the app publishes to sensors/hall/temprature; the check looks at sensors/hall/temp
//   misspelt-kept  the same, and the check looks at the misspelling
//   outside        the app publishes outside the declared filter
//   no-filter      a broker with no topic filter
//   closed         a broker with no AllowAnonymous
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

const string KitchenTopic = "sensors/kitchen/temp";
const string HallTopic = "sensors/hall/temp";
const string MisspeltHallTopic = "sensors/hall/temprature";

string scenario = args.Length > 0 ? args[0] : "solution";

// The broker: it keeps what is published under sensors/ and lets a client in with no login. RecordExchanges
// makes it record each client's exchange, which is what the test waits for.
var options = new SurlServerOptions
{
    ListenUrls = { "mqtt://127.0.0.1:0" },
    AllowAnonymous = scenario != "closed",
    RecordExchanges = true,
};
if (scenario != "no-filter")
{
    options.Topics.Add("sensors/#;retain");
}

await using SurlServer server = await SurlServer.StartAsync(options);
long lastSequence = 0;

try
{
    return await RunScenarioAsync();
}
catch (CurlException refused)
{
    // The app's client was refused: Curl.Api reports the code curl would exit with.
    Console.WriteLine($"curl error {(int)refused.Code}: {refused.Message}");
    return (int)refused.Code;
}

async Task<int> RunScenarioAsync()
{
    switch (scenario)
    {
        case "nothing":
            return await CheckAsync(HallTopic, "19.0");
        case "misspelt":
            await AppPublishesAsync(MisspeltHallTopic, "19.0");
            return await CheckAsync(HallTopic, "19.0");
        case "misspelt-kept":
            await AppPublishesAsync(MisspeltHallTopic, "19.0");
            return await CheckAsync(MisspeltHallTopic, "19.0");
        case "outside":
            await AppPublishesAsync("lab/kitchen/temp", "21.5");
            return await CheckAsync("lab/kitchen/temp", "21.5");
        case "replaced":
            await AppPublishesAsync(KitchenTopic, "21.5");
            await AppPublishesAsync(KitchenTopic, "22.0");
            return await CheckAsync(KitchenTopic, "22.0");
        case "earlier":
            await AppPublishesAsync(KitchenTopic, "21.5");
            await AppPublishesAsync(KitchenTopic, "22.0");
            return await CheckAsync(KitchenTopic, "21.5");
        case "wrong":
            await AppPublishesAsync(KitchenTopic, "21.5");
            return await CheckAsync(KitchenTopic, "22.0");
        case "twice":
            await AppPublishesAsync(KitchenTopic, "21.5");
            int firstCheck = await CheckAsync(KitchenTopic, "21.5");
            int secondCheck = await CheckAsync(KitchenTopic, "21.5");
            return firstCheck | secondCheck;
        default:
            // The app under test: one publish, as the app's own client would send it.
            await AppPublishesAsync(KitchenTopic, "21.5");
            return await CheckAsync(KitchenTopic, "21.5");
    }
}

// The app: Curl.Api publishes with the retain flag clear, as `curl -d` does. A publish at QoS 0 gets no answer, so
// SendAsync can return before the broker has applied it; the test waits for the broker to record the end of that
// exchange, with a bound that only a failure reaches, and never sleeps.
async Task AppPublishesAsync(string topic, string reading)
{
    var publish = new CurlRequest(HttpMethod.Post, $"{server.BoundUrl}{topic}")
    {
        Body = CurlContent.FromBytes(Encoding.UTF8.GetBytes(reading)),
    };

    await using CurlClient client = CurlClient.Create();
    CurlResponse sent = await client.SendAsync(publish, CancellationToken.None);
    await sent.Body.DisposeAsync();

    var nextExchangeEnded = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded, AfterSequence = lastSequence };
    SurlEvent ended = await server.WaitForEventAsync(nextExchangeEnded, TimeSpan.FromSeconds(10));
    lastSequence = ended.Sequence;
}

// What the broker holds for a topic, read from its store with no client and no login: null when nothing is kept.
async Task<string?> KeptReadingAsync(string topic)
{
    SurlRetainedMessage? kept = await server.Messages.ReadRetainedAsync(topic, CancellationToken.None);
    if (kept is null)
    {
        return null;
    }

    string reading = Encoding.UTF8.GetString(kept.Payload.Span);
    return $"{reading} at QoS {kept.QualityOfService}";
}

// The test's assertion: 0 when the broker holds the expected reading, 1 with a message that names what it holds.
async Task<int> CheckAsync(string topic, string expectedReading)
{
    string? kept = await KeptReadingAsync(topic);
    if (kept is null)
    {
        Console.WriteLine($"FAIL: nothing kept on {topic}");
        return 1;
    }

    if (kept != $"{expectedReading} at QoS 0")
    {
        Console.WriteLine($"FAIL: {topic} is {kept}, expected {expectedReading}");
        return 1;
    }

    Console.WriteLine($"ok: {topic} is {kept}");
    return 0;
}
