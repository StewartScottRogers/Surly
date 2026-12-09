// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent serves ipfs content from a surl-mcp gateway and fetches ipfs:// addresses through it with curl-mcp.
// Run: dotnet run program.cs -- <case>
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string>
    {
        ["ipfs/bafyexamplecontent"] = "hello from the gateway\n",
        ["ipfs/bafyexamplefolder/note.txt"] = "a file in a folder\n",
    },
});
string gatewayUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;

string[] curlArguments = scenario switch
{
    "fetch" => ["-s", "-S", "--ipfs-gateway", gatewayUrl, "ipfs://bafyexamplecontent"],
    "address" => ["-s", "-S", "-o", "gateway-body.txt", "-w", "%{url_effective}", "--ipfs-gateway", gatewayUrl, "ipfs://bafyexamplecontent"],
    "path" => ["-s", "-S", "--ipfs-gateway", gatewayUrl, "ipfs://bafyexamplefolder/note.txt"],
    "missing-with-f" => ["-s", "-S", "-f", "--ipfs-gateway", gatewayUrl, "ipfs://bafymissing"],
    "missing" => ["-s", "-S", "--ipfs-gateway", gatewayUrl, "ipfs://bafymissing"],
    "no-gateway" => ["-s", "-S", "ipfs://bafyexamplecontent"],
    _ => throw new ArgumentException(scenario),
};
CallToolResult fetched = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
JsonElement answer = JsonDocument.Parse(fetched.Content.OfType<TextContentBlock>().Single().Text).RootElement;
string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
string standardError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
Console.WriteLine($"exit: {answer.GetProperty("exitCode").GetInt32()}");
Console.WriteLine($"tool error: {(fetched.IsError is true ? "yes" : "no")}");
string shownOutput = standardOutput.Replace(gatewayUrl, "GATEWAY/").Replace("\n", "\\n");
Console.WriteLine($"stdout: {shownOutput}");
string firstErrorLine = standardError.Split('\n')[0].Trim();
Console.WriteLine($"stderr: {firstErrorLine}");
return 0;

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
