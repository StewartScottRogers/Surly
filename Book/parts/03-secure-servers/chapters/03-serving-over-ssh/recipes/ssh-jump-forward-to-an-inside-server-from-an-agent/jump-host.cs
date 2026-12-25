// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs an SSH jump host with surl-mcp, fetches from the server behind it with curl-mcp, and
// reads from the jump host's events what was forwarded and what was refused.
// Run: dotnet run jump-host.cs -- <case>
//   forward       fetch from the inside server through the jump host (the default)
//   elsewhere     ask for a server outside the jump host's loopback addresses
//   listed        name a server elsewhere, with surl-mcp started so that it may, and ask for it
//   not-yours     name that server on a surl-mcp started without --allow-non-loopback
//   off           the same as forward, on a jump host without --allow-tcp-forwarding
//   wrong-login   the wrong password for the jump host
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "forward";

// Forwarding beyond this machine is for whoever starts surl-mcp to allow, not for the agent.
string workingFolder = Directory.GetCurrentDirectory();
string[] surlHostArguments = scenario is "listed" ? ["--allow-non-loopback"] : [];
await using McpClient surl = await StartHostAsync("surl-mcp", surlHostArguments, "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", [], "CURL_MCP_ROOT", workingFolder);

var insideFiles = new Dictionary<string, string> { ["hello.txt"] = "hello from the inside\n" };
CallToolResult insideStart = await StartServerAsync(surl, "http://127.0.0.1:0", [], insideFiles);
JsonElement insideServer = insideStart.StructuredContent!.Value;

string[] forwardingArguments = scenario switch
{
    "off" => [],
    "listed" or "not-yours" => ["--allow-tcp-forwarding", "--tcp-forwarding-destination", "files.test:80", "--tcp-forwarding-destination", "192.0.2.10:80"],
    _ => ["--allow-tcp-forwarding"],
};
string[] jumpArguments = ["--hostkey", "jump_key", "--user", "alice:s3cret", .. forwardingArguments];
CallToolResult jumpStart = await StartServerAsync(surl, "sftp://127.0.0.1:0", jumpArguments, []);
if (jumpStart.IsError == true)
{
    Console.WriteLine($"not started: {jumpStart.Content.OfType<TextContentBlock>().First().Text}");
    return 1;
}

JsonElement jumpHost = jumpStart.StructuredContent!.Value;

string insideUrl = scenario switch
{
    "elsewhere" => "http://192.0.2.11/",
    "listed" => "http://files.test/",
    _ => BoundUrlOf(insideServer) + "hello.txt",
};
string password = scenario is "wrong-login" ? "guess" : "s3cret";
int jumpPort = new Uri(BoundUrlOf(jumpHost)).Port;
WriteKnownHostsFile(jumpPort);

CallToolResult fetched = await curl.CallToolAsync("curl", new Dictionary<string, object?>
{
    ["args"] = new[] { "-sS", "--knownhosts", "known_hosts", "--ssh-jump", $"alice:{password}@127.0.0.1:{jumpPort}", insideUrl },
});
PrintAnswer(fetched);
await PrintForwardingAsync(surl, jumpHost, new Uri(BoundUrlOf(insideServer)).Authority);
return fetched.IsError == true ? 1 : 0;

static async Task<McpClient> StartHostAsync(
    string command, string[] hostArguments, string rootVariable, string rootFolder)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        Arguments = hostArguments,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

static async Task<CallToolResult> StartServerAsync(
    McpClient surl, string listenUrl, string[] serverArguments, Dictionary<string, string> files)
{
    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { listenUrl },
        ["arguments"] = serverArguments,
        ["files"] = files,
    });
}

static string BoundUrlOf(JsonElement server) => server.GetProperty("bound_urls")[0].GetString()!;

// One line in OpenSSH's form: [address]:port, then the type and key from jump_key.pub.
static void WriteKnownHostsFile(int jumpPort)
{
    string[] typeAndKey = File.ReadAllText("jump_key.pub").Split(' ');
    File.WriteAllText("known_hosts", $"[127.0.0.1]:{jumpPort} {typeAndKey[0]} {typeAndKey[1]}\n");
}

static void PrintAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    JsonElement failure = answer.GetProperty("failure");
    if (failure.ValueKind is not JsonValueKind.Null)
    {
        Console.WriteLine($"failure: {failure.GetProperty("kind")} {failure.GetProperty("exitCode")}");
        return;
    }

    Console.Write(answer.GetProperty("standardOutput").GetProperty("content").GetString());
}

// Waits for the connection to end, so that every event of it is there to read.
static async Task PrintForwardingAsync(McpClient surl, JsonElement jumpHost, string insideAddress)
{
    string serverId = jumpHost.GetProperty("server_id").GetString()!;
    await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["timeout_ms"] = 5000,
    });
    CallToolResult found = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "ssh_forwarded_channel" },
    });
    List<JsonElement> channels = found.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .ToList();
    if (channels.Count == 0)
    {
        Console.WriteLine("no channel was considered");
        return;
    }

    foreach (JsonElement channel in channels)
    {
        string target = channel.GetProperty("target").GetString()!.Replace(insideAddress, "the inside server");
        bool hasReason = channel.TryGetProperty("reason_code", out JsonElement reasonCode);
        string reason = hasReason ? $", reason {reasonCode}" : "";
        Console.WriteLine($"{channel.GetProperty("account")} to {target}: {channel.GetProperty("phase")}{reason}");
    }
}
