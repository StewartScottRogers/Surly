// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent on a network that allows only a SOCKS5 proxy: surl-mcp runs HTTP and FTP services and
// the proxy, curl-mcp's transfer tool calls both services through the proxy, and the agent reads
// the proxy's record with get_exchanges.
// Run: dotnet run through-socks.cs [-- <case>]
//   (no argument)  HTTP and FTP through the proxy, then the proxy's record
//   locked         FTP through the proxy to a service that takes no anonymous login
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args.Length > 0 ? args[0] : "calls";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The test network: HTTP and FTP on localhost, and the SOCKS5 proxy, in one server.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://localhost:0", "ftp://localhost:0", "socks5h://127.0.0.1:0" },
    ["arguments"] = new[] { "--allow-anonymous" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string[] boundUrls = startedServer
    .GetProperty("bound_urls")
    .EnumerateArray()
    .Select(url => url.GetString()!)
    .ToArray();
string ftpUrl = boundUrls[1];
string socksUrl = boundUrls[2];
int httpPort = new Uri(boundUrls[0]).Port;
int ftpPort = new Uri(ftpUrl).Port;

int lockedPort = await StartLockedFtpServiceAsync();

string[] targets = mode == "locked"
    ? [$"ftp://localhost:{lockedPort}/hello.txt"]
    : [$"http://localhost:{httpPort}/hello.txt", $"ftp://localhost:{ftpPort}/hello.txt"];
foreach (string target in targets)
{
    string scheme = target[..target.IndexOf(':')];
    string outcome = await FetchThroughProxyAsync(target);
    Console.WriteLine($"{scheme}: {outcome}");
}

int passivePort = await PassivePortFromFtpRecordAsync();
await PrintProxyExchangesAsync();
return 0;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}

// An FTP service as surl starts by default: no anonymous login.
async Task<int> StartLockedFtpServiceAsync()
{
    CallToolResult lockedStarted = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "ftp://localhost:0" },
    });
    string lockedUrl = lockedStarted.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
    return new Uri(lockedUrl).Port;
}

// Every call goes through the proxy, which resolves localhost (socks5h).
async Task<string> FetchThroughProxyAsync(string target)
{
    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = target,
        ["proxy"] = $"socks5h://127.0.0.1:{new Uri(socksUrl).Port}",
        ["timeoutSeconds"] = 20,
    });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    if (result.IsError is true)
    {
        string failureText = answer.RootElement.GetProperty("failure").GetProperty("text").GetString()!;
        return failureText.Split('\n').Last();
    }

    string body = answer.RootElement.GetProperty("body").GetProperty("content").GetString()!;
    return body.TrimEnd();
}

// The FTP passive port: the one in the FTP service's 229 reply, from its own record.
async Task<int> PassivePortFromFtpRecordAsync()
{
    CallToolResult ftpRecord = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["listen_url"] = ftpUrl,
    });
    return ftpRecord.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Select(chunk => chunk.GetProperty("data").GetString()!)
        .Where(data => data.StartsWith("229 "))
        .Select(reply => int.Parse(reply.Split("|||")[1].Split('|')[0]))
        .FirstOrDefault();
}

// The proxy's record: each exchange on its listen URL.
async Task PrintProxyExchangesAsync()
{
    CallToolResult proxyRecord = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["listen_url"] = socksUrl,
    });
    foreach (JsonElement exchange in proxyRecord.StructuredContent!.Value.GetProperty("exchanges").EnumerateArray())
    {
        byte[] connectRequest = ClientConnectRequest(exchange);
        (string host, int port) = HostAndPortOf(connectRequest);
        Console.WriteLine($"proxy exchange: {host}, {DescribePort(port)}");
    }
}

// The client's second message is its request.
byte[] ClientConnectRequest(JsonElement exchange)
{
    return exchange
        .GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(chunk => Convert.FromBase64String(chunk.GetProperty("data").GetString()!))
        .ElementAt(1);
}

// The request is 05 01 00 03, the name's length, the name, and the port in two bytes (RFC 1928).
(string Host, int Port) HostAndPortOf(byte[] connectRequest)
{
    const int NameLengthOffset = 4;
    const int NameOffset = 5;
    int nameLength = connectRequest[NameLengthOffset];
    string host = Encoding.ASCII.GetString(connectRequest, NameOffset, nameLength);
    int portOffset = NameOffset + nameLength;
    int port = connectRequest[portOffset] << 8 | connectRequest[portOffset + 1];
    return (host, port);
}

string DescribePort(int port)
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

    return "another port";
}
