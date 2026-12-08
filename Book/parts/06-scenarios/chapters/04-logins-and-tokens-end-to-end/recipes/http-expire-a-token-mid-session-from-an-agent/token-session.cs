// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests a client that keeps a Bearer token between calls: it starts a registry through
// surl-mcp, calls through curl-mcp, revokes every token between two calls, and checks the client
// sees 401, logs in again for a new token and retries once. Then it waits for the recorded logins.
// Run: dotnet run token-session.cs [-- <mode>]
//   (no argument)  two calls with a revocation between them
//   steady         two calls, no revocation
//   broken         a fault answers every API call 401, even after a new login
//   guess          the client starts with a stale token and a wrong password
//   endpoint       what the token endpoint answers, a call with no token, and a fixed token account
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args.Length > 0 ? args[0] : "";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The server: a registry over TLS with the certificate in this folder, whose token endpoint
// issues a new token at every login.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "oci://127.0.0.1:0" },
    ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key", "--user", "app:s3cret" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
var registryUrl = new Uri(startedServer.GetProperty("bound_urls")[0].GetString()!);
string baseUrl = $"https://127.0.0.1:{registryUrl.Port}/";

if (mode == "broken")
{
    await ToolAsync("add_fault", new() { ["fault"] = "error;scheme=oci;path=/v2/;reply=401 UNAUTHORIZED" });
}

if (mode == "endpoint")
{
    await ShowTheTokenEndpointAsync();
    return 0;
}

// The client under test keeps its token here: a stale one in guess mode.
bool isGuessing = mode == "guess";
string? keptToken = isGuessing ? "tok-from-yesterday" : null;
string password = isGuessing ? "guess" : "s3cret";
int loginCount = 0;

int exitCode = await CallApiAsync();
bool shouldCallTwice = mode is "" or "steady";
if (exitCode == 0 && shouldCallTwice)
{
    if (mode == "")
    {
        await ToolAsync("reset_server", new());
        Console.WriteLine("reset: every token revoked");
    }

    exitCode = await CallApiAsync();
}

await WaitForEveryLoginAsync();
await PrintRecordedLoginsAsync();
return exitCode;

// What the token endpoint answers, what a call with no token gets, and what becomes of a fixed token.
async Task ShowTheTokenEndpointAsync()
{
    string tokenAnswer = (await CurlAsync("-sf", "-u", "app:s3cret", baseUrl + "token?service=surl")).Output;
    using (JsonDocument answer = JsonDocument.Parse(tokenAnswer))
    {
        Console.WriteLine($"token endpoint: expires_in {answer.RootElement.GetProperty("expires_in")}");
    }

    string headers = (await CurlAsync("-s", "-D", "-", "-o", "api.out", baseUrl + "v2/")).Output;
    string[] headerLines = headers.Split('\n');
    string statusLine = headerLines[0].Trim();
    string challenge = headerLines
        .First(line => line.StartsWith("WWW-Authenticate:"))
        .Trim();
    Console.WriteLine($"no token: {statusLine}, {challenge}");

    string fixedTokenOutcome = await AddFixedTokenAccountAsync();
    Console.WriteLine($"add_account with an empty user: {fixedTokenOutcome}");
    string fixedTokenStatus = (await CurlAsync("-s", "--oauth2-bearer", "tok-2", "-o", "api.out", "-w", "%{http_code}", baseUrl + "v2/")).Output;
    Console.WriteLine($"the fixed token at the registry: {fixedTokenStatus}");
}

// A fixed Bearer token is an account with an empty user name; add_account adds one, and the
// registry, which takes only the tokens it issues, still refuses it.
async Task<string> AddFixedTokenAccountAsync()
{
    try
    {
        CallToolResult result = await surl.CallToolAsync("add_account", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["user"] = "",
            ["password"] = "tok-2",
        });
        return result.IsError == true ? "refused" : "added";
    }
    catch (McpException failure)
    {
        return $"refused, {failure.GetType().Name}";
    }
}

// The client: with no token it logs in for one; when the call is answered 401 it logs in again
// for a new token and retries once.
async Task<int> CallApiAsync()
{
    if (keptToken is null && !await LogInAsync())
    {
        return 1;
    }

    string status = await CallWithKeptTokenAsync();
    Console.WriteLine($"call: {status}");
    if (status != "401")
    {
        return status == "200" ? 0 : 1;
    }

    if (!await LogInAsync())
    {
        return 1;
    }

    string retryStatus = await CallWithKeptTokenAsync();
    Console.WriteLine($"retry: {retryStatus}");
    return retryStatus == "200" ? 0 : 1;
}

// GET /token with Basic (curl -u names no method); the token from the JSON answer.
async Task<bool> LogInAsync()
{
    loginCount++;
    (int curlExitCode, string output) = await CurlAsync("-sf", "-u", $"app:{password}", baseUrl + "token?service=surl");
    if (curlExitCode != 0)
    {
        Console.WriteLine($"login: curl exit {curlExitCode}");
        return false;
    }

    string? previousToken = keptToken;
    using JsonDocument answer = JsonDocument.Parse(output);
    keptToken = answer.RootElement.GetProperty("token").GetString();
    Console.WriteLine(DescribeLogin(previousToken, keptToken));
    return true;
}

string DescribeLogin(string? previousToken, string? newToken)
{
    if (previousToken is null)
    {
        return "login: token issued";
    }

    return previousToken == newToken ? "login: same token" : "login: new token";
}

// The API call with the kept token as a Bearer token: the status curl wrote.
async Task<string> CallWithKeptTokenAsync()
{
    (int _, string statusCode) = await CurlAsync("-s", "--oauth2-bearer", keptToken!, "-o", "api.out", "-w", "%{http_code}", baseUrl + "v2/");
    return statusCode;
}

// The logins the server judged: wait, at most 10 seconds each, for as many as were made.
async Task WaitForEveryLoginAsync()
{
    long lastSequence = 0;
    for (int loginNumber = 0; loginNumber < loginCount; loginNumber++)
    {
        JsonElement waited = await ToolAsync("wait_for_event", new()
        {
            ["kinds"] = new[] { "login_judged" },
            ["after_sequence"] = lastSequence,
            ["timeout_ms"] = 10_000,
        });
        lastSequence = waited.GetProperty("event").GetProperty("sequence").GetInt64();
    }
}

async Task PrintRecordedLoginsAsync()
{
    JsonElement recorded = await ToolAsync("get_events", new() { ["kinds"] = new[] { "login_judged" } });
    foreach (JsonElement login in recorded.GetProperty("events").EnumerateArray())
    {
        string verdict = login.GetProperty("is_accepted").GetBoolean() ? "accepted" : "refused";
        Console.WriteLine($"recorded: {login.GetProperty("account")} {login.GetProperty("mechanism")} {verdict}");
    }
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

// curl-mcp's curl tool, trusting server.pem: exit code and output.
async Task<(int ExitCode, string Output)> CurlAsync(params string[] requestArguments)
{
    string[] curlArguments = ["--cacert", "server.pem", .. requestArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments,
    });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    int curlExitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    JsonElement standardOutput = answer.RootElement.GetProperty("standardOutput");
    bool hasOutput = standardOutput.ValueKind == JsonValueKind.Object;
    string output = hasOutput ? standardOutput.GetProperty("content").GetString() ?? "" : "";
    return (curlExitCode, output);
}

// A surl-mcp tool on this server; its structured answer.
async Task<JsonElement> ToolAsync(string name, Dictionary<string, object?> toolArguments)
{
    toolArguments["server_id"] = serverId;
    CallToolResult result = await surl.CallToolAsync(name, toolArguments);
    if (result.IsError == true)
    {
        throw new InvalidOperationException($"{name}: {result.Content.OfType<TextContentBlock>().First().Text}");
    }

    return result.StructuredContent!.Value;
}
