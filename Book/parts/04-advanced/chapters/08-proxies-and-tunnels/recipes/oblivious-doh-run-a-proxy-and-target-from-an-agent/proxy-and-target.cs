// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs an Oblivious DNS over HTTPS proxy and target as two surl-mcp servers, has curl-mcp
// fetch a file by a name only the target knows, and asks surl-mcp what each half learned.
// Run: dotnet run proxy-and-target.cs -- <scenario>
//   look-up       fetch by name and read both halves' events (the default)
//   not-in-zone   a name the zone does not hold, then the zone gains it with add_dns_zone
//   strict-proxy  the proxy checks the target's certificate, as it does unless told otherwise
//   no-https      a target on a DNS listener that does not serve HTTPS
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string Zone = """
    $TTL 60
    @    IN SOA ns.example.test. host.example.test. 1 7200 3600 1209600 300
    @    IN NS  ns.example.test.
    ns   IN A   127.0.0.1
    api  IN A   127.0.0.1

    """;

string scenario = args.Length > 0 ? args[0] : "look-up";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

if (scenario == "no-https")
{
    CallToolResult refused = await CallStartServerAsync("dns://127.0.0.1:0", ["--odoh-target"]);
    JsonElement refusal = refused.StructuredContent!.Value;
    Console.WriteLine($"start_server refused: {refusal.GetProperty("exit_code")} {refusal.GetProperty("exit_code_name")}");
    Console.WriteLine(refusal.GetProperty("lines")[0].GetString());
    return 1;
}

string[] overHttps = ["--dns-transport", "https", "--self-signed"];
string[] proxyArguments = scenario == "strict-proxy"
    ? [.. overHttps, "--odoh-proxy"]
    : [.. overHttps, "--odoh-proxy", "--odoh-proxy-insecure"];
RunningServer target = await StartServerAsync("dns://127.0.0.1:0", [.. overHttps, "--odoh-target"]);
RunningServer proxy = await StartServerAsync("dns://127.0.0.1:0", proxyArguments);
RunningServer service = await StartServerAsync("http://127.0.0.1:0", []);
await AddZoneAsync("example.test", Zone);

switch (scenario)
{
    case "not-in-zone":
        await FetchByNameAsync("api.other.test");
        await AddZoneAsync("other.test", Zone.Replace("example.test", "other.test"));
        await FetchByNameAsync("api.other.test");
        break;
    case "strict-proxy":
        await FetchByNameAsync("api.example.test");
        await PrintWhatTheProxySawAsync();
        break;
    default:
        await FetchByNameAsync("api.example.test");
        await PrintWhatTheProxySawAsync();
        await PrintWhatTheTargetSawAsync();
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

async Task<CallToolResult> CallStartServerAsync(string listenUrl, string[] surlArguments)
{
    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { listenUrl },
        ["arguments"] = surlArguments,
        ["files"] = new Dictionary<string, string> { ["status.txt"] = "orders api: up\n" },
    });
}

async Task<RunningServer> StartServerAsync(string listenUrl, string[] surlArguments)
{
    CallToolResult started = await CallStartServerAsync(listenUrl, surlArguments);
    JsonElement server = started.StructuredContent!.Value;
    var boundUrl = new Uri(server.GetProperty("bound_urls")[0].GetString()!);
    return new RunningServer(server.GetProperty("server_id").GetString()!, boundUrl.Port);
}

async Task AddZoneAsync(string apex, string zoneText)
{
    await surl.CallToolAsync("add_dns_zone", new Dictionary<string, object?>
    {
        ["server_id"] = target.Id,
        ["apex"] = apex,
        ["zone_text"] = zoneText,
    });
}

// -k accepts the throwaway certificates of the proxy and the target.
async Task FetchByNameAsync(string hostName)
{
    string[] curlArguments =
    [
        "-sS", "-k", "--max-time", "20",
        "--odoh-proxy", $"https://127.0.0.1:{proxy.Port}/odoh-proxy",
        "--odoh-target", $"https://127.0.0.1:{target.Port}/dns-query",
        $"http://{hostName}:{service.Port}/status.txt",
    ];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    JsonElement failure = answer.RootElement.GetProperty("failure");
    if (failure.ValueKind is JsonValueKind.Null)
    {
        Console.Write(answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString());
        return;
    }

    Console.WriteLine($"curl exit {failure.GetProperty("exitCode")}");
    Console.WriteLine(answer.RootElement.GetProperty("standardError").GetProperty("content").GetString()!.Trim());
}

async Task PrintWhatTheProxySawAsync()
{
    JsonElement forwarded = (await ReadObliviousEventsAsync(proxy, count: 1)).First();
    bool hasName = forwarded.TryGetProperty("name", out _);
    Console.WriteLine($"proxy saw a name: {hasName}, answered {forwarded.GetProperty("status")}");
}

// curl asks for an IPv6 address (AAAA) and an IPv4 one (A).
async Task PrintWhatTheTargetSawAsync()
{
    IEnumerable<string> questions = (await ReadObliviousEventsAsync(target, count: 2))
        .Select(answered => $"target saw: {answered.GetProperty("record_type")} {answered.GetProperty("name")}, {answered.GetProperty("response_code")}")
        .Order();
    foreach (string question in questions)
    {
        Console.WriteLine(question);
    }
}

// An event can trail the answer by a moment, so ask again until enough are there, for up to 10 s.
async Task<List<JsonElement>> ReadObliviousEventsAsync(RunningServer server, int count)
{
    var waited = Stopwatch.StartNew();
    while (true)
    {
        CallToolResult kept = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
        {
            ["server_id"] = server.Id,
            ["kinds"] = new[] { "oblivious_dns" },
        });
        List<JsonElement> events = kept.StructuredContent!.Value.GetProperty("events").EnumerateArray().ToList();
        if (events.Count >= count || waited.Elapsed.TotalSeconds > 10)
        {
            return events;
        }

        await Task.Delay(100);
    }
}

record RunningServer(string Id, int Port);
