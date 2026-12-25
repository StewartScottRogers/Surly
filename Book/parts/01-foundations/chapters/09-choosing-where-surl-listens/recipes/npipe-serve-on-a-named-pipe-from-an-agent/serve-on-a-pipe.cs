// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts surl-mcp's server on a Windows named pipe, fetches through the pipe with curl-mcp,
// and asks the server who called.
// Run: dotnet run serve-on-a-pipe.cs -- <case>
//   fetch        fetch through the pipe the server chose (the default)
//   not-listed   the same fetch, with curl-mcp started without CURL_MCP_SOCKETS
//   no-port      fetch the listen URL with the transfer tool, which knows nothing of pipes
//   name-taken   start a second server on the first one's pipe
#:package ModelContextProtocol.Core@2.4.0

using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";

// curl-mcp opens no pipe that CURL_MCP_SOCKETS does not list. The server's name is not known yet,
// so the list has the start they all share.
string workingFolder = Directory.GetCurrentDirectory();
var surlEnvironment = new Dictionary<string, string?> { ["SURL_MCP_ROOT"] = workingFolder };
var curlEnvironment = new Dictionary<string, string?> { ["CURL_MCP_ROOT"] = workingFolder };
if (scenario is not "not-listed")
{
    curlEnvironment["CURL_MCP_SOCKETS"] = @"\\.\pipe\surl-*";
}

await using McpClient surl = await StartHostAsync("surl-mcp", surlEnvironment);
await using McpClient curl = await StartHostAsync("curl-mcp", curlEnvironment);

CallToolResult started = await StartOnPipeAsync(surl, "*");
if (started.IsError == true)
{
    Console.WriteLine($"not started: {TextOf(started)}");
    return 1;
}

JsonElement server = started.StructuredContent!.Value;
string pipePath = server.GetProperty("named_pipe").GetString()!;
string fileUrl = server.GetProperty("bound_urls")[0].GetString() + "hello.txt";

if (scenario is "name-taken")
{
    CallToolResult second = await StartOnPipeAsync(surl, pipePath);
    Console.WriteLine($"second server not started: {TextOf(second).Replace(pipePath, "<pipe>")}");
    return second.IsError == true ? 1 : 0;
}

CallToolResult fetched = scenario is "no-port"
    ? await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = fileUrl })
    : await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = new[] { "-sS", "--npipe", pipePath, fileUrl } });
PrintAnswer(fetched, pipePath);
await PrintCallersAsync(surl, server.GetProperty("server_id").GetString()!, pipePath);
return fetched.IsError == true ? 1 : 0;

static async Task<McpClient> StartHostAsync(string command, Dictionary<string, string?> environment)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = environment,
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

// The listen URL opens no port; a free one keeps the no-port case from meeting another program's server.
static async Task<CallToolResult> StartOnPipeAsync(McpClient surl, string pipeName)
{
    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { $"http://localhost:{FreePort()}/" },
        ["arguments"] = new[] { "--named-pipe", pipeName },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello over a pipe\n" },
    });
}

static int FreePort()
{
    using var probe = new TcpListener(IPAddress.Loopback, 0);
    probe.Start();
    return ((IPEndPoint)probe.LocalEndpoint).Port;
}

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().First().Text;

static void PrintAnswer(CallToolResult result, string pipePath)
{
    JsonElement answer = JsonDocument.Parse(TextOf(result)).RootElement;
    JsonElement failure = answer.GetProperty("failure");
    if (failure.ValueKind is not JsonValueKind.Null)
    {
        Console.WriteLine($"failure: {failure.GetProperty("kind")}");
        Console.WriteLine(failure.GetProperty("text").GetString()!.Replace(pipePath, "<pipe>").TrimEnd());
        return;
    }

    Console.Write(answer.GetProperty("standardOutput").GetProperty("content").GetString());
}

static async Task PrintCallersAsync(McpClient surl, string serverId, string pipePath)
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    List<string> callers = recorded.StructuredContent!.Value.GetProperty("exchanges")
        .EnumerateArray()
        .Select(exchange => exchange.GetProperty("client").GetString()!)
        .ToList();
    string pipeName = pipePath[@"\\.\pipe\".Length..];
    string callerList = callers.Count == 0 ? "no one" : string.Join(", ", callers);
    Console.WriteLine($"the server was called by {callerList}".Replace(pipeName, "<name>"));
}
