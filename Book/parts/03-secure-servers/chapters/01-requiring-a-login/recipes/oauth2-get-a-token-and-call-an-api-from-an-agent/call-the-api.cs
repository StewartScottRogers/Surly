// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent calls an API that wants an OAuth 2.0 Bearer token, through curl-mcp's curl tool, and
// lets curl get the token itself: by the client credentials grant with --oauth2-client-credentials,
// or by the device grant with --oauth2-device. The API is a surl server the agent starts through
// surl-mcp, holding one token; the token endpoint is token-server.py, the stand-in on the port given.
// Run: dotnet run call-the-api.cs -- <case> <port of token-server.py>
//   fetch            get a token by client credentials and call the API (the solution)
//   what-is-sent     the token request the stand-in saw, and how surl judged the token
//   cached           two calls with one token cache: how many tokens were handed out
//   cache-outside    a token cache outside the folder curl-mcp is confined to
//   wrong-secret     a client secret the token endpoint refuses
//   device           get a token by the device grant and call the API
//   device-sign-in   whether the answer carries the sign-in instructions for the person
//   device-expired   a device code that runs out before the person signs in
//   transfer         curl-mcp's transfer tool, which has no OAuth 2.0 field
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string ApiToken = "t0ken-from-the-server";
const string SignInLine = "To sign in, open https://login.example/device and enter the code WDJB-MJHT";

string scenario = args[0];
int tokenServerPort = int.Parse(args[1]);
string tokenServerUrl = $"http://127.0.0.1:{tokenServerPort}";
string tokenEndpoint = $"{tokenServerUrl}/token";
string deviceEndpoint = $"{tokenServerUrl}/device";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The API: surl over HTTPS, holding one token; --user with an empty name makes its password a Bearer token.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0" },
    ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key", "--user", $":{ApiToken}" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from the API\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string apiFileUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

// Empty the stand-in's count of tokens handed out, so each scenario counts only its own.
await ReadTokenServerAsync("/grants");

switch (scenario)
{
    case "fetch":
        PrintAnswer(await CallWithClientCredentialsAsync("s3cret", tokenCache: "tokens"));
        break;
    case "what-is-sent":
        await ShowWhatIsSentAsync();
        break;
    case "cached":
        await ShowOneTokenForTwoCallsAsync();
        break;
    case "cache-outside":
        PrintAnswer(await CallWithClientCredentialsAsync("s3cret", tokenCache: "../tokens"));
        break;
    case "wrong-secret":
        PrintAnswer(await CallWithClientCredentialsAsync("wrong", tokenCache: ""));
        Console.WriteLine($"requests the API received: {await CountApiExchangesAsync()}");
        break;
    case "device":
        PrintAnswer(await CallWithDeviceGrantAsync("tv"));
        break;
    case "device-sign-in":
        await ShowWhetherSignInLineArrivesAsync();
        break;
    case "device-expired":
        PrintAnswer(await CallWithDeviceGrantAsync("tv-nobody"));
        break;
    case "transfer":
        await ShowTransferAsync();
        break;
    default:
        Console.WriteLine($"unknown case {scenario}");
        return 2;
}

return 0;

// The client credentials grant: the token endpoint, the client's ID and secret, and the cache folder.
async Task<CurlAnswer> CallWithClientCredentialsAsync(string clientSecret, string tokenCache)
{
    return await RunCurlAsync([
        "-sS",
        "--oauth2-client-credentials", tokenEndpoint,
        "--oauth2-client-id", "app",
        "--oauth2-client-secret", clientSecret,
        "--oauth2-token-cache", tokenCache,
        "--cacert", "server.pem",
        apiFileUrl]);
}

// The device grant: a public client with no secret, the device authorization endpoint and the
// token endpoint it polls; no cache, so every call runs the grant.
async Task<CurlAnswer> CallWithDeviceGrantAsync(string clientId)
{
    return await RunCurlAsync([
        "-sS",
        "--oauth2-device", tokenEndpoint,
        "--oauth2-device-url", deviceEndpoint,
        "--oauth2-client-id", clientId,
        "--oauth2-token-cache", "",
        "--cacert", "server.pem",
        apiFileUrl]);
}

// The stand-in's /last shows the token request; surl-mcp's login_judged events show how surl took the token.
async Task ShowWhatIsSentAsync()
{
    await CallWithClientCredentialsAsync("s3cret", tokenCache: "");
    Console.Write(await ReadTokenServerAsync("/last"));

    CallToolResult result = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    JsonElement loginEvents = result.StructuredContent!.Value.GetProperty("events");
    foreach (JsonElement loginEvent in loginEvents.EnumerateArray())
    {
        string mechanism = loginEvent.GetProperty("mechanism").GetString()!;
        bool isAccepted = loginEvent.GetProperty("is_accepted").GetBoolean();
        string verdict = isAccepted ? "accepted" : "refused";
        Console.WriteLine($"{mechanism}: {verdict}");
    }
}

async Task ShowOneTokenForTwoCallsAsync()
{
    PrintAnswer(await CallWithClientCredentialsAsync("s3cret", tokenCache: "kept"));
    PrintAnswer(await CallWithClientCredentialsAsync("s3cret", tokenCache: "kept"));
    Console.Write($"tokens handed out: {await ReadTokenServerAsync("/grants")}");
}

// ADR-1045 sends the instructions to curl's standard error, which the curl tool answers as standardError.
async Task ShowWhetherSignInLineArrivesAsync()
{
    CurlAnswer answer = await CallWithDeviceGrantAsync("tv");
    bool hasSignInLine = answer.StandardError
        .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
        .Contains(SignInLine);
    Console.WriteLine($"exitCode {answer.ExitCode}, sign-in line in standardError: {YesOrNo(hasSignInLine)}");
}

async Task<int> CountApiExchangesAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
    });
    return result.StructuredContent!.Value.GetProperty("exchanges").GetArrayLength();
}

// transfer has no field for a flow, so it sends no token: surl's 401 is an answer, not a tool error.
async Task ShowTransferAsync()
{
    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = apiFileUrl,
        ["caFile"] = "server.pem",
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    int statusCode = answer.RootElement.GetProperty("statusCode").GetInt32();
    Console.WriteLine($"{statusCode}, tool error {YesOrNo(result.IsError is true)}");
}

// The stand-in's own addresses, /grants and /last, through the curl tool.
async Task<string> ReadTokenServerAsync(string path)
{
    CurlAnswer answer = await RunCurlAsync(["-s", tokenServerUrl + path]);
    return answer.StandardOutput;
}

static void PrintAnswer(CurlAnswer answer)
{
    if (answer.ExitCode is null)
    {
        Console.WriteLine($"curl not run, tool error {YesOrNo(answer.IsError)}, failure {answer.FailureKind}");
        Console.WriteLine(answer.FailureText);
        return;
    }

    Console.WriteLine($"exitCode {answer.ExitCode}, tool error {YesOrNo(answer.IsError)}");
    Console.Write(answer.StandardOutput);
    foreach (string errorLine in answer.StandardError.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
    {
        Console.WriteLine($"standardError: {errorLine}");
    }
}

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

// curl-mcp's curl tool takes curl's own command line and answers exitCode, standardOutput and
// standardError; a nonzero exit code is a tool error. A call refused before curl runs answers
// no exit code, only failure, with its kind and text.
async Task<CurlAnswer> RunCurlAsync(List<string> commandLine)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    JsonElement root = answer.RootElement;
    JsonElement exitCode = root.GetProperty("exitCode");
    bool hasFailure = root.TryGetProperty("failure", out JsonElement failure) && failure.ValueKind == JsonValueKind.Object;
    return new CurlAnswer(
        exitCode.ValueKind == JsonValueKind.Number ? exitCode.GetInt32() : null,
        ReadStreamText(root, "standardOutput"),
        ReadStreamText(root, "standardError"),
        result.IsError is true,
        hasFailure ? failure.GetProperty("kind").GetString() : null,
        hasFailure ? failure.GetProperty("text").GetString() : null);
}

static string ReadStreamText(JsonElement root, string streamName) =>
    root.TryGetProperty(streamName, out JsonElement stream) && stream.ValueKind == JsonValueKind.Object
        ? stream.GetProperty("content").GetString() ?? ""
        : "";

static string YesOrNo(bool isTrue) => isTrue ? "yes" : "no";

record CurlAnswer(int? ExitCode, string StandardOutput, string StandardError, bool IsError, string? FailureKind, string? FailureText);
