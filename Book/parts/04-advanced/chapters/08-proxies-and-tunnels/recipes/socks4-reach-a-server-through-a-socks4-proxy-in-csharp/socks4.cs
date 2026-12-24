// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# test of a client behind a SOCKS4 proxy: Surl.Api runs an origin and a SOCKS4 server in one
// server, Curl.Api fetches through it, and the server's log says what the SOCKS server did.
// Run: dotnet run socks4.cs -- <case>
//   fetch    socks4://: the client resolves localhost and sends an address (the default)
//   name     socks4a://: the client sends the name and the server resolves it
//   outside  an origin outside loopback, 192.0.2.1
//   refused  an origin that is allowed but not listening, 127.0.0.1:1
//   socks5   a SOCKS5 client on the SOCKS4 listener
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;

string scenario = args.Length > 0 ? args[0] : "fetch";

// One server: the origin on localhost, and a SOCKS4 server, logging at verbose.
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "http://localhost:0", "socks4://127.0.0.1:0" },
    Log = TextWriter.Synchronized(serverLog),
    LogLevel = LogLevel.Verbose,
};
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
Uri originUrl = server.BoundUrls[0];
Uri socksUrl = server.BoundUrls[1];

// The client under test: the scheme of the proxy URL says who resolves names.
string proxyScheme = scenario switch
{
    "name" => "socks4a",
    "socks5" => "socks5",
    _ => "socks4",
};
string targetUrl = scenario switch
{
    "outside" => "http://192.0.2.1/hello.txt",
    "refused" => "http://127.0.0.1:1/hello.txt",
    _ => $"{originUrl}hello.txt",
};
await using CurlClient client = CurlClient.Create(new CurlClientOptions
{
    Proxy = new CurlProxyOptions { Proxy = $"{proxyScheme}://127.0.0.1:{socksUrl.Port}" },
    Timeout = TimeSpan.FromSeconds(20),
});
Console.WriteLine(await FetchAsync(targetUrl));

// What the SOCKS server said it did: its "Connected to" and "Answered" event lines.
await server.StopAsync();
IEnumerable<string> socksEventLines = serverLog
    .ToString()
    .Split('\n')
    .Where(line => line.Contains(" * Connected to ")
        || line.Contains(" * Answered ")
        || line.Contains("SOCKS5 greeting"));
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
