// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a server on port 0 with surl-mcp and builds its URLs from the bound_urls it answers.
// Run: dotnet run bound-urls.cs -- <case>
//   fetch         two listen URLs on port 0; fetch hello.txt from each bound URL (the default)
//   list-servers  ask list_servers for the bound URLs again, as an agent that lost the answer would
//   path          a listen URL with a path, which surl refuses
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: a server on two free ports, one file in memory. It answers in structured content.
string[] listenUrls = scenario == "path"
    ? ["http://127.0.0.1:0/hello.txt"]
    : ["http://127.0.0.1:0", "http://localhost:0"];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = listenUrls,
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement server = started.StructuredContent!.Value;

bool wasRefused = started.IsError == true;
if (wasRefused)
{
    PrintRefusal(started, server);
    return 1;
}

Console.WriteLine($"listen_urls: {string.Join(" ", server.GetProperty("listen_urls").EnumerateArray())}");
Console.WriteLine($"bound_urls:  {string.Join(" ", server.GetProperty("bound_urls").EnumerateArray())}");

if (scenario == "list-servers")
{
    await PrintServerFoundAgainAsync(surl, server);
    return 0;
}

// curl-mcp: one request to each bound URL. It answers in text, as JSON.
foreach (JsonElement boundUrl in server.GetProperty("bound_urls").EnumerateArray())
{
    await FetchFileAsync(curl, $"{boundUrl}hello.txt");
}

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

// Refused as surl refuses it: surl's exit code and message, and no server to read URLs from.
static void PrintRefusal(CallToolResult started, JsonElement refusal)
{
    Console.WriteLine($"exit_code: {refusal.GetProperty("exit_code")} ({refusal.GetProperty("exit_code_name")})");
    Console.WriteLine(started.Content.OfType<TextContentBlock>().Single().Text);
    Console.WriteLine("tool error: yes");
}

// The same server, found again by its ID.
static async Task PrintServerFoundAgainAsync(McpClient surl, JsonElement server)
{
    string serverId = server.GetProperty("server_id").GetString()!;
    CallToolResult listed = await surl.CallToolAsync("list_servers", new Dictionary<string, object?>());
    JsonElement entry = listed.StructuredContent!.Value
        .GetProperty("servers")
        .EnumerateArray()
        .Single(listedServer => listedServer.GetProperty("server_id").GetString() == serverId);
    Console.WriteLine($"list_servers: {string.Join(" ", entry.GetProperty("bound_urls").EnumerateArray())}");
}

static async Task FetchFileAsync(McpClient curl, string fileUrl)
{
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = fileUrl });
    string answerText = fetched.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    string body = answer.GetProperty("body").GetProperty("content").GetString()!.TrimEnd();
    Console.WriteLine($"{fileUrl}: {answer.GetProperty("statusCode")} {body}");
}
