// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a surl-mcp SFTP server with one authorized key file per deploy user and logs in
// as each through curl-mcp. The keys come from setup: in recipe.yml: host_key, deploy_a, deploy_a2
// and deploy_b, each with a .pub half, and a_keys, two lines.
// Run: dotnet run keys.cs [-- own-key|second-user|a-key-as-b|b-key-as-a|second-key|second-key-as-b|unknown-user|events]
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "own-key";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it, and the key
// files lie in it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement server = await StartServerAsync(surl);
string serverId = server.GetProperty("server_id").GetString()!;
string fileUrl = server.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

switch (scenario)
{
    case "own-key":
        Console.Write(await LogInAsync(curl, fileUrl, "deploy-a", "deploy_a"));
        break;
    case "second-user":
        Console.Write(await LogInAsync(curl, fileUrl, "deploy-b", "deploy_b"));
        break;
    case "a-key-as-b":
        Console.Write(await LogInAsync(curl, fileUrl, "deploy-b", "deploy_a"));
        break;
    case "b-key-as-a":
        Console.Write(await LogInAsync(curl, fileUrl, "deploy-a", "deploy_b"));
        break;
    case "second-key":
        Console.Write(await LogInAsync(curl, fileUrl, "deploy-a", "deploy_a2"));
        break;
    case "second-key-as-b":
        Console.Write(await LogInAsync(curl, fileUrl, "deploy-b", "deploy_a2"));
        break;
    case "unknown-user":
        Console.Write(await LogInAsync(curl, fileUrl, "deploy-c", "deploy_a"));
        break;
    case "events":
        await LogInAsync(curl, fileUrl, "deploy-a", "deploy_a");
        await LogInAsync(curl, fileUrl, "deploy-b", "deploy_a");
        await ShowLoginsPerUserAsync(surl, serverId);
        break;
}

return 0;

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

// One server, two deploy users: deploy-a has the two keys in a_keys, deploy-b the one in deploy_b.pub.
static async Task<JsonElement> StartServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "sftp://127.0.0.1:0" },
        ["arguments"] = new[]
        {
            "--hostkey", "host_key",
            "--authorized-keys", "deploy-a:a_keys",
            "--authorized-keys", "deploy-b:deploy_b.pub",
        },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    return started.StructuredContent!.Value;
}

// curl-mcp's curl tool: a key login as user. -k skips the host key check, as in the console recipe.
// The answer is the exit code, then the file or curl's message.
static async Task<string> LogInAsync(McpClient curl, string fileUrl, string user, string keyFile)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-S", "-k", "-u", user + ":", "--key", keyFile, "--pubkey", keyFile + ".pub", fileUrl },
    });
    using JsonDocument answer = ReadJsonAnswer(result);
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    bool wasFetched = exitCode == 0;
    string outputName = wasFetched ? "standardOutput" : "standardError";
    string? outputText = answer.RootElement.GetProperty(outputName).GetProperty("content").GetString();
    return $"{user}, {keyFile}: exit code {exitCode}\n{outputText}";
}

static async Task ShowLoginsPerUserAsync(McpClient surl, string serverId)
{
    CallToolResult result = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    List<JsonElement> judgedLogins = result.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .ToList();

    foreach (string user in new[] { "deploy-a", "deploy-b" })
    {
        List<JsonElement> loginsOfUser = judgedLogins
            .Where(login => login.GetProperty("account").GetString() == user)
            .ToList();
        string acceptingMechanisms = string.Join(", ", loginsOfUser
            .Where(login => IsAccepted(login))
            .Select(login => login.GetProperty("mechanism").GetString()));
        bool hasRefusedLogins = loginsOfUser.Any(login => !IsAccepted(login));
        Console.WriteLine($"{user}: accepted by [{acceptingMechanisms}], refused logins: {hasRefusedLogins}");
    }
}

static bool IsAccepted(JsonElement login) => login.GetProperty("is_accepted").GetBoolean();

static JsonDocument ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText);
}
