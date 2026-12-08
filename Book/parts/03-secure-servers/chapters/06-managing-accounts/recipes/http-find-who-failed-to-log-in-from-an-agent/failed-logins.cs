// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Several clients share one surl-mcp server over HTTPS; one keeps failing to log in. The agent
// reads the server's login events and names the account and method behind the failures.
// Run: dotnet run failed-logins.cs [-- summary|exchange]
//   summary   every judged login counted by account, method and verdict (the default)
//   exchange  the start event of the first refused login's exchange: where that client came from
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args.Length > 0 ? args[0] : "summary";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One HTTPS server, three accounts, one file.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "https://127.0.0.1:0" },
    ["arguments"] = new[]
    {
        "--cert", "server.pem", "--key", "server.key",
        "--user", "billing:b1-secret", "--user", "search:s1-secret", "--user", "reports:r1-secret",
    },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string helloUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

// The clients: billing with Digest, search with Basic, and a reports job with a stale password
// that tries three times, then one that types its own name wrong.
await FetchAsync("--digest", "billing:b1-secret");
await FetchAsync("--basic", "search:s1-secret");
for (int attempt = 0; attempt < 3; attempt++)
{
    await FetchAsync("--basic", "reports:r0-secret");
}

await FetchAsync("--digest", "biling:b1-secret");

// What the server judged.
List<JsonElement> judgedLogins = await GetEventsAsync("login_judged");

if (mode == "exchange")
{
    await PrintWhereTheFirstRefusalCameFromAsync();
    return 0;
}

PrintLoginsCountedFailuresFirst();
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

// curl-mcp's curl tool: one GET as a client makes it, trusting server.pem.
async Task FetchAsync(string method, string login)
{
    await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-o", "hello.out", "--cacert", "server.pem", method, "-u", login, helloUrl },
    });
}

async Task<List<JsonElement>> GetEventsAsync(string kind)
{
    CallToolResult found = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { kind },
    });
    return found.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .ToList();
}

// The first refused login's exchange: its exchange_started event says which address it came from.
async Task PrintWhereTheFirstRefusalCameFromAsync()
{
    JsonElement firstRefusal = judgedLogins.First(login => !login.GetProperty("is_accepted").GetBoolean());
    long exchangeId = firstRefusal.GetProperty("exchange_id").GetInt64();
    List<JsonElement> exchangeStarts = await GetEventsAsync("exchange_started");
    JsonElement refusedExchangeStart = exchangeStarts.Single(start => start.GetProperty("exchange_id").GetInt64() == exchangeId);
    JsonElement account = firstRefusal.GetProperty("account");
    JsonElement client = refusedExchangeStart.GetProperty("client");
    Console.WriteLine($"first refusal: exchange {exchangeId}, {account}, from {client}");
}

// Counted by account, method and verdict, failures first.
void PrintLoginsCountedFailuresFirst()
{
    IEnumerable<IGrouping<LoginOutcome, JsonElement>> loginsByOutcome = judgedLogins
        .GroupBy(ToLoginOutcome)
        .OrderBy(group => group.Key.IsAccepted)
        .ThenByDescending(group => group.Count())
        .ThenBy(group => group.Key.Account);
    foreach (IGrouping<LoginOutcome, JsonElement> group in loginsByOutcome)
    {
        LoginOutcome outcome = group.Key;
        Console.WriteLine($"{outcome.Account} {outcome.Mechanism}: {group.Count()} {Describe(outcome)}");
    }
}

static LoginOutcome ToLoginOutcome(JsonElement login) => new(
    login.GetProperty("account").GetString(),
    login.GetProperty("mechanism").GetString(),
    login.GetProperty("is_accepted").GetBoolean(),
    login.GetProperty("is_refused_by_fault").GetBoolean());

static string Describe(LoginOutcome outcome)
{
    if (outcome.IsAccepted)
    {
        return "accepted";
    }

    if (outcome.IsRefusedByFaultRule)
    {
        return "refused by a fault rule";
    }

    return "refused";
}

record LoginOutcome(string? Account, string? Mechanism, bool IsAccepted, bool IsRefusedByFaultRule);
