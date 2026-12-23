// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# test of a client behind a SOCKS5 proxy: Surl.Api runs an origin and a SOCKS5 server in one
// server, Curl.Api fetches through it, and the server's log says what the SOCKS server did.
// Run: dotnet run socks.cs -- <case>
//   fetch        socks5h://: the server resolves localhost (the default)
//   local        socks5://: the client resolves origin.test itself, through Resolve
//   remote-name  socks5h:// with the same name: the server cannot resolve it
//   socks4       a SOCKS4 client
//   outside      an origin outside loopback, 192.0.2.1
//   no-login     a server with an account, and a client with no login
//   in-clear     the same server and the right login, sent in clear
//   plaintext    the same, to a server that allows passwords in clear
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;

string scenario = args.Length > 0 ? args[0] : "fetch";
bool doesServerHaveAccount = scenario is "no-login" or "in-clear" or "plaintext";
bool shouldClientLogIn = scenario is "in-clear" or "plaintext";

// One server: the origin on localhost, and a SOCKS5 server, logging at verbose.
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "http://localhost:0", "socks5h://127.0.0.1:0" },
    Log = TextWriter.Synchronized(serverLog),
    LogLevel = LogLevel.Verbose,
    AllowPlaintextAuthentication = scenario == "plaintext",
};
if (doesServerHaveAccount)
{
    // -U names the accounts of every proxy listener, the SOCKS server's included.
    options.AdditionalArguments.Add("-U");
    options.AdditionalArguments.Add("app:socks-pw");
}

options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
Uri originUrl = server.BoundUrls[0];
Uri socksUrl = server.BoundUrls[1];
int originPort = originUrl.Port;

// The client under test: the scheme of the proxy URL says who resolves names.
string proxyScheme = scenario switch
{
    "local" => "socks5",
    "socks4" => "socks4",
    _ => "socks5h",
};
string targetUrl = scenario switch
{
    "local" or "remote-name" => $"http://origin.test:{originPort}/hello.txt",
    "outside" => "http://192.0.2.1/hello.txt",
    _ => $"{originUrl}hello.txt",
};
CurlAuthenticationOptions? proxyLogin = shouldClientLogIn
    ? new CurlAuthenticationOptions { ProxyUserPassword = "app:socks-pw" }
    : null;
await using CurlClient client = CurlClient.Create(new CurlClientOptions
{
    Proxy = new CurlProxyOptions { Proxy = $"{proxyScheme}://127.0.0.1:{socksUrl.Port}" },
    Network = new CurlNetworkOptions { Resolve = [$"origin.test:{originPort}:127.0.0.1"] },
    Authentication = proxyLogin,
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
