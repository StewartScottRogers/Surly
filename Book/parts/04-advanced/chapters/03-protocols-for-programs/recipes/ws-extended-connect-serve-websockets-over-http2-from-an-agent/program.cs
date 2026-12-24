// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts an echo server that takes WebSockets over HTTP/1.1, HTTP/2 and HTTP/3, opens one
// each way with curl-mcp's curl tool, and reads from surl-mcp's events which version each came in on.
// Run: dotnet run program.cs -- <case>
//   both      a server started with --ws-extended-connect h2 and h3 (the default)
//   h2-only   the same server with h2 alone
//   neither   the same server without the option
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "both";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// --ws-echo sends every message back; --http3 gives the https listener HTTP/3.
var serverArguments = new List<string> { "--ws-echo", "--self-signed", "--http3" };
string[] versionsTheServerTakes = scenario switch
{
    "h2-only" => ["h2"],
    "neither" => [],
    _ => ["h2", "h3"],
};
foreach (string version in versionsTheServerTakes)
{
    serverArguments.AddRange(["--ws-extended-connect", version]);
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "wss://127.0.0.1:0", "https://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
JsonElement boundUrls = server.GetProperty("bound_urls");
string webSocketUrl = boundUrls[0].GetString()!;

// A WebSocket over HTTP/3 goes to the https listener's port, but the client still writes wss://.
string http3Url = boundUrls[1].GetString()!.Replace("https://", "wss://");

await OpenAndPrintAsync("h2", ["-d", "hello over h2", "--ws-extended-connect", "h2", webSocketUrl]);
await OpenAndPrintAsync("h3", ["-d", "hello over h3", "--ws-extended-connect", "h3", http3Url]);
await OpenAndPrintAsync("upgrade", [webSocketUrl]);
await PrintWhatTheServerOpenedAsync();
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

// One curl call. The echo server never closes, so -m ends a WebSocket that opened, exitCode 28.
async Task OpenAndPrintAsync(string label, string[] webSocketArguments)
{
    string[] curlArguments = ["-sS", "-k", "-m", "8", .. webSocketArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string cameBack = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"{label}: exitCode {exitCode}, came back: \"{cameBack}\"");
}

// surl-mcp keeps a web_socket_opened event for each WebSocket, with the HTTP version it came in on.
async Task PrintWhatTheServerOpenedAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "web_socket_opened" },
    });
    IEnumerable<string?> versions = result.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .Select(opened => opened.GetProperty("http_version").GetString());
    Console.WriteLine($"opened over HTTP/{string.Join(", HTTP/", versions)}");
}
