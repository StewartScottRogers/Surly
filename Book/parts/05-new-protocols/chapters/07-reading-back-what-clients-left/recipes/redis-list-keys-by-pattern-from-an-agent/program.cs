// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent pages through the Redis keys a cache wrote that match a pattern, and reads one, with surl-mcp's
// list_keys and read_key, over the official MCP SDK. Run: dotnet run program.cs -- <case>
//   list      the cache wrote seven keys; the agent lists those that match cache:* (the default)
//   paging    the agent lists cache:page:* two keys at a time
//   patterns  other patterns: one with a question mark, one with brackets, and one that matches nothing
//   read      the agent reads a key with an expiry and a key without
//   no-key    the agent reads a key that is not there
//   closed    the server keeps its default and refuses the cache's password
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "list";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// A Redis server with one account, whose password may cross the plain listener unless the case says no.
var serverArguments = new List<string> { "--user", "app:s3cret" };
bool shouldAllowPlaintextPassword = scenario != "closed";
if (shouldAllowPlaintextPassword)
{
    serverArguments.Add("--allow-plaintext-auth");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "redis://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string redisUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

await WriteCacheKeysAsync();

switch (scenario)
{
    case "paging":
        await ListTwoAtATimeAsync("cache:page:*");
        break;
    case "patterns":
        await ShowMatchingKeysAsync("cache:page:?");
        await ShowMatchingKeysAsync("cache:page:[1-2]");
        await ShowMatchingKeysAsync("nothing:*");
        break;
    case "read":
        await ShowKeyAsync("cache:page:2");
        await ShowKeyAsync("cache:page:5");
        break;
    case "no-key":
        await ShowKeyAsync("cache:page:9");
        break;
    case "closed":
        await ShowMatchingKeysAsync("*");
        break;
    default:
        await ShowMatchingKeysAsync("cache:*");
        await ShowKeyAsync("cache:page:3");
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

// The cache under test writes its keys: one curl run with several URLs, each a SET. The last key has a life of ten minutes.
async Task WriteCacheKeysAsync()
{
    string[] setCommands =
    [
        "SET/cache:page:1/home", "SET/cache:page:2/about", "SET/cache:page:3/contact", "SET/cache:page:4/pricing",
        "SET/cache:user:ann/Ann", "SET/session:abc/ann", "SET/cache:page:5/blog/EX/600",
    ];
    IEnumerable<string> setUrls = setCommands.Select(command => redisUrl + command);
    CurlRun run = await RunCurlAsync(["-u", "app:s3cret", .. setUrls]);
    if (run.ExitCode != 0)
    {
        bool isWrongPassword = run.Error.Contains("WRONGPASS");
        Console.WriteLine($"cache could not write: exit {run.ExitCode}, WRONGPASS in the message: {isWrongPassword}");
        return;
    }

    await WaitForWriteAsync("0/cache:page:5");
}

async Task ListTwoAtATimeAsync(string pattern)
{
    string? afterKey = null;
    while (true)
    {
        JsonElement page = await ListKeysAsync(pattern, afterKey, 2);
        JsonElement[] keys = page.GetProperty("keys").EnumerateArray().ToArray();
        IEnumerable<string?> keyNames = keys.Select(key => key.GetProperty("key").GetString());
        JsonElement hasMore = page.GetProperty("has_more");
        Console.WriteLine($"{pattern} after {afterKey ?? "(start)"}: {string.Join(", ", keyNames)} (has_more {hasMore})");
        if (!hasMore.GetBoolean())
        {
            return;
        }

        afterKey = keys[^1].GetProperty("key").GetString();
    }
}

// list_keys answers the keys that match a Redis glob, in order, a page at a time.
async Task<JsonElement> ListKeysAsync(string pattern, string? afterKey, int limit)
{
    var toolArguments = new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["pattern"] = pattern,
        ["limit"] = limit,
    };
    if (afterKey is not null)
    {
        toolArguments["after_key"] = afterKey;
    }

    CallToolResult result = await surl.CallToolAsync("list_keys", toolArguments);
    return result.StructuredContent!.Value;
}

async Task ShowMatchingKeysAsync(string pattern)
{
    JsonElement page = await ListKeysAsync(pattern, null, 100);
    string[] keyNames = page.GetProperty("keys")
        .EnumerateArray()
        .Select(key => key.GetProperty("key").GetString()!)
        .ToArray();
    string keysShown = keyNames.Length == 0 ? "" : ": " + string.Join(", ", keyNames);
    Console.WriteLine($"{pattern}: {keyNames.Length} keys{keysShown} (has_more {page.GetProperty("has_more")})");
}

// read_key answers the type, the size and the value of one key, and when it expires if it does.
async Task ShowKeyAsync(string key)
{
    CallToolResult result = await surl.CallToolAsync("read_key", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["key"] = key,
    });
    if (result.IsError == true)
    {
        Console.WriteLine($"{key}: tool error, {TextOf(result)}");
        return;
    }

    JsonElement answer = result.StructuredContent!.Value;
    bool hasExpiry = answer.TryGetProperty("expires_at", out _);
    string expiryShown = hasExpiry ? "set" : "never";
    Console.WriteLine($"{key}: {answer.GetProperty("type")}, {answer.GetProperty("byte_count")} bytes, text {answer.GetProperty("text")}, expires {expiryShown}");
}

// The curl tool runs curl's own arguments; -s keeps the progress meter out and -S puts an error message back.
async Task<CurlRun> RunCurlAsync(string[] curlArguments)
{
    string[] allArguments = ["-s", "-S", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = allArguments,
    });
    JsonElement answer = JsonDocument.Parse(TextOf(result)).RootElement;
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string output = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string error = answer.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
    return new CurlRun(exitCode, output, error);
}

// The last write is done when the keyspace has recorded it: wait for that event, at most ten seconds.
async Task WaitForWriteAsync(string name)
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "keyspace",
        ["name"] = name,
        ["timeout_ms"] = 10_000,
    });
    bool hasRecordedWrite = waited.StructuredContent!.Value.TryGetProperty("event", out _);
    if (!hasRecordedWrite)
    {
        throw new TimeoutException($"the keyspace did not record {name} in 10 s");
    }
}

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;

record CurlRun(int ExitCode, string Output, string Error);
