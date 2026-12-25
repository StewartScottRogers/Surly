// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# test on a network that allows only a SOCKS5 proxy: Surl.Api runs HTTP and FTP services and
// the proxy in one server, Curl.Api calls both services through the proxy, and the proxy's log
// says which connections it made.
// Run: dotnet run through-socks.cs [-- <case>]
//   (no argument)  HTTP and FTP through the proxy, then the proxy's connections
//   locked         FTP through the proxy to a service that takes no anonymous login
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;

string mode = args.Length > 0 ? args[0] : "calls";

// The test network: HTTP and FTP on localhost, and the SOCKS5 proxy, logging at verbose.
// AllowAnonymous is --allow-anonymous: the FTP service takes the client's anonymous login.
var log = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "http://localhost:0", "ftp://localhost:0", "socks5h://127.0.0.1:0" },
    AllowAnonymous = true,
    Log = TextWriter.Synchronized(log),
    LogLevel = LogLevel.Verbose,
};
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
int httpPort = server.BoundUrls[0].Port;
int ftpPort = server.BoundUrls[1].Port;
int socksPort = server.BoundUrls[2].Port;

// An FTP service as surl starts by default: no anonymous login.
await using SurlServer locked = await SurlServer.StartAsync(new SurlServerOptions { ListenUrls = { "ftp://localhost:0" } });
int lockedPort = locked.BoundUrl.Port;

string[] targets = mode == "locked"
    ? [$"ftp://localhost:{lockedPort}/hello.txt"]
    : [$"http://localhost:{httpPort}/hello.txt", $"ftp://localhost:{ftpPort}/hello.txt"];
await CallEachThroughProxyAsync(targets);

await server.StopAsync();
PrintProxyConnections(log.ToString());
return 0;

// The client: every call goes through the proxy, which resolves localhost (socks5h).
async Task CallEachThroughProxyAsync(string[] targetUrls)
{
    var clientOptions = new CurlClientOptions
    {
        Proxy = new CurlProxyOptions { Proxy = $"socks5h://127.0.0.1:{socksPort}" },
        Timeout = TimeSpan.FromSeconds(20),
    };
    await using CurlClient client = CurlClient.Create(clientOptions);
    foreach (string target in targetUrls)
    {
        string scheme = target[..target.IndexOf(':')];
        string outcome = await FetchAsync(client, target);
        Console.WriteLine($"{scheme}: {outcome}");
    }
}

async Task<string> FetchAsync(CurlClient client, string target)
{
    try
    {
        CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, target), CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        return text.TrimEnd();
    }
    catch (CurlException failure)
    {
        return $"CurlException {failure.Code} ({(int)failure.Code})";
    }
}

// The proxy's record: each "Connected to" line of its log, read once the server has stopped.
void PrintProxyConnections(string logText)
{
    int? passivePort = PassivePortFromReply(logText);
    MatchCollection connections = Regex.Matches(logText, @"\* Connected to localhost:(\d+); answered 05 00\.");
    foreach (Match connected in connections)
    {
        int port = int.Parse(connected.Groups[1].Value);
        Console.WriteLine($"proxy connected to {DescribePort(port, passivePort)}");
    }
}

// The FTP passive port is the one in the FTP service's 229 reply.
int? PassivePortFromReply(string logText)
{
    Match passiveReply = Regex.Match(logText, @"229 Entering Extended Passive Mode \(\|\|\|(\d+)\|\)");
    if (!passiveReply.Success)
    {
        return null;
    }

    return int.Parse(passiveReply.Groups[1].Value);
}

string DescribePort(int port, int? passivePort)
{
    if (port == httpPort)
    {
        return "the HTTP service";
    }

    if (port == ftpPort)
    {
        return "the FTP service";
    }

    if (port == lockedPort)
    {
        return "the locked FTP service";
    }

    if (port == passivePort)
    {
        return "the FTP passive port from the 229 reply";
    }

    return $"port {port}";
}
