// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Runs a MASQUE proxy as a Surl.Api server in front of an HTTP/3 server, fetches through it with
// Curl.Api, and tests its limit and its login with a plain HttpClient.
// Run: dotnet run masque-proxy.cs -- <scenario>
//   fetch             fetch over HTTP/3 through the proxy and print the tunnel's event (the default)
//   outside-loopback  a target outside loopback, before and after --proxy-allow-origin
//   no-login          fetch through a proxy that asks for a login, with none
//   login             ask that proxy for a tunnel with the wrong password, then the right one
//   no-certificate    a start with a masque listen URL and no certificate
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Net.Http.Headers;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Http;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "fetch";
if (scenario == "no-certificate")
{
    return await ReportRefusedStartAsync();
}

await using SurlServer web = await StartHttp3ServerAsync();
string[] proxyArguments = scenario is "no-login" or "login" ? ["--proxy-user", "alice:s3cret"] : [];
await using SurlServer proxy = await StartMasqueProxyAsync(proxyArguments);

switch (scenario)
{
    case "fetch":
        Console.WriteLine(await FetchThroughAsync(proxy));
        await PrintClosedTunnelAsync(proxy);
        break;
    case "no-login":
        Console.WriteLine(await FetchThroughAsync(proxy));
        break;
    case "outside-loopback":
        Console.WriteLine($"loopback only: {await AskForTunnelAsync(proxy, "192.0.2.1", 443)}");
        await using (SurlServer widerProxy = await StartMasqueProxyAsync(["--proxy-allow-origin", "192.0.2.0/24"]))
        {
            Console.WriteLine($"192.0.2.0/24 allowed: {await AskForTunnelAsync(widerProxy, "192.0.2.1", 443)}");
        }

        break;
    case "login":
        Console.WriteLine($"wrong password: {await AskForTunnelAsync(proxy, "127.0.0.1", web.BoundUrl.Port, "alice:wrong")}");
        Console.WriteLine($"right password: {await AskForTunnelAsync(proxy, "127.0.0.1", web.BoundUrl.Port, "alice:s3cret")}");
        break;
}

return 0;

static async Task<SurlServer> StartHttp3ServerAsync()
{
    var options = new SurlServerOptions { ListenUrls = { "https://127.0.0.1:0" }, SelfSigned = true };
    options.AdditionalArguments.Add("--http3");
    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
    return await SurlServer.StartAsync(options);
}

static async Task<SurlServer> StartMasqueProxyAsync(string[] extraArguments)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "masque://127.0.0.1:0" },
        SelfSigned = true,
        RecordExchanges = true,
    };
    foreach (string argument in extraArguments)
    {
        options.AdditionalArguments.Add(argument);
    }

    return await SurlServer.StartAsync(options);
}

async Task<string> FetchThroughAsync(SurlServer proxy)
{
    string template = $"https://127.0.0.1:{proxy.BoundUrl.Port}/.well-known/masque/udp/{{target_host}}/{{target_port}}/";
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, $"https://127.0.0.1:{web.BoundUrl.Port}/hello.txt")
    {
        Http = new CurlHttpOptions { HttpVersion = Curl.Api.Options.Http.HttpVersion.Http3Only },
        ExtensionOptions = [new("masque", template)],
        // Both servers have throwaway certificates.
        Tls = new CurlTlsOptions { Origin = new CurlTlsPeerOptions { VerifyPeer = false } },
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        return $"HTTP/{response.Version} {(int)response.StatusCode} {text.TrimEnd()}";
    }
    catch (CurlException failure)
    {
        return $"CurlException {(int)failure.Code} {failure.Code}: {failure.Message}";
    }
}

// What a MASQUE client sends first: an HTTP/1.1 upgrade to connect-udp. 101 means the tunnel is open.
static async Task<string> AskForTunnelAsync(SurlServer proxy, string host, int port, string? login = null)
{
    using var handler = new HttpClientHandler
    {
        ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator,
    };
    using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20) };
    using var request = new HttpRequestMessage(
        HttpMethod.Get, $"https://127.0.0.1:{proxy.BoundUrl.Port}/.well-known/masque/udp/{host}/{port}/");
    request.Headers.Connection.Add("Upgrade");
    request.Headers.Upgrade.Add(new ProductHeaderValue("connect-udp"));
    request.Headers.Add("Capsule-Protocol", "?1");
    if (login is not null)
    {
        string credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(login));
        request.Headers.ProxyAuthorization = new AuthenticationHeaderValue("Basic", credentials);
    }

    using HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
    bool hasReason = response.Headers.TryGetValues("Proxy-Status", out IEnumerable<string>? reasons);
    return hasReason ? $"{(int)response.StatusCode} {reasons!.Single()}" : $"{(int)response.StatusCode}";
}

// The event for a closed tunnel has its totals. It can trail the fetch by a moment, so look again for up to 10 s.
async Task PrintClosedTunnelAsync(SurlServer proxy)
{
    var tunnelEvents = new SurlEventQuery { Kind = SurlEventKind.MasqueTunnel };
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    MasqueTunnelEvent? closedTunnel = null;
    while (closedTunnel is null && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        closedTunnel = proxy.FindEvents(tunnelEvents)
            .Cast<MasqueTunnelEvent>()
            .FirstOrDefault(tunnel => tunnel.State == "closed");
    }

    if (closedTunnel is null)
    {
        Console.WriteLine("no tunnel was closed within 10 s");
        return;
    }

    bool isToOurServer = closedTunnel.Target == $"127.0.0.1:{web.BoundUrl.Port}";
    bool hasCarriedBothWays = closedTunnel.DatagramsFromClient > 0 && closedTunnel.DatagramsToClient > 0;
    Console.WriteLine($"{closedTunnel.TunnelKind} tunnel closed, to our server: {isToOurServer}, datagrams both ways: {hasCarriedBothWays}");
}

static async Task<int> ReportRefusedStartAsync()
{
    try
    {
        var options = new SurlServerOptions { ListenUrls = { "masque://127.0.0.1:0" } };
        await using SurlServer proxy = await SurlServer.StartAsync(options);
        return 0;
    }
    catch (SurlServerStartException refusal)
    {
        Console.WriteLine($"{refusal.ExitCode}: {refusal.Message}");
        return 1;
    }
}
