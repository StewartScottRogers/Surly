// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Opens a wss:// connection with Curl.Api to an in-process Surl.Api server with --ws-echo, sends a message
// and checks the reply. Run: dotnet run program.cs -- <case>
//   trusted    the client trusts server.pem (the default)
//   untrusted  the client has no trust for the server's certificate
//   insecure   the client skips the certificate check
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Tls;
using Surl.Api;

string caseName = args.Length > 0 ? args[0] : "trusted";

// The server: a WebSocket listener on TLS. --ws-echo has no SurlServerOptions property, so it goes in as surl's own option.
var options = new SurlServerOptions
{
    ListenUrls = { "wss://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
};
options.AdditionalArguments.Add("--ws-echo");
await using SurlServer server = await SurlServer.StartAsync(options);

await using CurlClient client = CurlClient.Create(BuildClientOptions(caseName));
using var timeLimit = new CancellationTokenSource(TimeSpan.FromSeconds(20));

try
{
    await using CurlWebSocket socket = await client.ConnectWebSocketAsync(server.BoundUrl.ToString(), timeLimit.Token);
    await socket.SendTextAsync("hello surl", timeLimit.Token);
    CurlWebSocketMessage reply = await socket.ReceiveAsync(timeLimit.Token);
    Console.WriteLine($"reply: {reply.Type} \"{reply.Text}\"");
    Console.WriteLine($"scheme: {server.BoundUrl.Scheme}");
    await socket.CloseAsync(1000, "done", timeLimit.Token);
}
catch (CurlException refused)
{
    Console.WriteLine($"refused: {refused.Code} ({(int)refused.Code})");
    return 1;
}

return 0;

static CurlClientOptions BuildClientOptions(string caseName)
{
    var peer = caseName switch
    {
        "trusted" => new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem" },
        "insecure" => new CurlTlsPeerOptions { VerifyPeer = false, VerifyHost = false },
        _ => new CurlTlsPeerOptions(),
    };
    return new CurlClientOptions { Tls = new CurlTlsOptions { Origin = peer } };
}
