// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a surl server that issues OAuth 2.0 tokens and guards a file with them, then
// plays the client through curl-mcp's curl tool.
// Run: dotnet run program.cs -- <scenario>
//   fetch          let curl get a token and call the API
//   no-token       call the API with no token
//   wrong-secret   ask for a token with a wrong client secret
//   expired        keep a token past its lifetime of one second, then send it
//   revoked        revoke a token through surl's oauth2 store, then send it
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";
string tokenLifetimeSeconds = scenario == "expired" ? "1" : "3600";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The account closes the files to anyone without a login; the client may ask for tokens.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0" },
    ["arguments"] = new[]
    {
        "--cert", "server.pem", "--key", "server.key",
        "--user", "alice:secret",
        "--oauth2-client", "app:s3cret",
        "--oauth2-token-lifetime", tokenLifetimeSeconds,
    },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from the API\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

switch (scenario)
{
    case "fetch":
        Print(await CallWithClientCredentialsAsync("s3cret"));
        break;
    case "no-token":
        Print(await RunCurlAsync("-sS", "-f", "--cacert", "server.pem", $"{serverUrl}hello.txt"));
        break;
    case "wrong-secret":
        Print(await CallWithClientCredentialsAsync("wrong"));
        break;
    case "expired":
        string shortToken = await GetTokenAsync();
        await Task.Delay(TimeSpan.FromSeconds(3));
        Print(await CallWithTokenAsync(shortToken));
        break;
    case "revoked":
        string token = await GetTokenAsync();
        Print(await CallWithTokenAsync(token));
        await RevokeTheOnlyTokenAsync();
        Print(await CallWithTokenAsync(token));
        break;
    default:
        Console.WriteLine($"unknown scenario {scenario}");
        return 2;
}

return 0;

// curl gets the token itself; the empty cache makes every call ask for a new one.
async Task<CurlAnswer> CallWithClientCredentialsAsync(string clientSecret) =>
    await RunCurlAsync(
        "-sS",
        "--oauth2-client-credentials", $"{serverUrl}oauth2/token",
        "--oauth2-client-id", "app",
        "--oauth2-client-secret", clientSecret,
        "--oauth2-token-cache", "",
        "--cacert", "server.pem",
        $"{serverUrl}hello.txt");

// The same token request made by hand, for an agent that must hold the token itself.
async Task<string> GetTokenAsync()
{
    CurlAnswer answer = await RunCurlAsync(
        "-sS", "--cacert", "server.pem", "-u", "app:s3cret", "-d", "grant_type=client_credentials", $"{serverUrl}oauth2/token");
    using JsonDocument token = JsonDocument.Parse(answer.StandardOutput);
    return token.RootElement.GetProperty("access_token").GetString()!;
}

async Task<CurlAnswer> CallWithTokenAsync(string accessToken) =>
    await RunCurlAsync("-sS", "-f", "--cacert", "server.pem", "--oauth2-bearer", accessToken, $"{serverUrl}hello.txt");

// The oauth2 store names tokens by ID, never by value.
async Task RevokeTheOnlyTokenAsync()
{
    JsonElement listed = await RunOAuth2StoreAsync("list_tokens");
    JsonElement token = listed.GetProperty("tokens").EnumerateArray().Single();
    string tokenId = token.GetProperty("id").GetString()!;
    await RunOAuth2StoreAsync("revoke_token", new Dictionary<string, string> { ["id"] = tokenId });
    Console.WriteLine($"revoked {tokenId}, issued to {token.GetProperty("client").GetString()}");
}

static void Print(CurlAnswer answer)
{
    string text = answer.ExitCode == 0 ? answer.StandardOutput : answer.StandardError;
    Console.WriteLine($"exitCode {answer.ExitCode}: {text.TrimEnd()}");
}

// Runs one operation of the server's oauth2 store and gives back its result.
async Task<JsonElement> RunOAuth2StoreAsync(string operation, Dictionary<string, string>? arguments = null)
{
    CallToolResult result = await surl.CallToolAsync("run_store_operation", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["store"] = "oauth2",
        ["operation"] = operation,
        ["arguments"] = arguments ?? [],
    });
    return result.StructuredContent!.Value.GetProperty("result");
}

// curl-mcp's curl tool takes curl's own command line; a nonzero exit code is a tool error.
async Task<CurlAnswer> RunCurlAsync(params string[] commandLine)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement root = answer.RootElement;
    return new CurlAnswer(
        root.GetProperty("exitCode").GetInt32(),
        ReadStreamText(root, "standardOutput"),
        ReadStreamText(root, "standardError"));
}

static string ReadStreamText(JsonElement root, string streamName) =>
    root.TryGetProperty(streamName, out JsonElement stream) && stream.ValueKind == JsonValueKind.Object
        ? stream.GetProperty("content").GetString() ?? ""
        : "";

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

record CurlAnswer(int ExitCode, string StandardOutput, string StandardError);
