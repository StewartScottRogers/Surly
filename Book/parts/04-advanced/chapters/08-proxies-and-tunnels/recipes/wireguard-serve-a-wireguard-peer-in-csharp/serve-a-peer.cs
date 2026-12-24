// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Surl.Api serves one file inside a WireGuard tunnel, and Curl.Api fetches it through the tunnel,
// all in this process and with no network interface made.
// Run: dotnet run serve-a-peer.cs -- <case>
//   fetch        the client whose key the server lists (the default)
//   stranger     a client whose key the server does not list
//   accept-any   the same stranger, with WireGuardAcceptAnyPeer on
//   cut-short    a listed client key that was cut short in pasting
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Net;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

// Test keys on purpose: each private key is the base64 of a sentence that says so.
const string ClientPrivateKey = "eW91ciB0ZXN0IGtleSwgbmV2ZXIgZm9yIHJlYWwgMDI=";
const string ClientPublicKey = "XTtX2ao3SrlkIQHRm7zQ/uMH3/fbSgA6F5ZWidiHwzU=";
const string StrangerPrivateKey = "b3RoZXIgdGVzdCBrZXkgbmV2ZXIgZm9yIHJlYWwgMDM=";

string scenario = args.Length > 0 ? args[0] : "fetch";

// Port 0 takes a free UDP port for the tunnel. 10.77.0.1 is the server's own address inside it.
var options = new SurlServerOptions
{
    ListenUrls = { "wireguard://127.0.0.1:0", "http://10.77.0.1/" },
    RecordExchanges = true,
};
options.Files["hello.txt"] = "hello from inside the tunnel\n"u8.ToArray();
if (scenario is "accept-any")
{
    options.WireGuardAcceptAnyPeer = true;
}
else
{
    string listedKey = scenario is "cut-short" ? ClientPublicKey[..20] : ClientPublicKey;
    options.WireGuardPeers.Add(new SurlWireGuardPeer(listedKey) { ClientAddress = "10.77.0.2" });
}

try
{
    await using SurlServer server = await SurlServer.StartAsync(options);
    string clientPrivateKey = scenario is not ("stranger" or "accept-any") ? ClientPrivateKey : StrangerPrivateKey;
    string wireGuardFile = WriteWireGuardFile(server, clientPrivateKey);
    Console.WriteLine(await FetchThroughTunnelAsync(wireGuardFile));
    PrintWhatTheServerSaw(server);
}
catch (SurlServerStartException refusal)
{
    Console.WriteLine($"not started, {(int)refusal.ExitCode}: {refusal.Message}");
}

return 0;

// The client's wg-quick file. The server made its own key at start and says its public half.
static string WriteWireGuardFile(SurlServer server, string clientPrivateKey)
{
    int tunnelPort = server.BoundUrl.Port;
    string path = Path.Combine(Path.GetTempPath(), $"surly-wg-{Environment.ProcessId}.conf");
    File.WriteAllText(path, $"""
        [Interface]
        PrivateKey = {clientPrivateKey}
        Address = 10.77.0.2/32

        [Peer]
        PublicKey = {server.WireGuardPublicKey}
        Endpoint = 127.0.0.1:{tunnelPort}
        AllowedIPs = 10.77.0.0/24
        """);
    return path;
}

static async Task<string> FetchThroughTunnelAsync(string wireGuardFile)
{
    await using CurlClient client = CurlClient.Create(new CurlClientOptions { ConnectTimeout = TimeSpan.FromSeconds(10) });
    var request = new CurlRequest(HttpMethod.Get, "http://10.77.0.1/hello.txt")
    {
        ExtensionOptions = [new("wireguard", wireGuardFile)],
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        return $"{(int)response.StatusCode}, {text.TrimEnd()}";
    }
    catch (CurlException failure)
    {
        return $"CurlException {(int)failure.Code} {failure.Code}";
    }
    finally
    {
        File.Delete(wireGuardFile);
    }
}

// The server knows what a silent refusal hides from the client: whose key asked, and the answer.
static void PrintWhatTheServerSaw(SurlServer server)
{
    LoginJudgedEvent handshake = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged })
        .OfType<LoginJudgedEvent>()
        .First();
    Console.WriteLine($"key accepted: {handshake.IsAccepted}, listed client: {handshake.Account == ClientPublicKey}");

    IEnumerable<IPAddress> clientsInsideTheTunnel = server.Exchanges
        .Where(exchange => exchange.Scheme == "http")
        .Select(exchange => ((IPEndPoint)exchange.Client).Address);
    Console.WriteLine($"HTTP clients inside the tunnel: {string.Join(", ", clientsInsideTheTunnel)}");
}
