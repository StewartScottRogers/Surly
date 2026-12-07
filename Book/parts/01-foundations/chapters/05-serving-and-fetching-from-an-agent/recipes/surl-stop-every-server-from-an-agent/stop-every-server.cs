// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent cleans up after itself: it lists every server its surl-mcp host runs, stops each one, and
// confirms each port is free by binding a new server to the very same URL.
// Run: dotnet run stop-every-server.cs -- <case>
//   stop  start two servers (one with two listeners), stop them all, rebind every URL (the default)
//   busy  try to bind a server's URL while that server still runs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "stop";

// The host is confined to this folder: SURL_MCP_ROOT names it.
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", Directory.GetCurrentDirectory());

// The agent's work so far: two servers, the second with two listeners, all on free ports.
await StartServerAsync(surl, ["http://127.0.0.1:0"]);
await StartServerAsync(surl, ["http://127.0.0.1:0", "http://127.0.0.1:0"]);

// 1. What is running: every server this host started, with every URL it listens on.
JsonElement[] runningServers = await ListServersAsync(surl);
string[] boundUrls = runningServers
    .SelectMany(server => ReadBoundUrls(server))
    .ToArray();
foreach (JsonElement server in runningServers)
{
    Console.WriteLine($"running: {server.GetProperty("server_id")} on {string.Join(" ", server.GetProperty("bound_urls").EnumerateArray())}");
}

if (scenario == "busy")
{
    await TryToBindWhileRunningAsync(surl, boundUrls[0]);
    return 1;
}

// 2. Stop each one; each answers the exit code a surl process would have exited with.
foreach (JsonElement server in runningServers)
{
    JsonElement stopped = await StopServerAsync(surl, server.GetProperty("server_id").GetString());
    Console.WriteLine($"stopped {stopped.GetProperty("server_id")}: exit_code {stopped.GetProperty("exit_code")} ({stopped.GetProperty("exit_code_name")})");
}

// 3. Confirm: nothing is listed, and every URL a stopped server held can be bound again.
JsonElement[] leftRunning = await ListServersAsync(surl);
Console.WriteLine($"left running: {leftRunning.Length}");
int freeUrlCount = 0;
foreach (string boundUrl in boundUrls)
{
    if (await CanBindAgainAsync(surl, boundUrl))
    {
        freeUrlCount++;
    }
}

Console.WriteLine($"ports free: {freeUrlCount} of {boundUrls.Length}");
bool isEveryUrlFree = freeUrlCount == boundUrls.Length;
return isEveryUrlFree ? 0 : 1;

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

static async Task<CallToolResult> StartServerAsync(McpClient surl, string[] listenUrls)
{
    var startArguments = new Dictionary<string, object?> { ["listen_urls"] = listenUrls };
    return await surl.CallToolAsync("start_server", startArguments);
}

static async Task<JsonElement> StopServerAsync(McpClient surl, string? serverId)
{
    var stopArguments = new Dictionary<string, object?> { ["server_id"] = serverId };
    CallToolResult stopped = await surl.CallToolAsync("stop_server", stopArguments);
    return stopped.StructuredContent!.Value;
}

static async Task<JsonElement[]> ListServersAsync(McpClient surl)
{
    CallToolResult listed = await surl.CallToolAsync("list_servers", new Dictionary<string, object?>());
    return listed.StructuredContent!.Value
        .GetProperty("servers")
        .EnumerateArray()
        .Select(server => server.Clone())
        .ToArray();
}

static IEnumerable<string> ReadBoundUrls(JsonElement server)
{
    return server
        .GetProperty("bound_urls")
        .EnumerateArray()
        .Select(boundUrl => boundUrl.GetString()!);
}

// While a server runs, its URL is taken.
static async Task TryToBindWhileRunningAsync(McpClient surl, string boundUrl)
{
    CallToolResult taken = await StartServerAsync(surl, [boundUrl]);
    JsonElement refused = taken.StructuredContent!.Value;
    string toolError = taken.IsError == true ? "yes" : "no";
    Console.WriteLine($"bind {boundUrl} while it runs: exit_code {refused.GetProperty("exit_code")} ({refused.GetProperty("exit_code_name")}), tool error: {toolError}");
}

// A URL is free when a new server can bind it; that server is stopped again at once.
static async Task<bool> CanBindAgainAsync(McpClient surl, string boundUrl)
{
    CallToolResult again = await StartServerAsync(surl, [boundUrl]);
    if (again.IsError == true)
    {
        return false;
    }

    await StopServerAsync(surl, again.StructuredContent!.Value.GetProperty("server_id").GetString());
    return true;
}
