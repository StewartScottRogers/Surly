// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent asks for HTTP/3 through curl-mcp's curl tool from a surl-mcp server with no HTTP/3,
// and reports whether the request fell back to TCP or failed.
// Run: dotnet run fallback.cs [-- only | swallowed | swallowed-only | h3]
//   (no argument)  curl --http3 against nothing on UDP
//   only           curl --http3-only --connect-timeout 2 against nothing on UDP
//   swallowed      curl --http3 against a TFTP listener on the same port number
//   swallowed-only curl --http3-only --connect-timeout 2 against it
//   h3             curl --http3 against a server started with --http3
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "";
bool shouldServeHttp3 = scenario == "h3";
bool shouldSwallowQuic = scenario.StartsWith("swallowed");
bool shouldInsistOnHttp3 = scenario.EndsWith("only");

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

var files = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" };

// surl-mcp: HTTPS with the certificate and key from setup; --http3 only for h3.
var httpsArguments = new List<string> { "--cert", "server.pem", "--key", "server.key" };
if (shouldServeHttp3)
{
    httpsArguments.Add("--http3");
}

JsonElement httpsServer;
string? tftpServerId = null;
if (shouldSwallowQuic)
{
    (JsonElement HttpsServer, string TftpServerId)? bothServers = await StartHttpsAndTftpOnOnePortNumberAsync();
    if (bothServers is null)
    {
        Console.Error.WriteLine("could not start both servers on one port number in 20 tries");
        return 2;
    }

    (httpsServer, tftpServerId) = bothServers.Value;
}
else
{
    CallToolResult started = await StartHttpsAsync(0);
    httpsServer = started.StructuredContent!.Value;
}

string url = httpsServer.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = CurlCommandLine() });
bool isToolError = ran.IsError == true;
string answerText = ran.Content.OfType<TextContentBlock>().Single().Text;
JsonElement answer = JsonDocument.Parse(answerText).RootElement;
JsonElement failure = answer.GetProperty("failure");
string failureText = failure.ValueKind == JsonValueKind.Null ? "null" : failure.GetProperty("text").GetString()!;

Console.WriteLine($"exitCode: {answer.GetProperty("exitCode")}");
Console.WriteLine($"http_version: {answer.GetProperty("standardOutput").GetProperty("content").GetString()}");
Console.WriteLine($"failure: {failureText}");
Console.WriteLine($"tool error: {(isToolError ? "yes" : "no")}");

if (tftpServerId is not null)
{
    await ReportWhatTheTftpListenerTookAsync(tftpServerId);
}

return isToolError ? 1 : 0;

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

ValueTask<CallToolResult> StartHttpsAsync(int port) =>
    surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { $"https://127.0.0.1:{port}" },
        ["arguments"] = httpsArguments,
        ["files"] = files,
    });

// With swallowed, a TFTP server takes the same port number on UDP: QUIC packets then reach a
// listener that does not speak QUIC. The number has to be free on both transports, and a system
// can hold a block of UDP ports that TCP still hands out (Windows does), where asking TCP for
// any free port (0) fails again and again. So the program draws the number itself, at random,
// until both servers start, and gives up loudly rather than carry on without the listener.
async Task<(JsonElement HttpsServer, string TftpServerId)?> StartHttpsAndTftpOnOnePortNumberAsync()
{
    for (int attempt = 1; attempt <= 20; attempt++)
    {
        int port = Random.Shared.Next(20000, 40000);
        CallToolResult httpsStarted = await StartHttpsAsync(port);
        if (httpsStarted.IsError == true)
        {
            continue;
        }

        JsonElement startedHttps = httpsStarted.StructuredContent!.Value;
        CallToolResult tftpStarted = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
        {
            ["listen_urls"] = new[] { $"tftp://127.0.0.1:{port}" },
            ["files"] = files,
        });
        if (tftpStarted.IsError == true)
        {
            string? httpsServerId = startedHttps.GetProperty("server_id").GetString();
            await surl.CallToolAsync("stop_server", new Dictionary<string, object?> { ["server_id"] = httpsServerId });
            continue;
        }

        string startedTftpId = tftpStarted.StructuredContent!.Value.GetProperty("server_id").GetString()!;
        return (startedHttps, startedTftpId);
    }

    return null;
}

// curl-mcp's curl tool: --http3 may fall back to TCP, --http3-only may not, and is bounded
// by --connect-timeout so a QUIC attempt nobody answers cannot hold the call.
List<string> CurlCommandLine()
{
    var commandLine = new List<string>
    {
        shouldInsistOnHttp3 ? "--http3-only" : "--http3",
        "--cacert",
        "server.pem",
    };
    if (shouldInsistOnHttp3)
    {
        commandLine.AddRange(["--connect-timeout", "2"]);
    }

    if (shouldServeHttp3)
    {
        commandLine.AddRange(["--happy-eyeballs-timeout-ms", "4000"]);
    }

    commandLine.AddRange(["-s", "-o", "hello.txt", "-w", "%{http_version}", url]);
    return commandLine;
}

// surl-mcp's list_servers: the TFTP server counts every QUIC packet it took as an exchange.
async Task ReportWhatTheTftpListenerTookAsync(string tftpId)
{
    CallToolResult listed = await surl.CallToolAsync("list_servers", new Dictionary<string, object?>());
    int exchangeCount = listed.StructuredContent!.Value
        .GetProperty("servers")
        .EnumerateArray()
        .Single(listedServer => listedServer.GetProperty("server_id").GetString() == tftpId)
        .GetProperty("exchange_count")
        .GetInt32();
    bool didTakeAnyPackets = exchangeCount > 0;
    Console.WriteLine($"QUIC packets the TFTP listener took as exchanges: {(didTakeAnyPackets ? "some" : "none")}");
}
