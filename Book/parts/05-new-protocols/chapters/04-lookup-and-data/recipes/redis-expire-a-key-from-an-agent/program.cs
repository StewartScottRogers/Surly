// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent sets a Redis key with an expiry through surl-mcp, reads it with surl-mcp and curl-mcp while it lives
// and after it has gone, over the official MCP SDK. Run: dotnet run program.cs -- <case>
//   expire     a key that lives six seconds, read before and after (the default)
//   no-expiry  a key with no expiry, then a limit put on it with curl's EXPIRE
//   bounds     expire_ms values set_key refuses
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "expire";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// A Redis listener on a free port and one account, alice, whose password may cross it in clear.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "redis://127.0.0.1:0" },
    ["arguments"] = new[] { "--user", "alice:s3cret", "--allow-plaintext-auth" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string redisUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

switch (scenario)
{
    case "no-expiry":
        await SetSessionKeyAsync(null);
        await ReadSessionKeyAsync("before");
        await RunRedisCommandAsync("TTL", "session");
        await RunRedisCommandAsync("EXPIRE", "session", "1000");
        await RunRedisCommandAsync("TTL", "session");
        break;
    case "bounds":
        await SetSessionKeyAsync(0);
        await SetSessionKeyAsync(31_536_000_001);
        await SetSessionKeyAsync(1);
        break;
    default:
        // expire_ms is the key's life in milliseconds: set_key sets it as SET with PX would.
        await SetSessionKeyAsync(6000);
        await ReadSessionKeyAsync("before");
        await RunRedisCommandAsync("GET", "session");
        await RunRedisCommandAsync("TTL", "session");
        await Task.Delay(7000);
        await ReadSessionKeyAsync("after");
        await RunRedisCommandAsync("GET", "session");
        await RunRedisCommandAsync("TTL", "session");
        break;
}

return 0;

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

async Task SetSessionKeyAsync(long? expireMilliseconds)
{
    var arguments = new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["key"] = "session",
        ["value"] = "abc",
    };
    if (expireMilliseconds is not null)
    {
        arguments["expire_ms"] = expireMilliseconds;
    }

    string expiryShown = expireMilliseconds?.ToString() ?? "none";
    string label = $"set_key expire_ms {expiryShown}";
    try
    {
        CallToolResult result = await surl.CallToolAsync("set_key", arguments);
        if (result.IsError == true)
        {
            Console.WriteLine($"{label}: tool error: {TextOf(result)}");
            return;
        }

        JsonElement byteCount = result.StructuredContent!.Value.GetProperty("byte_count");
        Console.WriteLine($"{label}: {byteCount} bytes");
    }
    catch (McpProtocolException refused)
    {
        // A value outside the tool's schema never reaches surl: the host answers an invalid-params error.
        Console.WriteLine($"{label}: refused: {refused.Message}");
    }
}

// read_key answers the value, and expires_at: a time while the key has a limit, null if it has none.
async Task ReadSessionKeyAsync(string when)
{
    CallToolResult result = await surl.CallToolAsync("read_key", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["key"] = "session",
    });
    if (result.IsError == true)
    {
        Console.WriteLine($"{when}: read_key: error: {TextOf(result)}");
        return;
    }

    JsonElement key = result.StructuredContent!.Value;
    bool hasExpiry = key.TryGetProperty("expires_at", out JsonElement expiresAt)
        && expiresAt.ValueKind is not JsonValueKind.Null;
    string expiryShown = hasExpiry ? "a time" : "none";
    Console.WriteLine($"{when}: read_key: {key.GetProperty("text")}, expires_at {expiryShown}");
}

// The curl tool runs curl's own arguments; the URL path is the Redis command. -s keeps the progress meter out.
async Task RunRedisCommandAsync(params string[] command)
{
    string commandPath = string.Join('/', command);
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-u", "alice:s3cret", redisUrl + commandPath },
    });
    JsonElement curlRun = JsonDocument.Parse(TextOf(result)).RootElement;
    string output = curlRun.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string commandName = command[0];
    Console.WriteLine($"curl {commandName}: exit {curlRun.GetProperty("exitCode")}, {DescribeReply(commandName, output)}");
}

// A remaining life counts down, so any positive TTL is shown as positive; null is an empty line.
static string DescribeReply(string commandName, string output)
{
    bool isPositiveTimeToLive = commandName == "TTL" && int.Parse(output) > 0;
    if (isPositiveTimeToLive)
    {
        return "positive";
    }

    string reply = output.TrimEnd();
    if (reply == "")
    {
        return "null";
    }

    return reply;
}

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
