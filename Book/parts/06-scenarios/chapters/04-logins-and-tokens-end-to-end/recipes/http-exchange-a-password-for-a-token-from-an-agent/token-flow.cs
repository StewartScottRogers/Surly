// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests a client's login flow: it starts an HTTPS server through surl-mcp, logs in with
// Basic through curl-mcp to fetch a token, calls the API with it as a Bearer token, and reads
// back the logins the server judged.
// Run: dotnet run token-flow.cs [-- <password> [<token>]]
//   (no argument)  the right password, and the token the login hands back
//   <password>     log in with this password instead
//   <token>        call the API with this token instead of the one handed back
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string password = args.Length > 0 ? args[0] : "s3cret";
string? tokenOverride = args.Length > 1 ? args[1] : null;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The server: HTTPS with the certificate in this folder, one password account, one Bearer
// token (the empty user name), and the token as a file.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0" },
    ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key", "--user", "app:s3cret", "--user", ":tok-7f3a9c" },
    ["files"] = new Dictionary<string, string>
    {
        ["token.txt"] = "tok-7f3a9c\n",
        ["api/orders.json"] = "[{\"id\":1,\"total\":40}]\n",
    },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

int exitCode = await RunLoginFlowAsync();
await PrintRecordedLoginsAsync();
return exitCode;

// Step 1 logs in with Basic (curl -u names no method) and reads the token from the body;
// step 2 calls the API with that token as a Bearer token.
async Task<int> RunLoginFlowAsync()
{
    (int loginExitCode, string issuedToken) = await CurlAsync("-u", $"app:{password}", serverUrl + "token.txt");
    Console.WriteLine($"login: curl exit {loginExitCode}");
    if (loginExitCode != 0)
    {
        return 1;
    }

    string bearerToken = tokenOverride ?? issuedToken.TrimEnd();
    (int apiExitCode, string orders) = await CurlAsync("--oauth2-bearer", bearerToken, serverUrl + "api/orders.json");
    Console.WriteLine($"api: curl exit {apiExitCode} {orders.TrimEnd()}".TrimEnd());
    bool didApiCallSucceed = apiExitCode == 0;
    return didApiCallSucceed ? 0 : 1;
}

// What the server recorded: every login it judged, in order.
async Task PrintRecordedLoginsAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    JsonElement loginEvents = recorded.StructuredContent!.Value.GetProperty("events");
    foreach (JsonElement login in loginEvents.EnumerateArray())
    {
        string verdict = login.GetProperty("is_accepted").GetBoolean() ? "accepted" : "refused";
        Console.WriteLine($"recorded: {login.GetProperty("mechanism")} {login.GetProperty("account")} {verdict}");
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

// curl-mcp's curl tool over HTTPS, trusting server.pem, failing on an error status: exit code and output.
async Task<(int ExitCode, string Output)> CurlAsync(params string[] requestArguments)
{
    string[] curlArguments = ["-sf", "--cacert", "server.pem", .. requestArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments,
    });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    int curlExitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    string output = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString() ?? "";
    return (curlExitCode, output);
}
