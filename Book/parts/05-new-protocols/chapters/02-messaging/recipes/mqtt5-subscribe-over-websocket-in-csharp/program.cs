// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Reads retained MQTT messages over WebSocket from an in-process broker with Surl.Api, after publishing them over TCP,
// with Curl.Api. Run: dotnet run program.cs [-- case]
//   (no argument)  a message published over TCP is read over WebSocket
//   later          the same message is read twice, by two clients
//   wildcard       two topics are read with one filter
//   outside        a topic outside the filter keeps nothing
//   clear          an empty publish clears a topic
//   plain          a WebSocket client that is not an MQTT client
//   other-path     a WebSocket upgrade to another path
//   no-login       an account broker, a client with no login
//   clear-text     an account broker, the right password over the WebSocket
//   allowed        the same, with AllowPlaintextAuthentication
//   wrong          the same, with a wrong password
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "solution";
bool hasAccounts = scenario is "no-login" or "clear-text" or "allowed" or "wrong";

await using SurlServer server = await SurlServer.StartAsync(CreateBrokerOptions());
string tcpUrl = server.BoundUrls[0].ToString();
string webSocketUrl = server.BoundUrls[1].ToString();
string plainWebSocketUrl = webSocketUrl.Replace("mqtt5+ws://", "ws://");
await using CurlClient client = CurlClient.Create();
long lastEventSequence = 0;

switch (scenario)
{
    case "later":
        await PublishAsync("dash/temp", "21");
        await SubscribeAsync("first", "dash/temp");
        await SubscribeAsync("second", "dash/temp");
        break;
    case "wildcard":
        await PublishAsync("dash/temp", "21");
        await PublishAsync("dash/humidity", "22");
        await SubscribeAsync("dashboard", "dash/%23", shouldSortPayloads: true);
        break;
    case "outside":
        await PublishAsync("lab/temp", "5");
        await SubscribeAsync("dashboard", "lab/temp");
        break;
    case "clear":
        await PublishAsync("dash/temp", "21");
        await PublishAsync("dash/temp", "");
        await SubscribeAsync("dashboard", "dash/temp");
        break;
    case "plain":
        await TryUpgradeAsync("mqtt-less client", plainWebSocketUrl + "mqtt");
        break;
    case "other-path":
        await TryUpgradeAsync("other path", plainWebSocketUrl + "other");
        break;
    case "no-login":
        await SubscribeAsync("anonymous", "dash/temp");
        break;
    case "clear-text":
        await SubscribeAsync("ann", "dash/temp", "ann", "s3cret");
        break;
    case "allowed":
        await PublishAsync("dash/temp", "21", "ann", "s3cret");
        await SubscribeAsync("ann", "dash/temp", "ann", "s3cret");
        break;
    case "wrong":
        await SubscribeAsync("ann", "dash/temp", "ann", "wrong");
        break;
    default:
        await PublishAsync("dash/temp", "21");
        await SubscribeAsync("dashboard", "dash/temp");
        break;
}

return 0;

// One broker on two listen URLs: MQTT 3.1.1 over TCP for the devices, which Curl.Api can publish through, and MQTT 5
// over WebSocket for the dashboard. They share one message bus.
SurlServerOptions CreateBrokerOptions()
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "mqtt://127.0.0.1:0", "mqtt5+ws://127.0.0.1:0" },
        AllowAnonymous = !hasAccounts,
        AllowPlaintextAuthentication = scenario is "allowed" or "wrong",
        RecordExchanges = true,
        Topics = { "dash/#;retain" },
        AdditionalArguments = { "--mqtt5-disconnect-after-retained" },
    };
    if (hasAccounts)
    {
        options.Accounts.Add(new SurlAccount("ann", "s3cret"));
    }

    return options;
}

CurlRequest CreateRequest(HttpMethod method, string url, string? user, string? password)
{
    CurlAuthenticationOptions? login = user is null
        ? null
        : new CurlAuthenticationOptions { UserName = user, Password = password };
    return new CurlRequest(method, url) { Authentication = login };
}

// A publish over mqtt:// at quality of service 0 is not answered, so the call can return before the broker has applied
// it. The end of the client's exchange is recorded after, and that is what the program waits for, with a bound.
async Task PublishAsync(string topic, string payload, string? user = null, string? password = null)
{
    CurlRequest request = CreateRequest(HttpMethod.Post, tcpUrl + topic, user, password) with
    {
        Body = CurlContent.FromBytes(Encoding.UTF8.GetBytes(payload)),
    };
    await client.SendAsync(request, CancellationToken.None);
    await WaitForExchangeToEndAsync();
}

async Task WaitForExchangeToEndAsync()
{
    var nextExchangeEnd = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded, AfterSequence = lastEventSequence };
    SurlEvent endedEvent = await server.WaitForEventAsync(nextExchangeEnd, TimeSpan.FromSeconds(10));
    lastEventSequence = endedEvent.Sequence;
}

// A subscription over mqtt5+ws://: what comes back is the retained messages, the payloads alone. A refusal is a CurlException.
async Task SubscribeAsync(string clientName, string topic, string? user = null, string? password = null, bool shouldSortPayloads = false)
{
    try
    {
        string payloads = await ReadRetainedPayloadsAsync(topic, user, password);
        if (shouldSortPayloads)
        {
            payloads = SortTwoCharacterPayloads(payloads);
        }

        string shownPayloads = payloads.Length == 0 ? "nothing" : payloads;
        Console.WriteLine($"{clientName} reads {shownPayloads}");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{clientName} refused: curl error {(int)failure.Code}: {failure.Message}");
    }
}

async Task<string> ReadRetainedPayloadsAsync(string topic, string? user, string? password)
{
    CurlRequest request = CreateRequest(HttpMethod.Get, webSocketUrl + topic, user, password);
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    using var bytes = new MemoryStream();
    await body.CopyToAsync(bytes);
    return Encoding.UTF8.GetString(bytes.ToArray());
}

// Two payloads arrive one after the other, in no promised order: show them in a fixed one.
static string SortTwoCharacterPayloads(string payloads)
{
    IEnumerable<string> sortedPayloads = Enumerable
        .Range(0, payloads.Length / 2)
        .Select(index => payloads.Substring(index * 2, 2))
        .Order();
    return string.Concat(sortedPayloads);
}

// A WebSocket client that is not an MQTT client: the upgrade is refused, and the refusal is a CurlException.
async Task TryUpgradeAsync(string clientName, string url)
{
    try
    {
        await client.SendAsync(new CurlRequest(HttpMethod.Get, url), CancellationToken.None);
        Console.WriteLine($"{clientName} upgraded");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{clientName} refused: curl error {(int)failure.Code}: {failure.Message}");
    }
}
