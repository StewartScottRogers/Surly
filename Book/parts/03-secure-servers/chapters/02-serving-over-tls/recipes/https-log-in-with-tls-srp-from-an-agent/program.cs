// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs a TLS-SRP test server with surl-mcp: one account and no certificate, accounts changed
// while it runs, and curl-mcp's curl tool trying to log in.
// Run: dotnet run program.cs -- <scenario>
//   fetch     the curl tool with --tlsauthtype SRP, --tlsuser and --tlspassword fetches hello.txt
//   accounts  add, change and remove TLS-SRP accounts while the server runs
//   not-srp   the same calls on a server started with --self-signed instead
//   tls13     TLS-SRP with --tlsv1.3
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];

string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0" },
    ["arguments"] = ServerArgumentsFor(scenario),
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement server = started.StructuredContent!.Value;
if (started.IsError == true)
{
    return ReportRefusedStart(server);
}

string serverId = server.GetProperty("server_id").GetString()!;
string baseUrl = server.GetProperty("bound_urls")[0].GetString()!;

if (scenario == "fetch")
{
    await FetchWithTlsSrpAsync(curl, baseUrl + "hello.txt");
    await ReportEndedExchangeAsync(surl, serverId);
    return 1;
}

await ChangeAccountAsync("add device-2", "add_tls_srp_account", "device-2", "an0ther");
await ChangeAccountAsync("add device-2 again", "add_tls_srp_account", "device-2", "other");
await ChangeAccountAsync("set device's password", "set_tls_srp_account_password", "device", "n3w-secret");
await ChangeAccountAsync("set nobody's password", "set_tls_srp_account_password", "nobody", "n3w-secret");
await ChangeAccountAsync("remove device", "remove_tls_srp_account", "device");
await ChangeAccountAsync("remove device again", "remove_tls_srp_account", "device");
return 0;

// Each TLS-SRP account tool answers the user on success, or a tool error with a reason.
async Task ChangeAccountAsync(string description, string toolName, string user, string? password = null)
{
    var fields = new Dictionary<string, object?> { ["server_id"] = serverId, ["user"] = user };
    if (password is not null)
    {
        fields["password"] = password;
    }

    CallToolResult result = await surl.CallToolAsync(toolName, fields);
    string errorMarker = result.IsError == true ? "tool error: " : "";
    Console.WriteLine($"{description}: {errorMarker}{TextOf(result)}");
}

static async Task<McpClient> StartHostAsync(string command, string rootVariable, string rootFolder)
{
    // The root variable confines the host to this folder.
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

static string[] ServerArgumentsFor(string scenario)
{
    // --tlsuser with --tlspassword is one account and implies --tlsauthtype SRP; no certificate.
    return scenario switch
    {
        "not-srp" => ["--self-signed"],
        "tls13" => ["--tlsuser", "device", "--tlspassword", "s3cret", "--tlsv1.3"],
        _ => ["--tlsuser", "device", "--tlspassword", "s3cret"],
    };
}

static int ReportRefusedStart(JsonElement refusal)
{
    JsonElement exitCode = refusal.GetProperty("exit_code");
    Console.WriteLine($"exit_code: {exitCode} ({refusal.GetProperty("exit_code_name")})");
    Console.WriteLine(refusal.GetProperty("lines")[0].GetString());
    return exitCode.GetInt32();
}

static async Task FetchWithTlsSrpAsync(McpClient curl, string url)
{
    // -k because there is no certificate to verify.
    string[] curlArguments = ["-k", "--tlsauthtype", "SRP", "--tlsuser", "device", "--tlspassword", "s3cret", url];
    CallToolResult fetched = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = JsonDocument.Parse(TextOf(fetched)).RootElement;
    bool isToolError = fetched.IsError == true;
    Console.WriteLine($"exitCode {answer.GetProperty("exitCode")}, tool error: {isToolError}");

    string standardError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
    IEnumerable<string> tlsWarningsAndErrors = standardError
        .Split('\n')
        .Where(IsTlsWarningOrCurlError)
        .Select(line => line.TrimEnd('\r'));
    foreach (string line in tlsWarningsAndErrors)
    {
        Console.WriteLine(line);
    }
}

static bool IsTlsWarningOrCurlError(string line) =>
    line.StartsWith("Warning: --tls") || line.StartsWith("curl: (");

static async Task ReportEndedExchangeAsync(McpClient surl, string serverId)
{
    CallToolResult ended = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 5000,
    });
    JsonElement endedExchange = ended.StructuredContent!.Value.GetProperty("event");
    Console.WriteLine($"server: exchange ended, {endedExchange.GetProperty("received_byte_count")} bytes received");
}

static string TextOf(CallToolResult result) =>
    result.Content.OfType<TextContentBlock>().Single().Text;
