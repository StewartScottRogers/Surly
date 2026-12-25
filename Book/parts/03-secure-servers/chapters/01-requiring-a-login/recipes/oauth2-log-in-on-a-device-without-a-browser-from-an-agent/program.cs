// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests a device login. It starts surl as the identity provider, leaves the device waiting
// in one curl tool call, and decides for the person through surl's oauth2 store.
// Run: dotnet run program.cs -- <scenario>
//   approve    approve the code for alice, then show who the token stands for
//   deny       deny the code
//   ignore     decide nothing, and let the device give up after 12 seconds
//   unknown    approve a code no device was given
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "approve";

// Both programs are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0" },
    ["arguments"] = new[]
    {
        "--cert", "server.pem", "--key", "server.key",
        "--user", "alice:secret",
        "--oauth2-public-client", "tv",
    },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello to the television\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

switch (scenario)
{
    case "approve":
        await ApproveAsync();
        break;
    case "deny":
        await DenyAsync();
        break;
    case "ignore":
        Print(await StartDevice(waitSeconds: 12));
        break;
    case "unknown":
        CallToolResult refused = await CallStoreAsync("approve_device", new() { ["user_code"] = "AAAA-AAAA" });
        Console.WriteLine($"tool error: {refused.IsError is true}");
        Console.WriteLine(refused.Content.OfType<TextContentBlock>().Single().Text);
        break;
    default:
        Console.WriteLine($"unknown scenario {scenario}");
        return 2;
}

return 0;

async Task ApproveAsync()
{
    Task<CurlAnswer> device = StartDevice(waitSeconds: 60);
    string userCode = await WaitForUserCodeAsync();
    await RunOAuth2StoreAsync("approve_device", new() { ["user_code"] = userCode, ["account"] = "alice" });
    Print(await device);

    JsonElement tokens = await RunOAuth2StoreAsync("list_tokens");
    JsonElement token = tokens.GetProperty("tokens").EnumerateArray().Single();
    Console.WriteLine($"token: {token.GetProperty("subject").GetString()}, for {token.GetProperty("client").GetString()}");
}

async Task DenyAsync()
{
    Task<CurlAnswer> device = StartDevice(waitSeconds: 60);
    string userCode = await WaitForUserCodeAsync();
    await RunOAuth2StoreAsync("deny_device", new() { ["user_code"] = userCode });
    Print(await device);
}

// This tool call answers when the login is over, so the agent keeps the task and goes on.
Task<CurlAnswer> StartDevice(int waitSeconds) =>
    RunCurlAsync(
        "-sS", "--max-time", $"{waitSeconds}",
        "--oauth2-device", $"{serverUrl}oauth2/token",
        "--oauth2-device-url", $"{serverUrl}oauth2/device",
        "--oauth2-client-id", "tv",
        "--oauth2-token-cache", "",
        "--cacert", "server.pem",
        $"{serverUrl}hello.txt");

// The server knows the user code as soon as the device does, before curl's tool call answers.
async Task<string> WaitForUserCodeAsync()
{
    for (int attempt = 0; attempt < 150; attempt++)
    {
        JsonElement listed = await RunOAuth2StoreAsync("list_device_codes");
        JsonElement[] deviceCodes = [.. listed.GetProperty("device_codes").EnumerateArray()];
        if (deviceCodes is [JsonElement deviceCode])
        {
            Console.WriteLine($"{deviceCode.GetProperty("client").GetString()}: {deviceCode.GetProperty("state").GetString()}");
            return deviceCode.GetProperty("user_code").GetString()!;
        }

        await Task.Delay(TimeSpan.FromMilliseconds(200));
    }

    throw new TimeoutException("The device asked for no code.");
}

static void Print(CurlAnswer device)
{
    string text = device.ExitCode == 0 ? device.StandardOutput : device.StandardError;
    string lastLine = text.TrimEnd().Split('\n')[^1];
    Console.WriteLine($"device: exitCode {device.ExitCode} {lastLine}");
}

// Runs one operation of the server's oauth2 store and gives back its result.
async Task<JsonElement> RunOAuth2StoreAsync(string operation, Dictionary<string, string>? arguments = null)
{
    CallToolResult result = await CallStoreAsync(operation, arguments ?? []);
    return result.StructuredContent!.Value.GetProperty("result");
}

async Task<CallToolResult> CallStoreAsync(string operation, Dictionary<string, string> arguments) =>
    await surl.CallToolAsync("run_store_operation", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["store"] = "oauth2",
        ["operation"] = operation,
        ["arguments"] = arguments,
    });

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
