// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent seeds keys in a running surl Redis store through surl-mcp, reads the store with its
// tools, and reads and writes keys with curl through curl-mcp. Run: dotnet run keys.cs -- <case>
//   solution          set_key, read_key, list_keys, then curl GET over redis://
//   client-needs-login curl GET without a login
//   pattern-and-pages list_keys with a pattern, a limit and after_key
//   curl-writes       curl SET, then read_key
//   database          set_key in database 2, curl GET from database 2, list_keys in database 0
//   bytes             set_key with value_base64, then read_key
//   expires           set_key with expire_ms, wait past it, then read_key and curl GET
//   no-such-key       read_key of a key nobody set
//   no-redis-listener set_key on a server with only an HTTP listener
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// A Redis listener on a free port and one account, alice, whose password may cross it in clear;
// in no-redis-listener, an HTTP listener instead.
bool hasRedisListener = scenario != "no-redis-listener";
string listenUrl = hasRedisListener ? "redis://127.0.0.1:0" : "http://127.0.0.1:0";
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { listenUrl },
    ["arguments"] = new[] { "--user", "alice:s3cret", "--allow-plaintext-auth" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string redisUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

switch (scenario)
{
    case "solution":
        await SetKeyAsync(new() { ["key"] = "greeting", ["value"] = "hello" });
        await ReadKeyAsync("greeting");
        await ListKeysAsync(new());
        await RunCurlAsync("-u", "alice:s3cret", redisUrl + "GET/greeting");
        break;
    case "client-needs-login":
        await SetKeyAsync(new() { ["key"] = "greeting", ["value"] = "hello" });
        await RunCurlAsync("-S", redisUrl + "GET/greeting");
        break;
    case "pattern-and-pages":
        await SetKeyAsync(new() { ["key"] = "user:2", ["value"] = "bob" });
        await SetKeyAsync(new() { ["key"] = "greeting", ["value"] = "hello" });
        await SetKeyAsync(new() { ["key"] = "user:1", ["value"] = "alice" });
        await ListKeysAsync(new() { ["pattern"] = "user:*" });
        await ListKeysAsync(new() { ["limit"] = 1 });
        await ListKeysAsync(new() { ["limit"] = 1, ["after_key"] = "greeting" });
        break;
    case "curl-writes":
        await SetKeyAsync(new() { ["key"] = "greeting", ["value"] = "hello" });
        await RunCurlAsync("-u", "alice:s3cret", redisUrl + "SET/greeting", "-d", "changed");
        await ReadKeyAsync("greeting");
        break;
    case "database":
        await SetKeyAsync(new() { ["key"] = "greeting", ["value"] = "hello", ["database"] = 2 });
        await RunCurlAsync("-u", "alice:s3cret", redisUrl + "2/GET/greeting");
        await ListKeysAsync(new());
        break;
    case "bytes":
        await SetKeyAsync(new() { ["key"] = "raw", ["value_base64"] = "AAEC" });
        await ReadKeyAsync("raw");
        break;
    case "expires":
        await SetKeyAsync(new() { ["key"] = "session", ["value"] = "abc", ["expire_ms"] = 1000 });
        await Task.Delay(3000);
        await ReadKeyAsync("session");
        await RunCurlAsync("-u", "alice:s3cret", redisUrl + "GET/session");
        break;
    case "no-such-key":
        await ReadKeyAsync("missing");
        break;
    case "no-redis-listener":
        await SetKeyAsync(new() { ["key"] = "greeting", ["value"] = "hello" });
        break;
    default:
        Console.Error.WriteLine($"unknown case {scenario}");
        return 2;
}

return 0;

// set_key writes into the store as a client's SET would, with no client and no login;
// a server with no Redis listener has no store, and the call is a tool error.
async Task SetKeyAsync(Dictionary<string, object?> arguments)
{
    arguments["server_id"] = serverId;
    CallToolResult result = await surl.CallToolAsync("set_key", arguments);
    if (result.IsError == true)
    {
        Console.WriteLine($"set_key {arguments["key"]}: error: {TextOf(result)}");
        return;
    }

    JsonElement stored = result.StructuredContent!.Value;
    JsonElement key = stored.GetProperty("key");
    JsonElement database = stored.GetProperty("database");
    JsonElement byteCount = stored.GetProperty("byte_count");
    Console.WriteLine($"set_key: {key} in database {database}, {byteCount} bytes");
}

// read_key answers the value as text, or as base64 when it is not UTF-8 text.
async Task ReadKeyAsync(string key)
{
    CallToolResult result = await surl.CallToolAsync("read_key", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["key"] = key,
    });
    if (result.IsError == true)
    {
        Console.WriteLine($"read_key {key}: error: {TextOf(result)}");
        return;
    }

    JsonElement value = result.StructuredContent!.Value;
    bool isText = value.TryGetProperty("text", out JsonElement text);
    string contentShown = isText ? $"text {text.GetRawText()}" : $"base64 {value.GetProperty("base64")}";
    JsonElement type = value.GetProperty("type");
    JsonElement byteCount = value.GetProperty("byte_count");
    Console.WriteLine($"read_key {key}: {type}, {byteCount} bytes, {contentShown}");
}

// list_keys answers the keys in order, a page at a time; has_more says whether a page follows.
async Task ListKeysAsync(Dictionary<string, object?> arguments)
{
    arguments["server_id"] = serverId;
    CallToolResult result = await surl.CallToolAsync("list_keys", arguments);
    JsonElement page = result.StructuredContent!.Value;
    IEnumerable<string> keys = page
        .GetProperty("keys")
        .EnumerateArray()
        .Select(entry => entry.GetProperty("key").GetString()!);
    string hasMore = page.GetProperty("has_more").GetRawText();
    Console.WriteLine($"list_keys: [{string.Join(", ", keys)}], has_more {hasMore}");
}

// The curl tool runs curl's own arguments; -s keeps the progress meter out of the answer.
async Task RunCurlAsync(params string[] arguments)
{
    string[] curlArguments = ["-s", .. arguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments,
    });
    using JsonDocument reply = JsonDocument.Parse(TextOf(result));
    JsonElement curlRun = reply.RootElement;
    JsonElement exitCode = curlRun.GetProperty("exitCode");
    string output = curlRun.GetProperty("standardOutput").GetProperty("content").GetRawText();
    string error = curlRun.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
    string errorShown = error == "" ? "" : $", error {error}";
    Console.WriteLine($"curl exit {exitCode}, output {output}{errorShown}");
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

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
