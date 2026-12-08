// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent rotates the account a client uses to log in to a surl-mcp proxy: it adds the new proxy
// account beside the old, moves the client, and removes the old one, proving its login is refused.
// Run: dotnet run rotate-proxy.cs [-- rotate|last|not-an-origin-account]
//   rotate                 the whole rotation (the default)
//   last                   remove_proxy_account of the only proxy account
//   not-an-origin-account  add_account (an origin account) instead of add_proxy_account
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args.Length > 0 ? args[0] : "rotate";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One surl: an origin serving a file, and a proxy beside it with one proxy account.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--proxy", "http://127.0.0.1:0", "-U", "app-v1:old-secret" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string serverId = startedServer.GetProperty("server_id").GetString()!;
string originFileUrl = boundUrls[0].GetString()! + "hello.txt";
string proxyUrl = boundUrls[1].GetString()!;

switch (mode)
{
    case "last":
        await RemoveTheOnlyProxyAccountAsync();
        return 0;
    case "not-an-origin-account":
        await AddAnOriginAccountInsteadAsync();
        return 0;
}

// 1. The new password goes on a second proxy account, beside the old one.
Console.WriteLine($"add_proxy_account app-v2: {await CallAccountToolAsync("add_proxy_account", "app-v2", "new-secret")}");
Console.WriteLine($"app-v1: {await FetchThroughTheProxyAsync("app-v1:old-secret")}");
Console.WriteLine($"app-v2: {await FetchThroughTheProxyAsync("app-v2:new-secret")}");

// 2. The client has moved; the old account goes.
Console.WriteLine($"remove_proxy_account app-v1: {await CallAccountToolAsync("remove_proxy_account", "app-v1")}");
Console.WriteLine($"app-v1: {await FetchThroughTheProxyAsync("app-v1:old-secret")}");
Console.WriteLine($"app-v2: {await FetchThroughTheProxyAsync("app-v2:new-secret")}");

// 3. What the proxy judged for the old account, in order.
await PrintOldAccountLoginsAsync();
return 0;

async Task RemoveTheOnlyProxyAccountAsync()
{
    Console.WriteLine($"remove_proxy_account app-v1: {await CallAccountToolAsync("remove_proxy_account", "app-v1")}");
    Console.WriteLine($"no proxy login: {await FetchThroughTheProxyAsync(login: null)}");
    Console.WriteLine($"app-v1: {await FetchThroughTheProxyAsync("app-v1:old-secret")}");
}

// An origin account is not a proxy account: the proxy still refuses it.
async Task AddAnOriginAccountInsteadAsync()
{
    Console.WriteLine($"add_account app-v2: {await CallAccountToolAsync("add_account", "app-v2", "new-secret")}");
    Console.WriteLine($"app-v2: {await FetchThroughTheProxyAsync("app-v2:new-secret")}");
}

async Task PrintOldAccountLoginsAsync()
{
    CallToolResult found = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
        ["account"] = "app-v1",
    });
    JsonElement loginEvents = found.StructuredContent!.Value.GetProperty("events");
    foreach (JsonElement login in loginEvents.EnumerateArray())
    {
        string verdict = login.GetProperty("is_accepted").GetBoolean() ? "accepted" : "refused";
        Console.WriteLine($"app-v1 login: {login.GetProperty("scheme")} {login.GetProperty("mechanism")} {verdict}");
    }
}

// surl-mcp's account tools: the structured answer, or the tool error's text.
async Task<string> CallAccountToolAsync(string toolName, string user, string? password = null)
{
    var toolArguments = new Dictionary<string, object?> { ["server_id"] = serverId, ["user"] = user };
    if (password is not null)
    {
        toolArguments["password"] = password;
    }

    CallToolResult result = await surl.CallToolAsync(toolName, toolArguments);
    if (result.IsError == true)
    {
        return $"error: {result.Content.OfType<TextContentBlock>().First().Text}";
    }

    return result.StructuredContent!.Value.GetRawText();
}

// The client: curl-mcp's curl tool, a GET for the origin's file through the proxy, logging in to
// the proxy with Digest; the status code.
async Task<string> FetchThroughTheProxyAsync(string? login)
{
    string[] proxyLoginArguments = login is null ? [] : ["--proxy-digest", "-U", login];
    string[] curlArguments = ["-s", "-o", "hello.out", "-w", "%{http_code}", "-x", proxyUrl, .. proxyLoginArguments, originFileUrl];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments,
    });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    return answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;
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
