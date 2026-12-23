// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Opens a WebSocket by extended CONNECT over HTTP/2 (RFC 8441) through Curl.Api and reads the
// message the server sends. Surl.Api has no extended CONNECT server, so the HTTP/2 server here
// is a few lines of ASP.NET Core Kestrel; Surl.Api serves the WebSocket over HTTP/1.1 only.
// Run: dotnet run program.cs [-- surl | without | surl-without | h1 | h3 | misspelt]
//   (no argument) ws-extended-connect h2 against the Kestrel HTTP/2 server
//   surl          ws-extended-connect h2 against a Surl.Api server, which speaks HTTP/1.1
//   without       no option, against the Kestrel HTTP/2 server
//   surl-without  no option, against the Surl.Api server
//   h1            the option's value h1
//   h3            the value h3 with a ws:// URL
//   misspelt      the option named ws-extended-connec
#:sdk Microsoft.NET.Sdk.Web
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Net;
using System.Net.WebSockets;
using Curl.Api;
using Curl.Api.Errors;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "";

await using WebApplication http2Server = await StartHttp2ServerAsync();
var surlOptions = new SurlServerOptions { ListenUrls = { "ws://127.0.0.1:0" } };
surlOptions.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer surlServer = await SurlServer.StartAsync(surlOptions);

string http2Url = http2Server.Urls.First().Replace("http://", "ws://") + "/";
string url = scenario.StartsWith("surl") ? $"{surlServer.BoundUrl}hello.txt" : http2Url;

await using CurlClient client = CurlClient.Create();
using var timeLimit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
try
{
    var request = new CurlRequest(HttpMethod.Get, url) { ExtensionOptions = ExtensionOptionsFor(scenario) };
    CurlResponse response = await client.SendAsync(request, timeLimit.Token);
    await using Stream body = response.Body;
    string message = await new StreamReader(body).ReadToEndAsync(timeLimit.Token);
    Console.WriteLine($"message: {message.TrimEnd()}");
}
catch (CurlException failure)
{
    Console.WriteLine($"CurlException {(int)failure.Code} {failure.Code}");
    Console.WriteLine(failure.Message);
}

return 0;

KeyValuePair<string, string?>[] ExtensionOptionsFor(string whichScenario) => whichScenario switch
{
    "without" or "surl-without" => [],
    "h1" => [new("ws-extended-connect", "h1")],
    "h3" => [new("ws-extended-connect", "h3")],
    "misspelt" => [new("ws-extended-connec", "h2")],
    _ => [new("ws-extended-connect", "h2")],
};

// HttpProtocols.Http2 is HTTP/2 over plain TCP: ASP.NET Core accepts the WebSocket by extended CONNECT
// on it and tells the client it may, with SETTINGS_ENABLE_CONNECT_PROTOCOL.
static async Task<WebApplication> StartHttp2ServerAsync()
{
    WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
    builder.Logging.ClearProviders();
    builder.WebHost.ConfigureKestrel(kestrel =>
        kestrel.Listen(IPAddress.Loopback, 0, listen => listen.Protocols = HttpProtocols.Http2));
    WebApplication app = builder.Build();
    app.UseWebSockets();
    app.Map("/", async (HttpContext context) =>
    {
        using WebSocket webSocket = await context.WebSockets.AcceptWebSocketAsync();
        await webSocket.SendAsync("hello from kestrel over HTTP/2"u8.ToArray(), WebSocketMessageType.Text, true, CancellationToken.None);
        await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
    });
    await app.StartAsync();
    return app;
}
