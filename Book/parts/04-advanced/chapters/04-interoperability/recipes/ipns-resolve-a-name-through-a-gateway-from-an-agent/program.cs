// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent serves two editions of an ipns name from surl-mcp gateways and fetches ipns:// addresses through them with curl-mcp.
// Run: dotnet run program.cs -- <case>
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "first";
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

string firstGatewayUrl = await StartGatewayAsync(surl, "first edition\n");
string secondGatewayUrl = await StartGatewayAsync(surl, "second edition\n");

string[] curlArguments = scenario switch
{
    "first" => ["-s", "-S", "--ipfs-gateway", firstGatewayUrl, "ipns://k51name/note.txt"],
    "second" => ["-s", "-S", "--ipfs-gateway", secondGatewayUrl, "ipns://k51name/note.txt"],
    "address" => ["-s", "-S", "-o", "gateway-body.txt", "-w", "%{url_effective}", "--ipfs-gateway", firstGatewayUrl, "ipns://k51name/note.txt"],
    "missing-with-f" => ["-s", "-S", "-f", "--ipfs-gateway", firstGatewayUrl, "ipns://k51other/note.txt"],
    "missing" => ["-s", "-S", "--ipfs-gateway", firstGatewayUrl, "ipns://k51other/note.txt"],
    "no-gateway" => ["-s", "-S", "ipns://k51name/note.txt"],
    _ => throw new ArgumentException(scenario),
};
CallToolResult fetched = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
JsonElement answer = JsonDocument.Parse(fetched.Content.OfType<TextContentBlock>().Single().Text).RootElement;
string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
string standardError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
Console.WriteLine($"exit: {answer.GetProperty("exitCode").GetInt32()}");
Console.WriteLine($"tool error: {(fetched.IsError is true ? "yes" : "no")}");
string shownOutput = standardOutput.Replace(firstGatewayUrl, "GATEWAY/").Replace("\n", "\n");
Console.WriteLine($"stdout: {shownOutput}");
string firstErrorLine = standardError.Split('\n')[0].Trim();
Console.WriteLine($"stderr: {firstErrorLine}");
return 0;

static async Task<string> StartGatewayAsync(McpClient surl, string noteContent)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["ipns/k51name/note.txt"] = noteContent },
    });
    return started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
}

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
