// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent signs a client in once by the device flow, approving the code itself through surl-mcp,
// then checks that the client refreshes its token, and what it does when it cannot.
// server.pem and server.key are in the folder.
// Run: dotnet run program.cs [-- <case>]
//   (none)   two calls: one sign-in, then a refresh
//   record   which refresh tokens the server made and spent for those two calls
//   revoked  a call after the agent revoked the refresh token
//   expired  a call after the refresh token's one second is over
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string testCase = args.Length > 0 ? args[0] : "refresh";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// curl counts a token as expired 30 seconds early, so a 20 second one is refreshed on every call.
string refreshLifetimeInSeconds = testCase == "expired" ? "1" : "3600";
(string serverId, string url) = await StartServerAsync("https://127.0.0.1:0",
[
    "--cert", "server.pem", "--key", "server.key", "--user", "alice:s3cret",
    "--oauth2-public-client", "app",
    "--oauth2-token-lifetime", "20",
    "--oauth2-refresh-lifetime", refreshLifetimeInSeconds,
]);
string tokenCache = $"tokens-{testCase}";

Task<CurlAnswer> firstCall = CallTheApiAsync(maximumSeconds: 60);
await ApproveTheDeviceAsync();
Console.WriteLine($"first call, approved: {await firstCall}");

switch (testCase)
{
    case "refresh":
        Console.WriteLine($"second call, nobody asked: {await CallTheApiAsync(maximumSeconds: 20)}");
        break;
    case "record":
        await CallTheApiAsync(maximumSeconds: 20);
        await PrintTheRefreshTokensAsync();
        break;
    case "revoked":
        await RunStoreOperationAsync(serverId, "oauth2", "revoke_refresh_token", new Dictionary<string, object?> { ["id"] = "refresh-1" });
        PrintASignInRequest(await CallTheApiAsync(maximumSeconds: 15));
        break;
    case "expired":
        await Task.Delay(TimeSpan.FromSeconds(2));
        PrintASignInRequest(await CallTheApiAsync(maximumSeconds: 15));
        break;
}

return 0;

// The client under test: the same command line every time.
async Task<CurlAnswer> CallTheApiAsync(int maximumSeconds) =>
    await RunCurlAsync(
        "-sS", "-f", "--cacert", "server.pem", "--max-time", maximumSeconds.ToString(),
        "--oauth2-device", $"{url}oauth2/token",
        "--oauth2-device-url", $"{url}oauth2/device",
        "--oauth2-client-id", "app",
        "--oauth2-token-cache", tokenCache,
        $"{url}hello.txt");

// What the person does elsewhere: the store lists the code the waiting curl shows its user.
async Task ApproveTheDeviceAsync()
{
    using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(40));
    JsonElement[] deviceCodes = [];
    while (deviceCodes.Length == 0)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(200), limit.Token);
        JsonElement listed = await RunStoreOperationAsync(serverId, "oauth2", "list_device_codes");
        deviceCodes = [.. listed.GetProperty("device_codes").EnumerateArray()];
    }

    await RunStoreOperationAsync(serverId, "oauth2", "approve_device", new Dictionary<string, object?>
    {
        ["user_code"] = deviceCodes[0].GetProperty("user_code").GetString(),
        ["account"] = "alice",
    });
}

// A refresh the server refuses is not an error to curl: it starts a new sign-in and waits.
void PrintASignInRequest(CurlAnswer answer)
{
    bool isAskingForASignIn = answer.StandardError.Contains("To sign in, open");
    Console.WriteLine($"next call: exit {answer.ExitCode}, asks for a sign-in: {(isAskingForASignIn ? "yes" : "no")}");
}

async Task PrintTheRefreshTokensAsync()
{
    foreach (JsonElement change in await GetEventsAsync(serverId, "store_changed"))
    {
        string name = change.GetProperty("name").GetString()!;
        if (name.Contains("/refresh/"))
        {
            Console.WriteLine($"{name}: {change.GetProperty("change").GetString()}");
        }
    }
}

// surl-mcp's start_server takes surl's own options in arguments and the files in memory.
async Task<(string Id, string Url)> StartServerAsync(string listenUrl, string[] surlArguments)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { listenUrl },
        ["arguments"] = surlArguments,
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from the API\n" },
    });
    JsonElement server = started.StructuredContent!.Value;
    return (server.GetProperty("server_id").GetString()!, server.GetProperty("bound_urls")[0].GetString()!);
}

async Task<JsonElement> RunStoreOperationAsync(string serverId, string store, string operation, Dictionary<string, object?>? operationArguments = null)
{
    CallToolResult answer = await surl.CallToolAsync("run_store_operation", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["store"] = store,
        ["operation"] = operation,
        ["arguments"] = operationArguments ?? [],
    });
    return answer.StructuredContent!.Value.GetProperty("result");
}

async Task<JsonElement[]> GetEventsAsync(string serverId, string kind)
{
    CallToolResult answer = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { kind },
    });
    return [.. answer.StructuredContent!.Value.GetProperty("events").EnumerateArray()];
}

// curl-mcp's curl tool takes curl's own command line; a nonzero exit code is a tool error.
async Task<CurlAnswer> RunCurlAsync(params string[] commandLine)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    return new CurlAnswer(
        answer.RootElement.GetProperty("exitCode").GetInt32(),
        ReadStreamText(answer.RootElement, "standardOutput"),
        ReadStreamText(answer.RootElement, "standardError"));
}

static string ReadStreamText(JsonElement answer, string streamName) =>
    answer.TryGetProperty(streamName, out JsonElement stream) && stream.ValueKind == JsonValueKind.Object
        ? stream.GetProperty("content").GetString() ?? ""
        : "";

async Task<McpClient> StartHostAsync(string command, string rootVariable) =>
    await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    }));

record CurlAnswer(int ExitCode, string StandardOutput, string StandardError)
{
    // One line for the agent: the exit code, then what curl wrote or the first line of what it said was wrong.
    public override string ToString() =>
        $"exit {ExitCode}, {(ExitCode == 0 ? StandardOutput : StandardError).Split('\n')[0].TrimEnd()}";
}
