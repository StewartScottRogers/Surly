// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a CoAP server that holds one resource, changes it with curl-mcp's curl tool, and
// reads from surl-mcp what the server then holds.
// Run: dotnet run program.cs -- <case>
//   writable       replace, add to and delete the resource (the default)
//   no-uploads     replace it on a server without --allow-uploads
//   no-anonymous   replace it on a server without --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "writable";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

string[] serverArguments = scenario switch
{
    "no-uploads" => ["--allow-anonymous"],
    "no-anonymous" => ["--allow-uploads"],
    _ => ["--allow-anonymous", "--allow-uploads"],
};
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "coap://127.0.0.1:0" },
    ["arguments"] = serverArguments,
    ["files"] = new Dictionary<string, string> { ["thermostat.txt"] = "setpoint=68" },
});
JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string resourceUrl = server.GetProperty("bound_urls")[0].GetString()! + "thermostat.txt";

await ChangeAndPrintAsync("PUT", "-d", "setpoint=70");
if (scenario == "writable")
{
    await ChangeAndPrintAsync("POST", "-d", ";fan=on");
    await ChangeAndPrintAsync("DELETE");
}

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

// One change with curl: its exitCode, the CoAP response code that -i shows, and what the server then holds.
async Task ChangeAndPrintAsync(string method, params string[] payloadArguments)
{
    string[] curlArguments = ["-sS", "-i", "-X", method, .. payloadArguments, resourceUrl];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });

    // curl-mcp answers in text, as JSON, also when curl's exit is not 0.
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string output = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"{method}: exitCode {exitCode}, {output.Trim()}, holds {await ReadFromTheServerAsync()}");
}

// read_file reads the server's store, so no second CoAP request is needed to check the first.
async Task<string> ReadFromTheServerAsync()
{
    CallToolResult result = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/thermostat.txt",
    });
    return result.IsError == true
        ? "nothing"
        : result.StructuredContent!.Value.GetProperty("text").GetString()!;
}
