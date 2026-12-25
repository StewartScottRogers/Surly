// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Grants MQTT topics to groups of accounts on an in-process broker with Surl.Api, and checks with Curl.Api that a
// member of the wrong group is refused. Run: dotnet run program.cs [-- case]
//   (no argument)  a sensor publishes, a dashboard reads it
//   second         another member of the sensors group publishes
//   dashboard      a dashboard publishes: dropped; a sensor subscribes: refused
//   outsider       an account in neither group publishes and subscribes
//   grown          the outsider joins the sensors group, and publishes
//   wrong-password a wrong password
//   no-plaintext   a right password, with no AllowPlaintextAuthentication
//   bad-grant      three grants that name no account or group
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "solution";
const string Topic = "plant/line1/temp";

if (scenario == "bad-grant")
{
    return await TryToStartWithBadGrantsAsync();
}

// The broker: four accounts, two groups, and one grant line that gives each group its right. sensor3 is in no group,
// until the "grown" case puts it in the sensors group and changes nothing else.
bool hasSensor3JoinedTheSensors = scenario == "grown";
string sensorsGroup = hasSensor3JoinedTheSensors ? "sensors=sensor1,sensor2,sensor3" : "sensors=sensor1,sensor2";
var options = new SurlServerOptions
{
    ListenUrls = { "mqtt://127.0.0.1:0" },
    AllowPlaintextAuthentication = scenario != "no-plaintext",
    RecordExchanges = true,
    Accounts =
    {
        new SurlAccount("sensor1", "s1pass"),
        new SurlAccount("sensor2", "s2pass"),
        new SurlAccount("sensor3", "s3pass"),
        new SurlAccount("dash1", "d1pass"),
    },
    Groups = { sensorsGroup, "dashboards=dash1" },
    Topics = { "plant/#;retain" },
    TopicAccess = { "plant/#=@sensors:pub,@dashboards:sub" },
};
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();
long lastSequence = 0;

switch (scenario)
{
    case "second":
        await PublishAsync("sensor1", "s1pass", "21");
        await PublishAsync("sensor2", "s2pass", "22");
        await ReadAsync("dash1", "d1pass");
        break;
    case "dashboard":
        await PublishAsync("sensor1", "s1pass", "22");
        await PublishAsync("dash1", "d1pass", "99");
        Console.WriteLine($"kept: {await KeptAsync()}");
        await ReadAsync("sensor1", "s1pass");
        break;
    case "outsider":
        await PublishAsync("sensor1", "s1pass", "22");
        await PublishAsync("sensor3", "s3pass", "77");
        Console.WriteLine($"kept: {await KeptAsync()}");
        await ReadAsync("sensor3", "s3pass");
        break;
    case "grown":
        await PublishAsync("sensor3", "s3pass", "23");
        await ReadAsync("dash1", "d1pass");
        break;
    case "wrong-password":
        await ReadAsync("dash1", "nope");
        break;
    case "no-plaintext":
        await ReadAsync("sensor1", "s1pass");
        break;
    default:
        await PublishAsync("sensor1", "s1pass", "21");
        await ReadAsync("dash1", "d1pass");
        break;
}

return 0;

// A client's request for the topic, with the login in the CONNECT; Curl.Api sends a POST as a publish, a GET as a subscribe.
CurlRequest Request(HttpMethod method, string user, string password)
{
    return new CurlRequest(method, $"{server.BoundUrl}{Topic}")
    {
        Authentication = new CurlAuthenticationOptions { UserName = user, Password = password },
    };
}

// A publish is not acknowledged, so the call can return before the broker has applied it, or dropped it. The end of
// the client's exchange is recorded after, and that is what the test waits for, with a bound, not a sleep.
async Task PublishAsync(string user, string password, string text)
{
    CurlContent message = CurlContent.FromBytes(Encoding.UTF8.GetBytes(text));
    CurlRequest request = Request(HttpMethod.Post, user, password) with { Body = message };
    await client.SendAsync(request, CancellationToken.None);
    var nextExchangeEnd = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded, AfterSequence = lastSequence };
    SurlEvent ended = await server.WaitForEventAsync(nextExchangeEnd, TimeSpan.FromSeconds(10));
    lastSequence = ended.Sequence;
}

// A subscription: what comes back is the topic's two-byte length, the topic and the message. A refusal is a CurlException.
async Task ReadAsync(string user, string password)
{
    try
    {
        string message = await SubscribeAsync(user, password);
        Console.WriteLine($"{user} reads {message}");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{user} refused: curl error {(int)failure.Code}: {failure.Message}");
    }
}

async Task<string> SubscribeAsync(string user, string password)
{
    CurlResponse response = await client.SendAsync(Request(HttpMethod.Get, user, password), CancellationToken.None);
    await using Stream body = response.Body;
    using var bytes = new MemoryStream();
    await body.CopyToAsync(bytes);
    string text = Encoding.UTF8.GetString(bytes.ToArray());
    if (text.Length == 0)
    {
        return "nothing";
    }

    int topicLengthAndTopic = 2 + Topic.Length;
    return text[topicLengthAndTopic..];
}

// What the broker holds for the topic, read without a client, so it is not subject to the grants.
async Task<string> KeptAsync()
{
    SurlRetainedMessage? kept = await server.Messages.ReadRetainedAsync(Topic, CancellationToken.None);
    if (kept is null)
    {
        return "nothing";
    }

    return Encoding.UTF8.GetString(kept.Payload.Span);
}

// Grants and groups are checked as the server starts, so a bad one is a refusal to start, not a late failure.
async Task<int> TryToStartWithBadGrantsAsync()
{
    // Each pair is a group and a grant; the first names a group, the grant after it is the one under test.
    (string Group, string? Grant)[] badGrants =
    [
        ("sensors=sensor1", "plant/#=sensors:pub"),
        ("sensors=sensor1", "plant/#=@robots:pub"),
        ("sensors=sensor1,ghost", null),
    ];
    foreach ((string group, string? grant) in badGrants)
    {
        await TryToStartAsync(group, grant);
    }

    return 0;
}

async Task TryToStartAsync(string group, string? grant)
{
    var brokenOptions = new SurlServerOptions
    {
        ListenUrls = { "mqtt://127.0.0.1:0" },
        Accounts = { new SurlAccount("sensor1", "s1pass") },
    };
    brokenOptions.Groups.Add(group);
    if (grant is not null)
    {
        brokenOptions.TopicAccess.Add(grant);
    }

    try
    {
        await using SurlServer neverStarted = await SurlServer.StartAsync(brokenOptions);
        Console.WriteLine("started");
    }
    catch (SurlServerStartException failure)
    {
        Console.WriteLine($"{failure.GetType().Name}: {failure.Message}");
    }
}
