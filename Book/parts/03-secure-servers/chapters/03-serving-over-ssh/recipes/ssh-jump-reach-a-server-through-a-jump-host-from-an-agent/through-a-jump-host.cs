// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches a file through an SSH jump host with curl-mcp's curl tool and --ssh-jump.
// A surl-mcp SFTP server plays the bastion and a surl-mcp HTTP server the host behind it.
// Run: dotnet run through-a-jump-host.cs -- <scenario>
//   jump            trust the bastion's key, log in, ask it to reach the inside server (the default)
//   stranger        the same, with no known-hosts file for the bastion
//   wrong-password  the same, with the bastion's key trusted and a wrong password
//   no-user         --ssh-jump with no user before the host
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "jump";

// curl checks the jump host's key against .ssh/known_hosts under HOME, so curl-mcp is started
// with HOME set to a folder of its own: jumper, which trusts the bastion, or stranger, which is empty.
string workingFolder = Directory.GetCurrentDirectory();
string homeFolder = Path.Combine(workingFolder, scenario == "stranger" ? "stranger" : "jumper");
Directory.CreateDirectory(homeFolder);

await using McpClient surl = await StartHostAsync("surl-mcp", new() { ["SURL_MCP_ROOT"] = workingFolder });
await using McpClient curl = await StartHostAsync("curl-mcp", new()
{
    ["CURL_MCP_ROOT"] = workingFolder,
    ["HOME"] = homeFolder,
});

// The bastion: SFTP with a kept host key and one account. The inside server: HTTP with one file.
string[] bastionArguments = ["--hostkey", "host_key", "--user", "alice:s3cret"];
JsonElement bastion = await StartServerAsync(surl, "sftp://127.0.0.1:0", bastionArguments, []);
var insideFiles = new Dictionary<string, string> { ["hello.txt"] = "hello from the inside\n" };
JsonElement inside = await StartServerAsync(surl, "http://127.0.0.1:0", [], insideFiles);

int bastionPort = new Uri(BoundUrl(bastion)).Port;
string fileUrl = BoundUrl(inside) + "hello.txt";
if (scenario != "stranger")
{
    TrustBastionKey(homeFolder, bastionPort);
}

string password = scenario == "wrong-password" ? "wrong" : "s3cret";
string jumpHost = scenario == "no-user"
    ? $"127.0.0.1:{bastionPort}"
    : $"alice:{password}@127.0.0.1:{bastionPort}";
CallToolResult jumped = await RunCurlAsync(curl, "-sS", "--ssh-jump", jumpHost, fileUrl);
Console.WriteLine("through the jump host:");
PrintCurlAnswer(jumped);

await PrintBastionLoginsAsync(surl, ServerId(bastion));
await PrintRequestCountAsync(surl, ServerId(inside));

CallToolResult direct = await RunCurlAsync(curl, "-sS", fileUrl);
Console.WriteLine("directly:");
PrintCurlAnswer(direct);
return jumped.IsError == true ? 1 : 0;

static async Task<McpClient> StartHostAsync(string command, Dictionary<string, string?> environment)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = environment,
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

static async Task<JsonElement> StartServerAsync(
    McpClient surl, string listenUrl, string[] serverArguments, Dictionary<string, string> files)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { listenUrl },
        ["arguments"] = serverArguments,
        ["files"] = files,
    });
    return started.StructuredContent!.Value.Clone();
}

static string BoundUrl(JsonElement server) => server.GetProperty("bound_urls")[0].GetString()!;

static string ServerId(JsonElement server) => server.GetProperty("server_id").GetString()!;

// One known-hosts line: the bastion in OpenSSH's [host]:port form, then host_key.pub's type and key.
static void TrustBastionKey(string homeFolder, int bastionPort)
{
    string[] publicKeyFields = File.ReadAllText("host_key.pub").Split(' ');
    string knownHostsLine = $"[127.0.0.1]:{bastionPort} {publicKeyFields[0]} {publicKeyFields[1]}\n";
    string sshFolder = Path.Combine(homeFolder, ".ssh");
    Directory.CreateDirectory(sshFolder);
    File.WriteAllText(Path.Combine(sshFolder, "known_hosts"), knownHostsLine);
}

static async Task<CallToolResult> RunCurlAsync(McpClient curl, params string[] curlArguments)
{
    return await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
}

// The file curl fetched, or the failure's kind, curl's exit code and curl's first error line.
static void PrintCurlAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    JsonElement failure = answer.GetProperty("failure");
    bool hasFailed = failure.ValueKind is not JsonValueKind.Null;
    if (hasFailed)
    {
        string standardError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
        string firstErrorLine = standardError.Split('\n')[0].TrimEnd('\r');
        Console.WriteLine($"failure: {failure.GetProperty("kind")} {failure.GetProperty("exitCode")}");
        Console.WriteLine(firstErrorLine);
    }
    else
    {
        Console.Write(answer.GetProperty("standardOutput").GetProperty("content").GetString());
    }

    Console.WriteLine($"tool error: {(result.IsError == true ? "yes" : "no")}");
}

// The bastion's side: once its connection has ended, every login it judged, and the verdict.
static async Task PrintBastionLoginsAsync(McpClient surl, string bastionId)
{
    await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = bastionId,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 5000,
    });
    CallToolResult judged = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = bastionId,
        ["kinds"] = new[] { "login_judged" },
    });
    JsonElement logins = judged.StructuredContent!.Value.GetProperty("events");
    Console.WriteLine($"bastion logins judged: {logins.GetArrayLength()}");
    foreach (JsonElement login in logins.EnumerateArray())
    {
        Console.WriteLine($"login_judged: {login.GetProperty("account")} is_accepted {login.GetProperty("is_accepted").GetRawText()}");
    }
}

// The inside server's side: how many requests reached it through the jump host.
static async Task PrintRequestCountAsync(McpClient surl, string insideId)
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = insideId,
        ["after_exchange_id"] = 0,
    });
    int requestCount = recorded.StructuredContent!.Value.GetProperty("exchanges").GetArrayLength();
    Console.WriteLine($"inside server requests: {requestCount}");
}
