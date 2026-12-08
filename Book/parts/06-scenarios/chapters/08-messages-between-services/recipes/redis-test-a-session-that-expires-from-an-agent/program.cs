// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests a session that expires: surl-mcp holds the Redis store and the app's page, set_key seeds a
// short-lived session, the curl tool of curl-mcp makes the app's calls, and the agent asks again until the app
// says the user is logged out.
// Run: dotnet run program.cs -- <scenario>
//   solution   a session that lives six seconds, the app before and after, and the store afterwards
//   lifetimes  a session with a minute to live, one with no expiry, and one never seeded
//   strict     a server started without --allow-plaintext-auth
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";
bool isStrict = scenario == "strict";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One server: a Redis store for the sessions and an HTTP listener for the app's page, one account for both.
var serverArguments = new List<string> { "--user", "app:s3cret" };
if (!isStrict)
{
    serverArguments.Add("--allow-plaintext-auth");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "redis://127.0.0.1:0", "http://127.0.0.1:0" },
    ["arguments"] = serverArguments,
    ["files"] = new Dictionary<string, string> { ["account.txt"] = "your orders and settings\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string redisUrl = boundUrls[0].GetString()!;
string httpUrl = boundUrls[1].GetString()!;

if (isStrict)
{
    CurlRun refused = await RunCurlAsync("-s", "-S", "-u", "app:s3cret", $"{redisUrl}GET/session:abc");
    Console.WriteLine($"app: exit {refused.ExitCode}, {refused.Errors}");
    return 0;
}

// A first call to the curl tool can be slow; make one before the clock starts.
await AskTheAppAsync("warm-up");

if (scenario == "solution")
{
    await TestTheSessionExpiresAsync();
    return 0;
}

await TestTheSessionLifetimesAsync();
return 0;

async Task TestTheSessionExpiresAsync()
{
    await SetKeyAsync("session:abc", "alice", expireMilliseconds: 6_000);
    Console.WriteLine($"at once: {await AskTheAppAsync("abc")}");
    string laterAnswer = await AskUntilLoggedOutAsync("abc");
    Console.WriteLine($"later: {laterAnswer}");
    Console.WriteLine($"store: {await DescribeStoredKeyAsync("session:abc")}");
}

async Task TestTheSessionLifetimesAsync()
{
    await SetKeyAsync("session:def", "bob", expireMilliseconds: 60_000);
    Console.WriteLine($"with a minute: {await DescribeStoredKeyAsync("session:def")}");
    await SetKeyAsync("session:ghi", "carol", expireMilliseconds: null);
    Console.WriteLine($"with no expiry: {await DescribeStoredKeyAsync("session:ghi")}");
    Console.WriteLine($"never seeded: {await AskTheAppAsync("nobody")}");
}

// Ask again once a second, at most fifteen times, until the app says logged out.
async Task<string> AskUntilLoggedOutAsync(string session)
{
    string answer = "";
    for (int attempt = 0; attempt < 15 && !IsLoggedOut(answer); attempt++)
    {
        await Task.Delay(TimeSpan.FromSeconds(1));
        answer = await AskTheAppAsync(session);
    }

    return answer;
}

static bool IsLoggedOut(string answer)
{
    return answer.StartsWith("logged out", StringComparison.Ordinal);
}

// The app: looks the session up with GET over Redis, which writes the value and a line feed, or a lone line feed
// for a missing or expired key. With a user, it shows the account page it fetches over HTTP.
async Task<string> AskTheAppAsync(string session)
{
    CurlRun sessionLookup = await RunCurlAsync("-s", "-u", "app:s3cret", $"{redisUrl}GET/session:{session}");
    string user = sessionLookup.Output.Trim();
    if (user.Length == 0)
    {
        return "logged out: sign in again";
    }

    CurlRun accountPage = await RunCurlAsync("-s", "-u", "app:s3cret", $"{httpUrl}account.txt");
    return $"logged in as {user}: {accountPage.Output.Trim()}";
}

// The store, read from the server's side: read_key answers the value and expires_at, a key with no expiry has no
// expires_at, and a missing or expired key is a tool error.
async Task<string> DescribeStoredKeyAsync(string key)
{
    CallToolResult read = await surl.CallToolAsync("read_key", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["key"] = key,
    });
    if (read.IsError == true)
    {
        return $"tool error, {read.Content.OfType<TextContentBlock>().First().Text}";
    }

    JsonElement contents = read.StructuredContent!.Value;
    string? storedValue = contents.GetProperty("text").GetString();
    if (!contents.TryGetProperty("expires_at", out JsonElement expiresAt))
    {
        return $"{storedValue}, no expiry";
    }

    double secondsLeft = (DateTimeOffset.Parse(expiresAt.GetString()!) - DateTimeOffset.UtcNow).TotalSeconds;
    return $"{storedValue}, {DescribeTimeLeft(secondsLeft)}";
}

static string DescribeTimeLeft(double secondsLeft)
{
    if (secondsLeft is > 0 and <= 60)
    {
        return "expires within 60 s";
    }

    return $"expires in {secondsLeft} s";
}

async Task SetKeyAsync(string key, string value, int? expireMilliseconds)
{
    var toolArguments = new Dictionary<string, object?> { ["key"] = key, ["value"] = value };
    if (expireMilliseconds is int milliseconds)
    {
        toolArguments["expire_ms"] = milliseconds;
    }

    toolArguments["server_id"] = serverId;
    await surl.CallToolAsync("set_key", toolArguments);
}

// curl-mcp's curl tool runs curl with the arguments given; its answer is text, as JSON.
async Task<CurlRun> RunCurlAsync(params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string output = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string errors = answer.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    return new CurlRun(exitCode, output, errors);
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

record CurlRun(int ExitCode, string Output, string Errors);
