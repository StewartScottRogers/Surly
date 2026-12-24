// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Hosts a server that takes WebSockets over HTTP/1.1, HTTP/2 and HTTP/3, opens one with Curl.Api,
// and asks the server which version the client used.
// Run: dotnet run program.cs [-- <version> [off]]
//   h2    open by extended CONNECT over HTTP/2 (the default)
//   h3    open by extended CONNECT over HTTP/3
//   h1    open with the HTTP/1.1 upgrade
//   off   after the version: a server that was not given WebSocketExtendedConnect
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Tls;
using Surl.Api;
using Surl.Protocol.Abstractions;

string version = args.Length > 0 ? args[0] : "h2";
bool shouldTakeExtendedConnect = !args.Contains("off");

byte[] file = "hello from surl\n"u8.ToArray();
var options = new SurlServerOptions
{
    ListenUrls = { "wss://127.0.0.1:0", "https://127.0.0.1:0" },
    SelfSigned = true,
    RecordExchanges = true,
};
options.Files["hello.txt"] = file;
options.AdditionalArguments.Add("--http3");
if (shouldTakeExtendedConnect)
{
    options.WebSocketExtendedConnect.Add("h2");
    options.WebSocketExtendedConnect.Add("h3");
}

await using SurlServer server = await SurlServer.StartAsync(options);

// A WebSocket over HTTP/3 goes to the https listener's port; the other two go to the wss listener's.
Uri listener = version == "h3" ? server.BoundUrls[1] : server.BoundUrls[0];
var request = new CurlRequest(HttpMethod.Get, $"wss://{listener.Authority}/hello.txt")
{
    ExtensionOptions = version == "h1" ? [] : [new("ws-extended-connect", version)],
};

byte[] serverCertificate = Encoding.ASCII.GetBytes(server.SelfSignedCertificatePem!);
var trustingTheServer = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = serverCertificate },
};
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = trustingTheServer });

using var timeLimit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
try
{
    CurlResponse response = await client.SendAsync(request, timeLimit.Token);
    var message = new byte[file.Length];
    await response.Body.ReadExactlyAsync(message, timeLimit.Token);
    Console.Write($"message: {Encoding.UTF8.GetString(message)}");
}
catch (CurlException refusal)
{
    Console.WriteLine($"refused: {refusal.Code} ({(int)refusal.Code}): {refusal.Message}");
}

// The server's side: it keeps an event for each WebSocket it opened.
IEnumerable<WebSocketOpenedEvent> openedWebSockets = server
    .FindEvents(new SurlEventQuery { Kind = SurlEventKind.WebSocketOpened })
    .OfType<WebSocketOpenedEvent>();
Console.WriteLine($"WebSockets the server opened: {openedWebSockets.Count()}");
foreach (WebSocketOpenedEvent opened in openedWebSockets)
{
    Console.WriteLine($"{opened.Path} over HTTP/{opened.HttpVersion}, on the {opened.Scheme} listener");
}

return 0;
