// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a server with surl-mcp, finds it with list_servers, stops it with stop_server,
// and checks what is left.
// Run: dotnet run stop-server.cs -- <case>
//   stop        list the running server, then stop it (the default)
//   fetch       stop it, then fetch from its URL with curl-mcp's transfer
//   stop-again  stop it, then stop the same ID again
//   exchanges   stop it, then ask for its exchanges
//   restart     stop it, then start a new server on the same URL and fetch from it
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "stop";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// Start a server on a free port with one file in memory, and keep its ID and URL.
CallToolResult started = await StartServerAsync(surl, "http://127.0.0.1:0", "hello from surl\n");
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
Console.WriteLine($"started {serverId} on {serverUrl}");

if (scenario == "stop")
{
    await ListServersAsync(surl);
}

await StopServerAsync(surl, serverId);

CallToolResult? lastResult = scenario switch
{
    "fetch" => await FetchFromStoppedServerAsync(curl, serverUrl),
    "stop-again" => await StopTheSameIdAgainAsync(surl, serverId),
    "exchanges" => await AskForExchangesAsync(surl, serverId),
    "restart" => await RestartOnTheSameUrlAsync(surl, curl, serverId, serverUrl),
    _ => null,
};

bool wasToolError = lastResult is { IsError: true };
return wasToolError ? 1 : 0;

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

static async Task<CallToolResult> StartServerAsync(McpClient surl, string listenUrl, string helloText)
{
    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { listenUrl },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = helloText },
    });
}

// Nothing listens there now. curl-mcp answers in text, as JSON.
static async Task<CallToolResult> FetchFromStoppedServerAsync(McpClient curl, string serverUrl)
{
    CallToolResult result = await FetchHelloAsync(curl, serverUrl);
    JsonElement answer = ReadJsonAnswer(result);
    JsonElement failure = answer.GetProperty("failure");
    string statusCode = answer.GetProperty("statusCode").GetRawText();
    Console.WriteLine($"statusCode: {statusCode}, failure: {failure.GetProperty("kind")}, exitCode {failure.GetProperty("exitCode")}");
    return result;
}

static async Task<CallToolResult> StopTheSameIdAgainAsync(McpClient surl, string serverId)
{
    var stopArguments = new Dictionary<string, object?> { ["server_id"] = serverId };
    CallToolResult result = await surl.CallToolAsync("stop_server", stopArguments);
    Console.WriteLine(ReadText(result));
    return result;
}

static async Task<CallToolResult> AskForExchangesAsync(McpClient surl, string serverId)
{
    var exchangeArguments = new Dictionary<string, object?> { ["server_id"] = serverId };
    CallToolResult result = await surl.CallToolAsync("get_exchanges", exchangeArguments);
    Console.WriteLine(ReadText(result));
    return result;
}

static async Task<CallToolResult> RestartOnTheSameUrlAsync(McpClient surl, McpClient curl, string oldServerId, string serverUrl)
{
    CallToolResult restarted = await StartServerAsync(surl, serverUrl, "hello again\n");
    JsonElement restartedServer = restarted.StructuredContent!.Value;
    string newServerId = restartedServer.GetProperty("server_id").GetString()!;
    string idDescription = newServerId == oldServerId ? "the same ID" : "a new ID";
    Console.WriteLine($"started {idDescription} on {restartedServer.GetProperty("bound_urls")[0]}");

    CallToolResult result = await FetchHelloAsync(curl, serverUrl);
    JsonElement fetched = ReadJsonAnswer(result);
    Console.Write($"fetched: {fetched.GetProperty("body").GetProperty("content")}");

    // The server's count can trail the transfer by a moment: ask until it holds the one exchange, for up to 10 s.
    Stopwatch waited = Stopwatch.StartNew();
    while (await CountExchangesAsync(surl, newServerId) < 1 && waited.Elapsed.TotalSeconds < 10)
    {
        await Task.Delay(100);
    }

    await ListServersAsync(surl);
    await StopServerAsync(surl, newServerId);
    return result;
}

static async Task<CallToolResult> FetchHelloAsync(McpClient curl, string serverUrl)
{
    var transferArguments = new Dictionary<string, object?> { ["url"] = serverUrl + "hello.txt" };
    return await curl.CallToolAsync("transfer", transferArguments);
}

// Every server this host started that is still running.
static async Task ListServersAsync(McpClient surl)
{
    foreach (JsonElement server in await ReadRunningServersAsync(surl))
    {
        Console.WriteLine($"running: {server.GetProperty("server_id")} on {server.GetProperty("bound_urls")[0]}, exchange_count {server.GetProperty("exchange_count")}");
    }
}

// Stop a server and print the exit code surl would have exited with.
static async Task StopServerAsync(McpClient surl, string serverId)
{
    var stopArguments = new Dictionary<string, object?> { ["server_id"] = serverId };
    CallToolResult stopped = await surl.CallToolAsync("stop_server", stopArguments);
    JsonElement exit = stopped.StructuredContent!.Value;
    Console.WriteLine($"stopped {exit.GetProperty("server_id")}: exit_code {exit.GetProperty("exit_code")} ({exit.GetProperty("exit_code_name")})");
}

// The exchange_count list_servers gives for one server.
static async Task<int> CountExchangesAsync(McpClient surl, string serverId)
{
    IEnumerable<JsonElement> runningServers = await ReadRunningServersAsync(surl);
    JsonElement server = runningServers.Single(candidate => candidate.GetProperty("server_id").GetString() == serverId);
    return server.GetProperty("exchange_count").GetInt32();
}

static async Task<IEnumerable<JsonElement>> ReadRunningServersAsync(McpClient surl)
{
    CallToolResult listed = await surl.CallToolAsync("list_servers", new Dictionary<string, object?>());
    return listed.StructuredContent!.Value.GetProperty("servers").EnumerateArray();
}

static string ReadText(CallToolResult result)
{
    return result.Content.OfType<TextContentBlock>().Single().Text;
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    return JsonDocument.Parse(ReadText(result)).RootElement;
}
