// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Runs an Oblivious HTTP gateway and relay as two Surl.Api servers in one process, sends a sealed
// request through them with Curl.Api, and reads what each half learned.
// Run: dotnet run relay-and-gateway.cs -- <scenario>
//   fetch          send one request and print the event the gateway published (the default)
//   who-saw-what   search what each half received for the request and for the client's User-Agent
//   same-key       the gateway is replaced by one with the same OhttpKey; the client keeps its saved keys
//   new-key        the gateway is replaced by one that makes its own key
//   gateway-down   the gateway stops and the relay stays
//   bad-key        a start with an OhttpKey that is not a key
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Security.Cryptography;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "fetch";
string gatewayKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

if (scenario == "bad-key")
{
    return await ReportRefusedStartAsync();
}

await using CurlClient client = CurlClient.Create();
await using SurlServer gateway = await StartGatewayAsync(gatewayKey);
byte[] savedKeys = await FetchKeyConfigurationAsync(gateway);
await File.WriteAllBytesAsync("gateway.keys", savedKeys);

if (scenario is "same-key" or "new-key")
{
    string? replacementKey = scenario == "same-key" ? gatewayKey : null;
    await using SurlServer replacement = await StartGatewayAsync(replacementKey);
    await using SurlServer relayToReplacement = await StartRelayAsync(replacement);
    Console.WriteLine(await SendThroughAsync(relayToReplacement));
    return 0;
}

await using SurlServer relay = await StartRelayAsync(gateway);
if (scenario == "gateway-down")
{
    await gateway.StopAsync(CancellationToken.None);
}

Console.WriteLine(await SendThroughAsync(relay));
switch (scenario)
{
    case "fetch":
        await PrintWhatTheGatewayOpenedAsync(gateway);
        break;
    case "who-saw-what":
        Console.WriteLine($"relay saw a sealed request: {HasReceived(relay, "message/ohttp-req")}");
        Console.WriteLine($"relay saw my-agent: {HasReceived(relay, "my-agent")}, hello.txt: {HasReceived(relay, "hello.txt")}");
        Console.WriteLine($"gateway saw my-agent: {HasReceived(gateway, "my-agent")}");
        break;
}

return 0;

// A null key has the gateway make one of its own at start.
static async Task<SurlServer> StartGatewayAsync(string? key)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "http://127.0.0.1:0" },
        OhttpGatewayPath = "/gateway",
        OhttpKey = key,
        RecordExchanges = true,
    };
    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
    return await SurlServer.StartAsync(options);
}

static async Task<SurlServer> StartRelayAsync(SurlServer gateway)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "http://127.0.0.1:0" },
        OhttpRelays = { new SurlObliviousRelay("/relay", $"{gateway.BoundUrl}gateway") },
        RecordExchanges = true,
    };
    return await SurlServer.StartAsync(options);
}

async Task<byte[]> FetchKeyConfigurationAsync(SurlServer gateway)
{
    var request = new CurlRequest(HttpMethod.Get, $"{gateway.BoundUrl}gateway");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    var keys = new MemoryStream();
    await body.CopyToAsync(keys);
    return keys.ToArray();
}

// surl.test is a name nobody resolves: the gateway answers for it from its own files.
async Task<string> SendThroughAsync(SurlServer relay)
{
    var request = new CurlRequest(HttpMethod.Get, "http://surl.test/hello.txt")
    {
        ExtensionOptions =
        [
            new("ohttp-relay", $"{relay.BoundUrl}relay"),
            new("ohttp-keys", "gateway.keys"),
        ],
        Http = new CurlHttpOptions { UserAgent = "my-agent" },
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        return $"{(int)response.StatusCode} {text.TrimEnd()}";
    }
    catch (CurlException failure)
    {
        return $"CurlException {(int)failure.Code} {failure.Code}: {failure.Message}";
    }
}

static async Task PrintWhatTheGatewayOpenedAsync(SurlServer gateway)
{
    var openedRequests = new SurlEventQuery { Kind = SurlEventKind.ObliviousRequest };
    SurlEvent published = await gateway.WaitForEventAsync(openedRequests, TimeSpan.FromSeconds(10), CancellationToken.None);
    var opened = (ObliviousRequestEvent)published;
    Console.WriteLine($"the gateway opened: {opened.Method} {opened.InnerScheme}://{opened.Authority}{opened.Path}, answered {opened.Status}");
}

static bool HasReceived(SurlServer server, string text)
{
    return server.Exchanges.Any(exchange => Encoding.Latin1.GetString(exchange.Received).Contains(text));
}

static async Task<int> ReportRefusedStartAsync()
{
    try
    {
        await using SurlServer gateway = await StartGatewayAsync("not a key");
        return 0;
    }
    catch (SurlServerStartException refusal)
    {
        Console.WriteLine($"{(int)refusal.ExitCode} {refusal.ExitCode}: {refusal.Message}");
        return 1;
    }
}
