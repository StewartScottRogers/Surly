// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Refuses MQTT 5 publishes and subscribes by topic grant on an in-process broker with Surl.Api, and reads the reason
// codes back through Curl.Api. Run: dotnet run program.cs [-- case]
//   (no argument)  ann publishes 21, bob reads it
//   outside        ann subscribes outside every grant
//   pub-only       dan, granted pub, subscribes
//   no-grant       cy, with no grant, subscribes
//   sub-only       bob, granted sub, publishes: dropped
//   no-grant-pub   cy publishes: dropped
//   wrong-password a wrong password
//   no-login       no login at all
//   clear          a right password, with no AllowPlaintextAuthentication
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "solution";
const string Topic = "plant/line1/temp";

await using SurlServer server = await SurlServer.StartAsync(CreateBrokerOptions());
string subscriberUrl = server.BoundUrls[0].ToString();
string publisherUrl = server.BoundUrls[1].ToString();
await using CurlClient client = CurlClient.Create();
long lastEventSequence = 0;

switch (scenario)
{
    case "outside":
        await SubscribeAsync("ann", "annpw", "office/desk");
        break;
    case "pub-only":
        await SubscribeAsync("dan", "danpw", Topic);
        break;
    case "no-grant":
        await SubscribeAsync("cy", "cypw", Topic);
        break;
    case "sub-only":
        await ShowUngrantedPublishDroppedAsync("bob", "bobpw", "99");
        break;
    case "no-grant-pub":
        await ShowUngrantedPublishDroppedAsync("cy", "cypw", "77");
        break;
    case "wrong-password":
        await SubscribeAsync("ann", "wrong", Topic);
        break;
    case "no-login":
        await SubscribeAsync(null, null, Topic);
        break;
    case "clear":
        await SubscribeAsync("ann", "annpw", Topic);
        break;
    default:
        await PublishAsync("ann", "annpw", "21");
        await SubscribeAsync("bob", "bobpw", Topic);
        break;
}

return 0;

// The broker: MQTT 5 for the readers, and MQTT 3.1.1 beside it on the same message bus for the publishers, because
// Curl.Api reads over mqtt5:// but does not publish over it. One grant line gives each account its right.
SurlServerOptions CreateBrokerOptions()
{
    return new SurlServerOptions
    {
        ListenUrls = { "mqtt5://127.0.0.1:0", "mqtt://127.0.0.1:0" },
        AllowPlaintextAuthentication = scenario != "clear",
        RecordExchanges = true,
        Accounts =
        {
            new SurlAccount("ann", "annpw"),
            new SurlAccount("bob", "bobpw"),
            new SurlAccount("cy", "cypw"),
            new SurlAccount("dan", "danpw"),
        },
        Topics = { "plant/#;retain" },
        TopicAccess = { "plant/#=ann:pubsub,bob:sub,dan:pub" },
        AdditionalArguments = { "--mqtt5-disconnect-after-retained" },
    };
}

// ann publishes 21 first, then an account without the pub right publishes over it; a read afterwards shows 21 survived.
async Task ShowUngrantedPublishDroppedAsync(string ungrantedUser, string ungrantedPassword, string payload)
{
    await PublishAsync("ann", "annpw", "21");
    await PublishAsync(ungrantedUser, ungrantedPassword, payload);
    await SubscribeAsync("ann", "annpw", Topic);
}

CurlRequest CreateRequest(HttpMethod method, string url, string? user, string? password)
{
    CurlAuthenticationOptions? login = user is null
        ? null
        : new CurlAuthenticationOptions { UserName = user, Password = password };
    return new CurlRequest(method, url) { Authentication = login };
}

// A publish at quality of service 0 is not answered, so the call can return before the broker has applied it or dropped
// it. The end of the client's exchange is recorded after, and that is what the program waits for, with a bound.
async Task PublishAsync(string user, string password, string payload)
{
    CurlRequest request = CreateRequest(HttpMethod.Post, publisherUrl + Topic, user, password) with
    {
        Body = CurlContent.FromBytes(Encoding.UTF8.GetBytes(payload)),
    };
    await client.SendAsync(request, CancellationToken.None);

    var nextExchangeEnd = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded, AfterSequence = lastEventSequence };
    SurlEvent endedEvent = await server.WaitForEventAsync(nextExchangeEnd, TimeSpan.FromSeconds(10));
    lastEventSequence = endedEvent.Sequence;
}

// A subscription over mqtt5://: what comes back is the retained message, the payload alone. A refusal is a CurlException.
async Task SubscribeAsync(string? user, string? password, string topic)
{
    string accountName = user ?? "anonymous";
    try
    {
        string payload = await ReadRetainedPayloadAsync(user, password, topic);
        string shownPayload = payload.Length == 0 ? "nothing" : payload;
        Console.WriteLine($"{accountName} reads {shownPayload}");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{accountName} refused: curl error {(int)failure.Code}: {failure.Message}");
    }
}

async Task<string> ReadRetainedPayloadAsync(string? user, string? password, string topic)
{
    CurlRequest request = CreateRequest(HttpMethod.Get, subscriberUrl + topic, user, password);
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    using var bytes = new MemoryStream();
    await body.CopyToAsync(bytes);
    return Encoding.UTF8.GetString(bytes.ToArray());
}
