// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent makes a surl-mcp server refuse one account's logins, runs curl with a retry option
// through curl-mcp, and counts from the server's events how many times the client tried.
// Run: dotnet run login-once.cs [-- careful|hammering|lifted]
//   careful    curl -f --retry 3 (the default)
//   hammering  curl -f --retry 3 --retry-all-errors
//   lifted     the careful client after remove_fault
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args.Length > 0 ? args[0] : "careful";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One server, two accounts, one file.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--user", "app:s3cret", "--user", "other:o-secret" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string fileUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

string faultId = await RefuseEveryLoginOfAppAsync();
Console.WriteLine($"add_fault: {faultId}");
if (mode == "lifted")
{
    await surl.CallToolAsync("remove_fault", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["fault_id"] = faultId,
    });
    Console.WriteLine($"remove_fault: {faultId}");
}

// The client under test: curl with --retry, and for the hammering client --retry-all-errors.
string[] carefulRetry = ["--retry", "3", "--retry-delay", "1"];
string[] retryArguments = mode == "hammering" ? [.. carefulRetry, "--retry-all-errors"] : carefulRetry;
Console.WriteLine($"app: {await FetchAsync("app:s3cret", retryArguments)}");
Console.WriteLine($"other: {await FetchAsync("other:o-secret", retryArguments)}");

await PrintWhatTheServerSawAsync();
return 0;

// The rule: every login of app is refused, whatever its password.
async Task<string> RefuseEveryLoginOfAppAsync()
{
    CallToolResult added = await surl.CallToolAsync("add_fault", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["fault"] = "refuse-login;account=app",
    });
    return added.StructuredContent!.Value.GetProperty("fault_id").GetString()!;
}

// What the server saw: every login it judged for app, and how many the rule refused.
async Task PrintWhatTheServerSawAsync()
{
    CallToolResult found = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
        ["account"] = "app",
    });
    List<JsonElement> appLogins = found.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .ToList();
    int refusedByTheRule = appLogins.Count(login => login.GetProperty("is_refused_by_fault").GetBoolean());
    Console.WriteLine($"logins judged for app: {appLogins.Count}, refused by the rule: {refusedByTheRule}");
}

// curl-mcp's curl tool: -f makes a 401 exit 22; -w prints the status and the retries made.
async Task<string> FetchAsync(string login, string[] retryOptions)
{
    string[] curlArguments = ["-sS", "-f", "--digest", "-u", login, "-o", "hello.out", "-w", "%{http_code} %{num_retries}", .. retryOptions, fileUrl];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments,
    });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    string statusAndRetries = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;
    int curlExitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    return $"{statusAndRetries}, exit {curlExitCode}";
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
