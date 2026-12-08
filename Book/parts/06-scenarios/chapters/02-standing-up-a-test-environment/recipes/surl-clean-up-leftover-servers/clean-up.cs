// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent's earlier work left servers running on surl-mcp; the agent lists them, stops each one
// and checks that none is left.
// Run: dotnet run clean-up.cs -- <case>
//   clean       list the leftovers, stop each one, list again (the default)
//   fetch       clean up, then fetch from a URL a leftover served
//   stop-again  clean up, then stop one of the same IDs again
//   other-host  ask a second surl-mcp host for its servers while the first still runs three
//   host-exit   start a server on a second host, end that host, then fetch from the server
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "clean";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The earlier work: three servers the agent started and never stopped.
for (int serverNumber = 0; serverNumber < 3; serverNumber++)
{
    await StartHttpServerAsync(surl);
}

if (scenario == "other-host")
{
    await CompareWithASecondHostAsync();
    return 0;
}

if (scenario == "host-exit")
{
    string urlOfEndedHost = await StartAServerOnAHostThatEndsAsync();
    return await FetchAsync(urlOfEndedHost);
}

// The clean-up: list what is running, stop each one, and list again.
JsonElement[] leftovers = await ListServersAsync(surl);
foreach (JsonElement leftover in leftovers)
{
    Console.WriteLine($"running: {leftover.GetProperty("server_id")} on {leftover.GetProperty("bound_urls")[0]}");
}

foreach (JsonElement leftover in leftovers)
{
    CallToolResult stopped = await StopServerAsync(leftover);
    JsonElement exit = stopped.StructuredContent!.Value;
    Console.WriteLine($"stopped {exit.GetProperty("server_id")}: exit_code {exit.GetProperty("exit_code")} ({exit.GetProperty("exit_code_name")})");
}

JsonElement[] stillRunning = await ListServersAsync(surl);
Console.WriteLine($"left running: {stillRunning.Length}");

return scenario switch
{
    "fetch" => await FetchAsync(leftovers[0].GetProperty("bound_urls")[0].GetString()!),
    "stop-again" => await StopAgainAsync(leftovers[0]),
    _ => 0,
};

async Task CompareWithASecondHostAsync()
{
    await using McpClient secondHost = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
    JsonElement[] firstHostServers = await ListServersAsync(surl);
    JsonElement[] secondHostServers = await ListServersAsync(secondHost);
    Console.WriteLine($"first host runs {firstHostServers.Length}; a second host runs {secondHostServers.Length}");
}

// The second host ends before this returns, so the URL names a server whose host is gone.
async Task<string> StartAServerOnAHostThatEndsAsync()
{
    await using McpClient secondHost = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
    CallToolResult started = await StartHttpServerAsync(secondHost);
    string url = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
    Console.WriteLine($"second host started a server on {url}, then ended");
    return url;
}

async Task<int> StopAgainAsync(JsonElement alreadyStopped)
{
    CallToolResult again = await StopServerAsync(alreadyStopped);
    bool isToolError = again.IsError == true;
    Console.WriteLine(again.Content.OfType<TextContentBlock>().Single().Text);
    Console.WriteLine($"tool error: {(isToolError ? "yes" : "no")}");
    return isToolError ? 1 : 0;
}

static async Task<CallToolResult> StartHttpServerAsync(McpClient host)
{
    return await host.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    });
}

async Task<CallToolResult> StopServerAsync(JsonElement server)
{
    return await surl.CallToolAsync("stop_server", new Dictionary<string, object?>
    {
        ["server_id"] = server.GetProperty("server_id").GetString(),
    });
}

// Every server a surl-mcp host started and still runs.
static async Task<JsonElement[]> ListServersAsync(McpClient host)
{
    CallToolResult listed = await host.CallToolAsync("list_servers", new Dictionary<string, object?>());
    return listed.StructuredContent!.Value
        .GetProperty("servers")
        .EnumerateArray()
        .Select(server => server.Clone())
        .ToArray();
}

// A fetch with curl-mcp's transfer; it answers in text, as JSON.
async Task<int> FetchAsync(string url)
{
    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = url });
    JsonElement answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;
    JsonElement failure = answer.GetProperty("failure");
    if (failure.ValueKind == JsonValueKind.Null)
    {
        Console.WriteLine($"statusCode: {answer.GetProperty("statusCode")}");
    }
    else
    {
        Console.WriteLine($"statusCode: null, failure: {failure.GetProperty("kind")}, exitCode {failure.GetProperty("exitCode")}");
    }

    return result.IsError == true ? 1 : 0;
}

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
