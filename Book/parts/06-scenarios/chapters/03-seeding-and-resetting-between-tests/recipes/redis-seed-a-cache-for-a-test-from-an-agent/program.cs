// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent seeds an app's settings and a short-lived cached copy into Redis, and its content into HTTP, through surl-mcp,
// then covers the cache-miss path with curl-mcp, over the official MCP SDK. Run: dotnet run program.cs -- <case>
//   expire         seed, read, let the cached copy expire, read again, ask the origin (the default)
//   ttl            the seeded keys' time to live, which of them can go
//   miss-now       force the miss with DEL and refill the copy, with no waiting
//   origin         the origin's statuses
//   no-plaintext   log in without --allow-plaintext-auth
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "expire";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// Redis and HTTP side by side, one account for both, and the origin's file in memory.
string[] accountArguments = scenario == "no-plaintext"
    ? ["--user", "alice:s3cret"]
    : ["--user", "alice:s3cret", "--allow-plaintext-auth"];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "redis://127.0.0.1:0", "http://127.0.0.1:0" },
    ["arguments"] = accountArguments,
    ["files"] = new Dictionary<string, string> { ["products.json"] = "{\"items\":[\"tea\",\"coffee\"]}\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string redisUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string httpUrl = startedServer.GetProperty("bound_urls")[1].GetString()!;

// The seed: the setting has no expiry. set_key needs no client and no login.
await SetKeyAsync("settings:currency", "EUR", null);

switch (scenario)
{
    case "no-plaintext":
        await CurlAsync(redisUrl + "GET/settings:currency");
        return 0;
    case "origin":
        await ShowOriginStatusesAsync();
        return 0;
    case "ttl":
        await ShowTimesToLiveAsync();
        return 0;
    case "miss-now":
        await ForceAMissAndRefillAsync();
        return 0;
}

await LetTheCachedCopyExpireAsync();
return 0;

async Task LetTheCachedCopyExpireAsync()
{
    // The agent's first curl call can take seconds to start: it is made first, before any short expiry is running.
    await CurlAsync(redisUrl + "GET/settings:currency");

    // The cached copy lives four seconds. It is read through both tools at once, while it lives.
    await SetKeyAsync("cache:products", "cached-copy", 4000);
    await ReadKeyAsync("cache:products");
    await CurlAsync(redisUrl + "GET/cache:products");

    // Wait one second past its life, and read again. A slow machine only waits longer.
    await Task.Delay(5000);
    await CurlAsync(redisUrl + "GET/settings:currency");
    await ReadKeyAsync("cache:products");
    await CurlAsync(redisUrl + "GET/cache:products");
    await CurlAsync(httpUrl + "products.json");
}

async Task ShowOriginStatusesAsync()
{
    await StatusAsync(httpUrl + "products.json", login: true);
    await StatusAsync(httpUrl + "missing.json", login: true);
    await StatusAsync(httpUrl + "products.json", login: false);
}

async Task ShowTimesToLiveAsync()
{
    await SetKeyAsync("cache:prices", "seeded", 60000);
    foreach (string key in new[] { "settings:currency", "cache:prices", "never-seeded" })
    {
        await ReadKeyAsync(key);
        await CurlAsync(redisUrl + $"TTL/{key}");
    }
}

async Task ForceAMissAndRefillAsync()
{
    await SetKeyAsync("cache:orders", "old", 60000);
    await CurlAsync(redisUrl + "DEL/cache:orders");
    await CurlAsync(redisUrl + "GET/cache:orders");
    await SetKeyAsync("cache:orders", "refilled", 60000);
    await CurlAsync(redisUrl + "GET/cache:orders");
}

// set_key writes as a SET would, with no client and no login; expire_ms is the key's life in milliseconds.
async Task SetKeyAsync(string key, string value, long? expireMilliseconds)
{
    var setKeyArguments = new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["key"] = key,
        ["value"] = value,
    };
    if (expireMilliseconds is not null)
    {
        setKeyArguments["expire_ms"] = expireMilliseconds;
    }

    CallToolResult result = await surl.CallToolAsync("set_key", setKeyArguments);
    string expiry = expireMilliseconds?.ToString() ?? "none";
    Console.WriteLine($"set_key {key}, expire_ms {expiry}: {result.StructuredContent!.Value.GetProperty("byte_count")} bytes");
}

// read_key answers the value and expires_at, a time while the key has a limit; a key that is gone is a tool error.
async Task ReadKeyAsync(string key)
{
    CallToolResult result = await surl.CallToolAsync("read_key", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["key"] = key,
    });
    if (result.IsError == true)
    {
        Console.WriteLine($"read_key {key}: error: {result.Content.OfType<TextContentBlock>().Single().Text}");
        return;
    }

    JsonElement value = result.StructuredContent!.Value;
    bool hasExpiry = value.TryGetProperty("expires_at", out JsonElement expiresAt) && expiresAt.ValueKind != JsonValueKind.Null;
    string expires = hasExpiry ? "a time" : "none";
    Console.WriteLine($"read_key {key}: {value.GetProperty("text")}, expires_at {expires}");
}

// The curl tool runs curl's own arguments, as alice; -s keeps the progress meter out and -S puts an error message back.
async Task<JsonElement> RunAsAliceAsync(params string[] arguments)
{
    string[] curlArguments = new[] { "-s", "-S", "-u", "alice:s3cret" }.Concat(arguments).ToArray();
    return await CallCurlToolAsync(curlArguments);
}

// The answer of a request: its exit code and body, with the line feed off and an empty body shown as null.
async Task CurlAsync(string url)
{
    JsonElement answer = await RunAsAliceAsync(url);
    string output = answer.GetProperty("standardOutput").GetProperty("content").GetString()!.TrimEnd();
    string error = answer.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();

    // A time to live counts down, so only its sign is shown.
    bool isPositiveTimeToLive = url.Contains("/TTL/") && int.TryParse(output, out int seconds) && seconds > 0;
    string shown = isPositiveTimeToLive ? "positive" : output;
    string body = shown == "" ? "null" : shown;
    string errorNote = error == "" ? "" : $" ({error})";
    string command = url[url.IndexOf('/', 8)..].TrimStart('/');
    Console.WriteLine($"curl {command}: exit {answer.GetProperty("exitCode")}, {body}{errorNote}");
}

// The status line of an HTTP request, from curl -i; a 404 or a 401 is an answer, not a failure.
async Task StatusAsync(string url, bool login)
{
    JsonElement answer = login ? await RunAsAliceAsync("-i", url) : await RunWithNoLoginAsync("-i", url);
    string statusLine = answer.GetProperty("standardOutput").GetProperty("content").GetString()!.Split('\n')[0].TrimEnd();
    string fileName = url[(url.LastIndexOf('/') + 1)..];
    string loginNote = login ? "with a login" : "with no login";
    Console.WriteLine($"{fileName} {loginNote}: {statusLine}");
}

// The same call with no login: curl-mcp's args are exactly what is given.
async Task<JsonElement> RunWithNoLoginAsync(params string[] arguments)
{
    string[] curlArguments = new[] { "-s", "-S" }.Concat(arguments).ToArray();
    return await CallCurlToolAsync(curlArguments);
}

async Task<JsonElement> CallCurlToolAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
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
