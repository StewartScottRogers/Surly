// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests a client that mirrors a WebDAV collection: it starts a surl-mcp server with
// --webdav, runs the client, here curl through curl-mcp, and changes the collection between runs.
// Run: dotnet run serve-collection.cs -- <scenario>
//   changed   mirror the collection, change one file on the server, mirror it again
//   list      list the collection's top level
//   login     list a collection that has an account, without and with its login
//   off       list a server started without --webdav
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

string[] serverArguments = scenario switch
{
    "login" => ["--webdav", "--user", "alice:s3cret"],
    "off" => ["--allow-anonymous"],
    _ => ["--webdav"],
};
(string serverId, string serverUrl) = await StartServerAsync(serverArguments);

switch (scenario)
{
    case "changed":
        await RunCurlAsync("--webdav-sync", "mirror", serverUrl);
        await PutFileAsync("/notes.txt", "Buy milk and eggs.\n");
        await RunCurlAsync("--webdav-sync", "mirror", serverUrl);
        Console.Write($"mirror/notes.txt: {File.ReadAllText("mirror/notes.txt")}");
        break;
    case "list" or "off":
        await RunCurlAsync("--webdav-list", serverUrl);
        break;
    case "login":
        await RunCurlAsync("--webdav-list", serverUrl);
        await RunCurlAsync("--digest", "-u", "alice:s3cret", "--webdav-list", serverUrl);
        break;
    default:
        throw new ArgumentException($"no such scenario: {scenario}");
}

return 0;

async Task<(string Id, string Url)> StartServerAsync(string[] surlArguments)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = surlArguments,
        ["files"] = new Dictionary<string, string>
        {
            ["notes.txt"] = "Buy milk.\n",
            ["photos/rome.txt"] = "Rome, day one.\n",
        },
    });
    JsonElement server = started.StructuredContent!.Value;
    return (server.GetProperty("server_id").GetString()!, server.GetProperty("bound_urls")[0].GetString()!);
}

async Task PutFileAsync(string path, string text)
{
    CallToolResult put = await surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = path,
        ["text"] = text,
    });
    Console.WriteLine($"put_file {path}: tool error: {(put.IsError == true ? "yes" : "no")}");
}

// Prints curl's exit code, then its output, or its message when it failed.
async Task RunCurlAsync(params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments.Prepend("-sS").ToArray(),
    });
    JsonElement answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;
    Console.WriteLine($"curl: exitCode {answer.GetProperty("exitCode")}");

    string stream = result.IsError == true ? "standardError" : "standardOutput";
    string text = answer.GetProperty(stream).GetProperty("content").GetString()!;
    // curl writes a local path with the platform's separator; the agent prints / everywhere.
    Console.Write(text.Replace('\\', '/').Replace("\r\n", "\n"));
}

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
static async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = Directory.GetCurrentDirectory() },
    });
    return await McpClient.CreateAsync(transport);
}
