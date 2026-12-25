// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Runs an Oblivious DNS over HTTPS proxy and target as two Surl.Api servers in one process, fetches a
// file by a name only the target knows, and reads what each half learned from its events.
// Run: dotnet run proxy-and-target.cs -- <scenario>
//   look-up          fetch by name and print both halves' events (the default)
//   not-in-zone      a name the zone does not hold
//   strict-proxy     the proxy checks the target's certificate, as it does unless told otherwise
//   target-down      the target stops and the proxy stays
//   no-https         a start with OdohTarget on a DNS listener that does not serve HTTPS
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "look-up";
if (scenario == "no-https")
{
    return await ReportRefusedStartAsync();
}

await using SurlServer target = await StartTargetAsync();
await using SurlServer proxy = await StartProxyAsync(shouldTrustAnyTarget: scenario != "strict-proxy");
await using SurlServer service = await StartServiceAsync();
if (scenario == "target-down")
{
    await target.StopAsync(CancellationToken.None);
}

string hostName = scenario == "not-in-zone" ? "old-api.example.test" : "api.example.test";
Console.WriteLine(await FetchByNameAsync(hostName));
switch (scenario)
{
    case "look-up":
        await PrintWhatTheProxySawAsync();
        await PrintWhatTheTargetSawAsync();
        break;
    case "strict-proxy":
        await PrintWhatTheProxySawAsync();
        break;
}

return 0;

// The zone gives api.example.test the loopback address, where the service listens.
static async Task<SurlServer> StartTargetAsync()
{
    const string zone = """
        $TTL 60
        @    IN SOA ns.example.test. host.example.test. 1 7200 3600 1209600 300
        @    IN NS  ns.example.test.
        ns   IN A   127.0.0.1
        api  IN A   127.0.0.1

        """;
    var options = new SurlServerOptions
    {
        ListenUrls = { "dns://127.0.0.1:0" },
        SelfSigned = true,
        OdohTarget = true,
        RecordExchanges = true,
        DnsZones = [new SurlDnsZone("example.test", zone)],
    };
    options.AdditionalArguments.Add("--dns-transport");
    options.AdditionalArguments.Add("https");
    return await SurlServer.StartAsync(options);
}

static async Task<SurlServer> StartProxyAsync(bool shouldTrustAnyTarget)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "dns://127.0.0.1:0" },
        SelfSigned = true,
        OdohProxy = true,
        OdohProxyInsecure = shouldTrustAnyTarget,
        RecordExchanges = true,
    };
    options.AdditionalArguments.Add("--dns-transport");
    options.AdditionalArguments.Add("https");
    return await SurlServer.StartAsync(options);
}

static async Task<SurlServer> StartServiceAsync()
{
    var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
    options.Files["status.txt"] = "orders api: up\n"u8.ToArray();
    return await SurlServer.StartAsync(options);
}

async Task<string> FetchByNameAsync(string hostName)
{
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, $"http://{hostName}:{service.BoundUrl.Port}/status.txt")
    {
        ExtensionOptions =
        [
            new("odoh-proxy", $"https://127.0.0.1:{proxy.BoundUrl.Port}/odoh-proxy"),
            new("odoh-target", $"https://127.0.0.1:{target.BoundUrl.Port}/dns-query"),
        ],
        // Both halves have throwaway certificates.
        Tls = new CurlTlsOptions { Origin = new CurlTlsPeerOptions { VerifyPeer = false } },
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

async Task PrintWhatTheProxySawAsync()
{
    ObliviousDnsEvent forwarded = (await WaitForObliviousEventsAsync(proxy, count: 1)).First();
    bool isForOurTarget = forwarded.TargetHost == $"127.0.0.1:{target.BoundUrl.Port}";
    Console.WriteLine($"{forwarded.Role} saw: our target {isForOurTarget}, name \"{forwarded.Name}\", answered {forwarded.Status}");
}

// curl asks for an IPv6 address (AAAA) and an IPv4 one (A).
async Task PrintWhatTheTargetSawAsync()
{
    IEnumerable<string> questions = (await WaitForObliviousEventsAsync(target, count: 2))
        .Select(answered => $"{answered.Role} saw: {answered.RecordType} {answered.Name}, {answered.ResponseCode}")
        .Order();
    foreach (string question in questions)
    {
        Console.WriteLine(question);
    }
}

// An event can trail the answer by a moment, so look again until enough are there, for up to 10 s.
static async Task<List<ObliviousDnsEvent>> WaitForObliviousEventsAsync(SurlServer server, int count)
{
    var obliviousQueries = new SurlEventQuery { Kind = SurlEventKind.ObliviousDns };
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (server.FindEvents(obliviousQueries).Count() < count && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
    }

    return server.FindEvents(obliviousQueries).Cast<ObliviousDnsEvent>().ToList();
}

static async Task<int> ReportRefusedStartAsync()
{
    try
    {
        var options = new SurlServerOptions { ListenUrls = { "dns://127.0.0.1:0" }, OdohTarget = true };
        await using SurlServer server = await SurlServer.StartAsync(options);
        return 0;
    }
    catch (SurlServerStartException refusal)
    {
        Console.WriteLine($"{refusal.ExitCode}: {refusal.Message}");
        return 1;
    }
}
