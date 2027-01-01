// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent seeds and checks a Memcached cache with surl-mcp, while curl-mcp plays the program that uses it, over the
// official MCP SDK. Run: dotnet run program.cs -- <case>
//   store       a value the client reads, and one the client stores (the default)
//   missing     a key that is not there
//   list        the keys that match a pattern
//   plain-text  a seed that is not base64
//   plain-word  a seed in plain words that happen to be valid base64
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "store";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// A cache on a free port, open to everyone on this machine.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "memcached://127.0.0.1:0" },
    ["arguments"] = new[] { "--allow-anonymous" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string cacheUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
bool wasLastCallToolError = false;

switch (scenario)
{
    case "missing":
        await ReadItemAsync("nobody");
        await RunCommandAsync("get/nobody");
        break;
    case "list":
        await SetItemAsync("user:1", "Ann");
        await SetItemAsync("user:2", "Boris");
        await SetItemAsync("visits", "9");
        await ListItemsAsync("user:*");
        break;
    case "plain-text":
        CallToolResult refused = await RunStoreAsync("set_item", new() { ["key"] = "visits!", ["value"] = "nine!" });
        Console.WriteLine($"set_item with plain text: tool error, {TextOf(refused)}");
        break;
    case "plain-word":
        CallToolResult accepted = await RunStoreAsync("set_item", new() { ["key"] = "greeting", ["value"] = "greeting" });
        Console.WriteLine($"set_item with a plain word: {(accepted.IsError == true ? "tool error" : "done")}");
        // Under the same undecoded word the item is there: the bytes it decodes to, not the word.
        CallToolResult stored = await RunStoreAsync("read_item", new() { ["key"] = "greeting" });
        byte[] storedBytes = stored.StructuredContent!.Value.GetProperty("result").GetProperty("value").GetBytesFromBase64();
        Console.WriteLine($"read_item with the same word: {storedBytes.Length} bytes");
        await ReadItemAsync("greeting");
        break;
    default:
        await SetItemAsync("greeting", "hello");
        await RunCommandAsync("get/greeting");
        await RunCommandAsync("set/visits", "9");
        await ReadItemAsync("visits");
        break;
}

return wasLastCallToolError ? 1 : 0;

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

// A Memcached key and value are bytes, so the store takes and gives both as base64.
async Task SetItemAsync(string key, string value)
{
    CallToolResult result = await RunStoreAsync("set_item", new() { ["key"] = ToBase64(key), ["value"] = ToBase64(value) });
    string outcome = result.IsError == true ? $"tool error, {TextOf(result)}" : "done";
    Console.WriteLine($"set_item {key}: {outcome}");
}

async Task ReadItemAsync(string key)
{
    CallToolResult result = await RunStoreAsync("read_item", new() { ["key"] = ToBase64(key) });
    if (result.IsError == true)
    {
        Console.WriteLine($"read_item {key}: tool error, {TextOf(result)}");
        return;
    }

    JsonElement item = result.StructuredContent!.Value.GetProperty("result");
    Console.WriteLine($"read_item {key}: {FromBase64(item.GetProperty("value"))}");
}

async Task ListItemsAsync(string pattern)
{
    CallToolResult result = await RunStoreAsync("list_items", new() { ["pattern"] = pattern });
    IEnumerable<string> items = result.StructuredContent!.Value
        .GetProperty("result")
        .GetProperty("items")
        .EnumerateArray()
        .Select(item => $"{FromBase64(item.GetProperty("key"))} ({item.GetProperty("byte_count")} bytes)");
    Console.WriteLine($"list_items {pattern}: {string.Join(", ", items)}");
}

// Runs one operation of the server's memcached store.
async Task<CallToolResult> RunStoreAsync(string operation, Dictionary<string, string> operationArguments)
{
    CallToolResult result = await surl.CallToolAsync("run_store_operation", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["store"] = "memcached",
        ["operation"] = operation,
        ["arguments"] = operationArguments,
    });
    wasLastCallToolError = result.IsError == true;
    return result;
}

// The curl tool runs curl's own arguments: the URL path is the Memcached command, and -d the value to store.
async Task RunCommandAsync(string commandPath, string? value = null)
{
    string[] dataArguments = value is null ? [] : ["-d", value];
    string[] curlArguments = ["-s", "-S", .. dataArguments, cacheUrl + commandPath];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    wasLastCallToolError = result.IsError == true;

    using JsonDocument answer = JsonDocument.Parse(TextOf(result));
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    string streamName = exitCode == 0 ? "standardOutput" : "standardError";
    string text = answer.RootElement.GetProperty(streamName).GetProperty("content").GetString()!;
    Console.WriteLine($"curl {commandPath}: exit {exitCode}, {text.TrimEnd()}");
}

static string ToBase64(string text) => Convert.ToBase64String(Encoding.UTF8.GetBytes(text));

static string FromBase64(JsonElement encoded) => Encoding.UTF8.GetString(encoded.GetBytesFromBase64());

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
