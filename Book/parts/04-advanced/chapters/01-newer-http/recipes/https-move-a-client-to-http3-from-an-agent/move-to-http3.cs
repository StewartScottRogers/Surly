// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent makes two requests through curl-mcp's curl tool with one alt-svc file, against a
// surl-mcp server with --http3, and asks the server which transport each came over.
// Run: dotnet run move-to-http3.cs [-- none | http1.1]
//   (no argument) the second request adds --http3
//   none          the second request has no version option
//   http1.1       the second request adds --http1.1
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: HTTPS with the certificate and key from setup, and HTTP/3 beside it.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0" },
    ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key", "--http3" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string url = startedServer.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

// First request: nothing known yet, so TCP; curl writes the answer's Alt-Svc to alt-svc.txt.
File.Delete("alt-svc.txt");
await FetchAndReportAsync("first", []);
PrintSavedAltSvcEntry();

// Second request: curl reads the entry before it connects. --happy-eyeballs-timeout-ms holds TCP
// back 4 s while QUIC finishes its handshake.
await FetchAndReportAsync("second", SecondRequestVersionOptions());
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

string[] SecondRequestVersionOptions() => scenario switch
{
    "none" => [],
    "http1.1" => ["--http1.1"],
    _ => ["--http3"],
};

void PrintSavedAltSvcEntry()
{
    string savedEntry = File.ReadLines("alt-svc.txt").Single(line => !line.StartsWith('#'));
    string[] fields = savedEntry.Split(' ');
    string sourceAlpn = fields[0];
    string sourceHost = fields[1];
    string sourcePort = fields[2];
    string destinationAlpn = fields[3];
    string destinationHost = fields[4];
    string destinationPort = fields[5];
    string whichPort = sourcePort == destinationPort ? "the same port" : "another port";
    Console.WriteLine($"saved: {sourceAlpn} {sourceHost} to {destinationAlpn} {destinationHost} on {whichPort}");
}

async Task FetchAndReportAsync(string whichRequest, string[] versionOptions)
{
    string[] commandLine =
    [
        .. versionOptions,
        "--alt-svc", "alt-svc.txt", "--happy-eyeballs-timeout-ms", "4000", "--cacert", "server.pem",
        "-s", "-o", "hello.txt", "-w", "HTTP/%{http_version}, Alt-Svc [%header{alt-svc}]", url,
    ];
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    string answerText = ran.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    string writtenOut = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"{whichRequest}: exit {answer.GetProperty("exitCode")}, {writtenOut}");

    bool didAnswerOverHttp3 = writtenOut.StartsWith("HTTP/3");
    bool didServerSeeQuic = await DidServerSeeQuicAsync(didAnswerOverHttp3);
    Console.WriteLine($"{whichRequest}: the server saw {(didServerSeeQuic ? "QUIC" : "TCP")}");
}

// surl-mcp's get_exchanges: a QUIC exchange records bytes per stream, with a stream_id; TCP has none.
// The record can trail curl's answer by a moment, so after an HTTP/3 answer ask again until it is
// there, for at most 10 s.
async Task<bool> DidServerSeeQuicAsync(bool didAnswerOverHttp3)
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (true)
    {
        bool isNewestExchangeQuic = await IsNewestExchangeQuicAsync();
        bool shouldStopLooking = isNewestExchangeQuic || !didAnswerOverHttp3 || DateTime.UtcNow >= deadline;
        if (shouldStopLooking)
        {
            return isNewestExchangeQuic;
        }

        await Task.Delay(100);
    }
}

async Task<bool> IsNewestExchangeQuicAsync()
{
    CallToolResult exchanges = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    JsonElement newestExchange = exchanges.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .Last();
    return newestExchange
        .GetProperty("chunks")
        .EnumerateArray()
        .Any(chunk => chunk.TryGetProperty("stream_id", out _));
}
