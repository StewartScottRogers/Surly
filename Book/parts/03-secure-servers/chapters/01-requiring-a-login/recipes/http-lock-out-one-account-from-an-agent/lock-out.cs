// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a surl-mcp server with two accounts, locks one of them out with a fault rule,
// logs in as each through curl-mcp, and lifts the rule again.
// Run: dotnet run lock-out.cs [-- lift|wrong|calm|once|rule|events]
//   lift    alice, bob locked out, the rule removed, bob again (the default)
//   wrong   bob's right and wrong password while locked out
//   calm    bob with no rule at all
//   once    a rule that applies one time
//   rule    what list_faults answers
//   events  login_judged and fault_applied events
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "lift";
bool shouldLockOutBob = scenario != "calm";
bool shouldApplyRuleOnce = scenario == "once";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// Two accounts and one file, in memory.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--user", "alice:a1-secret", "--user", "bob:b2-secret" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string fileUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

// The rule goes on after the server is up, so the agent decides when the lock-out starts.
string? faultId = null;
if (shouldLockOutBob)
{
    faultId = await AddLockOutRuleAsync();
}

switch (scenario)
{
    case "lift":
        await LockOutAndLiftAsync();
        break;
    case "wrong":
        Console.WriteLine($"bob, right password: {await StatusAsync("bob:b2-secret")}");
        Console.WriteLine($"bob, wrong password: {await StatusAsync("bob:not-his-password")}");
        break;
    case "calm":
        Console.WriteLine($"bob: {await StatusAsync("bob:b2-secret")}");
        break;
    case "once":
        Console.WriteLine($"bob: {await StatusAsync("bob:b2-secret")}");
        Console.WriteLine($"bob: {await StatusAsync("bob:b2-secret")}");
        Console.WriteLine($"uses left: {await DescribeRuleAsync()}");
        break;
    case "rule":
        Console.WriteLine(await DescribeRuleAsync());
        break;
    case "events":
        await ShowEventsAsync();
        break;
}

return 0;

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

// surl-mcp's add_fault: bob's login is refused whatever his password; "once" limits it to one use.
async Task<string?> AddLockOutRuleAsync()
{
    string rule = shouldApplyRuleOnce ? "refuse-login;account=bob;times=1" : "refuse-login;account=bob";
    CallToolResult added = await surl.CallToolAsync("add_fault", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["fault"] = rule,
    });
    return added.StructuredContent!.Value.GetProperty("fault_id").GetString();
}

async Task LockOutAndLiftAsync()
{
    Console.WriteLine($"alice: {await StatusAsync("alice:a1-secret")}");
    Console.WriteLine($"bob: {await StatusAsync("bob:b2-secret")}");

    CallToolResult removed = await surl.CallToolAsync("remove_fault", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["fault_id"] = faultId,
    });
    bool wasToolError = removed.IsError == true;
    Console.WriteLine($"removed {faultId}, tool error: {(wasToolError ? "yes" : "no")}");

    Console.WriteLine($"bob: {await StatusAsync("bob:b2-secret")}");
}

async Task ShowEventsAsync()
{
    await StatusAsync("alice:a1-secret");
    await StatusAsync("bob:b2-secret");

    foreach (JsonElement loginEvent in (await EventsAsync("login_judged")).EnumerateArray())
    {
        string mechanism = loginEvent.GetProperty("mechanism").GetString()!;
        string account = loginEvent.GetProperty("account").GetString()!;
        bool isAccepted = loginEvent.GetProperty("is_accepted").GetBoolean();
        string verdict = isAccepted ? "accepted" : "refused";
        Console.WriteLine($"{mechanism} {account}: {verdict}");
    }

    foreach (JsonElement faultEvent in (await EventsAsync("fault_applied")).EnumerateArray())
    {
        string ruleId = faultEvent.GetProperty("rule_id").GetString()!;
        string faultKind = faultEvent.GetProperty("fault_kind").GetString()!;
        Console.WriteLine($"rule {ruleId} applied: {faultKind}");
    }
}

// curl-mcp's curl tool: a Digest login as user:password; -w prints the status code after the body.
async Task<string> StatusAsync(string login)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "--digest", "-u", login, "-o", "hello.out", "-w", "%{http_code}", fileUrl },
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    return answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;
}

// surl-mcp's list_faults: the rule's ID, its text, and how many uses it has left.
// The "once" scenario prints the uses left alone.
async Task<string> DescribeRuleAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_faults", new Dictionary<string, object?> { ["server_id"] = serverId });
    JsonElement onlyRule = listed.StructuredContent!.Value
        .GetProperty("faults")
        .EnumerateArray()
        .Single();

    JsonElement remainingUses = onlyRule.GetProperty("remaining");
    bool hasNoLimit = remainingUses.ValueKind == JsonValueKind.Null;
    string remaining = hasNoLimit ? "no limit" : remainingUses.ToString();
    if (shouldApplyRuleOnce)
    {
        return remaining;
    }

    string ruleId = onlyRule.GetProperty("fault_id").GetString()!;
    string ruleText = onlyRule.GetProperty("item").GetString()!;
    return $"{ruleId}: {ruleText}, remaining {remaining}";
}

// surl-mcp's get_events of one kind, oldest first.
async Task<JsonElement> EventsAsync(string kind)
{
    CallToolResult result = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { kind },
    });
    return result.StructuredContent!.Value.GetProperty("events").Clone();
}
