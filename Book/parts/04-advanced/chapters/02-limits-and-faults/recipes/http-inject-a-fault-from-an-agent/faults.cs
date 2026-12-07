// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent makes a running surl server fail on purpose through surl-mcp, and fetches with curl
// through curl-mcp to see the fault. Run: dotnet run faults.cs -- <case>
//   solution    add an error rule, fetch, remove it, fetch again
//   spent       a rule with times=1: fetch, list_faults, fetch again
//   from-start  a rule given to start_server, as surl's own --fault option
//   drop        a rule that cuts the connection
//   events      the fault_applied event the server kept
//   refused     a rule surl would refuse, and a rule that is not there
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string ServiceUnavailableRule = "error;scheme=http;reply=503 Service Unavailable";

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

bool shouldStartWithRule = scenario == "from-start";
(string serverId, string serverUrl) = await StartServerAsync(surl, shouldStartWithRule);

switch (scenario)
{
    case "solution":
        string ruleId = await AddFaultAsync(surl, serverId, ServiceUnavailableRule);
        await FetchAsync(curl, serverUrl, "hello.txt");
        await RemoveFaultAsync(surl, serverId, ruleId);
        await FetchAsync(curl, serverUrl, "hello.txt");
        break;
    case "spent":
        await AddFaultAsync(surl, serverId, ServiceUnavailableRule + ";times=1");
        await FetchAsync(curl, serverUrl, "hello.txt");
        await ListFaultsAsync(surl, serverId);
        await FetchAsync(curl, serverUrl, "hello.txt");
        break;
    case "from-start":
        await ListFaultsAsync(surl, serverId);
        break;
    case "drop":
        await AddFaultAsync(surl, serverId, "drop;stage=command;path=/hello.txt");
        await FetchAsync(curl, serverUrl, "hello.txt");
        break;
    case "events":
        await AddFaultAsync(surl, serverId, ServiceUnavailableRule);
        await FetchAsync(curl, serverUrl, "hello.txt");
        await ShowAppliedFaultsAsync(surl, serverId);
        break;
    case "refused":
        await AddFaultAsync(surl, serverId, "error;scheme=http;reply=200 OK");
        await RemoveFaultAsync(surl, serverId, "f9");
        await ListFaultsAsync(surl, serverId);
        break;
    default:
        Console.Error.WriteLine($"unknown case {scenario}");
        return 2;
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

// A plain HTTP server on a free port, holding one file in memory. A rule given at start is passed
// in arguments as surl's own --fault option.
static async Task<(string ServerId, string ServerUrl)> StartServerAsync(McpClient surl, bool shouldStartWithRule)
{
    string[] surlArguments = shouldStartWithRule ? ["--fault", "delay;stage=command;path=/slow.txt;ms=100"] : [];
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
        ["arguments"] = surlArguments,
    });
    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;
    return (serverId, serverUrl);
}

// add_fault takes one --fault item and answers the rule's ID, or is a tool error that says why not.
static async Task<string> AddFaultAsync(McpClient surl, string serverId, string fault)
{
    CallToolResult result = await surl.CallToolAsync("add_fault", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["fault"] = fault,
    });
    if (result.IsError == true)
    {
        Console.WriteLine($"add_fault: error: {ReadText(result)}");
        return "";
    }

    string ruleId = result.StructuredContent!.Value.GetProperty("fault_id").GetString()!;
    Console.WriteLine($"add_fault: {ruleId}");
    return ruleId;
}

static async Task RemoveFaultAsync(McpClient surl, string serverId, string ruleId)
{
    CallToolResult result = await surl.CallToolAsync("remove_fault", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["fault_id"] = ruleId,
    });
    if (result.IsError == true)
    {
        Console.WriteLine($"remove_fault: error: {ReadText(result)}");
        return;
    }

    string removedId = result.StructuredContent!.Value.GetProperty("fault_id").GetString()!;
    Console.WriteLine($"remove_fault: {removedId}");
}

// list_faults answers each rule's ID, its item as surl spells it, and how many times it has left.
static async Task ListFaultsAsync(McpClient surl, string serverId)
{
    var listArguments = new Dictionary<string, object?> { ["server_id"] = serverId };
    CallToolResult result = await surl.CallToolAsync("list_faults", listArguments);
    JsonElement rules = result.StructuredContent!.Value.GetProperty("faults");
    Console.WriteLine($"list_faults: {rules.GetArrayLength()} rule(s)");
    foreach (JsonElement rule in rules.EnumerateArray())
    {
        string remaining = rule.GetProperty("remaining").GetRawText();
        Console.WriteLine($"  {rule.GetProperty("fault_id")} {rule.GetProperty("item")} remaining {remaining}");
    }
}

// get_events with kinds fault_applied answers one event for each time a rule applied.
static async Task ShowAppliedFaultsAsync(McpClient surl, string serverId)
{
    CallToolResult result = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
    });
    JsonElement events = result.StructuredContent!.Value.GetProperty("events");
    foreach (JsonElement applied in events.EnumerateArray())
    {
        string ruleId = applied.GetProperty("rule_id").ToString();
        string faultKind = applied.GetProperty("fault_kind").ToString();
        string stage = applied.GetProperty("stage").ToString();
        string target = applied.GetProperty("target").ToString();
        Console.WriteLine($"get_events: {ruleId} {faultKind} at {stage} on {target}");
    }
}

// transfer is curl-mcp's plain fetch; it answers the status and body, or curl's exit code, in text, as JSON.
static async Task FetchAsync(McpClient curl, string serverUrl, string path)
{
    var transferArguments = new Dictionary<string, object?> { ["url"] = serverUrl + path };
    CallToolResult result = await curl.CallToolAsync("transfer", transferArguments);
    using JsonDocument answerDocument = JsonDocument.Parse(ReadText(result));
    JsonElement answer = answerDocument.RootElement;

    bool didCurlFail = answer.TryGetProperty("failure", out JsonElement failure)
        && failure.ValueKind == JsonValueKind.Object;
    if (didCurlFail)
    {
        Console.WriteLine($"transfer {path}: curl exit {failure.GetProperty("exitCode")}");
        return;
    }

    int status = answer.GetProperty("statusCode").GetInt32();
    if (status != 200)
    {
        Console.WriteLine($"transfer {path}: {status}");
        return;
    }

    string body = answer.GetProperty("body").GetProperty("content").GetString()!.TrimEnd('\n');
    Console.WriteLine($"transfer {path}: {status} {body}");
}

static string ReadText(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
