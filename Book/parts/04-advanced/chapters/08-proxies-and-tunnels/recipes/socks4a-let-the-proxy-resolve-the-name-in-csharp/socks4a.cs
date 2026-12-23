// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# test of a client that must not resolve names: Surl.Api runs an origin and a SOCKS4a server in
// one server, Curl.Api fetches through it, and the server's log says what name it was given.
// Run: dotnet run socks4a.cs -- <case>
//   name         socks4a://: the client sends the name localhost and the server resolves it (the default)
//   address      socks4://: the client resolves the name itself, through Resolve, and sends an address
//   client-name  socks4a:// with a name only the client knows, origin.test: the server cannot resolve it
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;

string scenario = args.Length > 0 ? args[0] : "name";

// One server: the origin on localhost, and a SOCKS4a server, logging at verbose.
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "http://localhost:0", "socks4a://127.0.0.1:0" },
    Log = TextWriter.Synchronized(serverLog),
    LogLevel = LogLevel.Verbose,
};
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
Uri originUrl = server.BoundUrls[0];
Uri socksUrl = server.BoundUrls[1];

// The client under test: the scheme of the proxy URL says who resolves names, and Resolve teaches
// the client a name nobody else knows.
string proxyScheme = scenario == "address" ? "socks4" : "socks4a";
string targetUrl = scenario switch
{
    "address" or "client-name" => $"http://origin.test:{originUrl.Port}/hello.txt",
    _ => $"{originUrl}hello.txt",
};
await using CurlClient client = CurlClient.Create(new CurlClientOptions
{
    Proxy = new CurlProxyOptions { Proxy = $"{proxyScheme}://127.0.0.1:{socksUrl.Port}" },
    Network = new CurlNetworkOptions { Resolve = [$"origin.test:{originUrl.Port}:127.0.0.1"] },
    Timeout = TimeSpan.FromSeconds(20),
});
Console.WriteLine(await FetchAsync(targetUrl));

// What the SOCKS server said it did: its "Connected to" and "Answered" event lines.
await server.StopAsync();
IEnumerable<string> socksEventLines = serverLog
    .ToString()
    .Split('\n')
    .Where(line => line.Contains(" * Connected to ") || line.Contains(" * Answered "));
foreach (string line in socksEventLines)
{
    Console.WriteLine(line.TrimEnd());
}

return 0;

async Task<string> FetchAsync(string url)
{
    try
    {
        CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, url), CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        return $"{response.StatusCode}, {text.TrimEnd()}";
    }
    catch (CurlException failure)
    {
        return $"CurlException {(int)failure.Code} {failure.Code}: {failure.Message}";
    }
}
