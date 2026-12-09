// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent serves a Gopher menu over TLS with surl-mcp and fetches it with curl-mcp's transfer tool.
// Run: dotnet run program.cs -- <mode>
//   trusted      caFile names server.pem, the one certificate to trust
//   untrusted    no caFile, so the certificate signed by its own key is refused
//   wrong-name   trusts server.pem but reaches the server as localhost
//   skip         insecure: the certificate is not checked
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args[0];

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. It holds
// server.pem and server.key, which openssl wrote.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: a gophers:// server on a free port, with the certificate and key as options in
// arguments, and a menu for the empty selector. files puts hello.txt in the server in memory.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "gophers://127.0.0.1:0" },
    ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key", "--list-directories" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
Uri bound = new(started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!);

// curl-mcp's transfer tool: caFile is curl --cacert, insecure is curl -k.
string host = mode == "wrong-name" ? "localhost" : "127.0.0.1";
var request = new Dictionary<string, object?> { ["url"] = $"gophers://{host}:{bound.Port}/" };
if (mode is "trusted" or "wrong-name")
{
    request["caFile"] = "server.pem";
}
if (mode == "skip")
{
    request["insecure"] = true;
}

CallToolResult transferred = await curl.CallToolAsync("transfer", request);
string text = TextOf(transferred);
if (transferred.IsError == true)
{
    Console.WriteLine("refused");
    Console.WriteLine(text);
    return 1;
}

JsonElement answer = JsonDocument.Parse(text).RootElement;
string menu = answer.GetProperty("body").GetProperty("content").GetString()!;
// The menu line carries the port, which changes on every run: print the menu without it.
Console.Write(menu.Replace($"\t{bound.Port}", "\tPORT"));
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

static string TextOf(CallToolResult result) =>
    result.Content.OfType<TextContentBlock>().Single().Text;
