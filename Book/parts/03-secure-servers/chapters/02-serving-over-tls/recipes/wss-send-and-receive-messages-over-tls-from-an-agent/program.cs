// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent sends one message over wss:// with curl-mcp's curl tool to a server surl-mcp started.
// Run: dotnet run program.cs -- <mode>
//   trusted    --cacert names server.pem, the one certificate to trust
//   untrusted  no --cacert, so the certificate signed by its own key is refused
//   insecure   -k: the certificate is not checked
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args[0];

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. It holds
// message.txt, server.pem and server.key.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: a wss:// server on a free port that echoes every message back.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "wss://127.0.0.1:0" },
    ["arguments"] = new[] { "--ws-echo", "--cert", "server.pem", "--key", "server.key" },
});
string serverUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;

// curl-mcp: curl with -T sends message.txt as one message. -m 2 ends the wait for more.
var curlArguments = new List<string> { "-s", "-m", "2" };
if (mode == "trusted")
{
    curlArguments.AddRange(["--cacert", "server.pem"]);
}
if (mode == "insecure")
{
    curlArguments.Add("-k");
}
curlArguments.AddRange(["-T", "message.txt", serverUrl]);

CallToolResult sent = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
JsonElement answer = JsonDocument.Parse(sent.Content.OfType<TextContentBlock>().Single().Text).RootElement;
Console.WriteLine($"exitCode {answer.GetProperty("exitCode")}");
Console.Write(answer.GetProperty("standardOutput").GetProperty("content").GetString());
return mode == "untrusted" ? 1 : 0;

static async Task<McpClient> StartHostAsync(string command, string rootVariable, string rootFolder)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}
