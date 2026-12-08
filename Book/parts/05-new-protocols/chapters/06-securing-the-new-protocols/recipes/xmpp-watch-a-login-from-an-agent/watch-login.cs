// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent watches a chat client's XMPP login: surl-mcp runs the XMPP server, curl-mcp's curl tool plays
// the client, and the agent reads the server's login_judged events to say which SASL mechanism the
// client tried, as which account, and why the login was refused.
// Run: dotnet run watch-login.cs -- <case>
//   wrong     the client's password is wrong (the default)
//   right     the right password
//   plain     the right password, on a server whose --auth accepts PLAIN alone
//   fault     the right password, with a refuse-login fault on the server
//   nologin   the client gives no user name or password
//   untrusted the right password, but the client does not trust the server's certificate
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "wrong";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// XMPP with STARTTLS on the certificate in this folder, and one account.
var serverArguments = new List<string> { "--cert", "server.pem", "--key", "server.key", "--user", "alice:s3cret" };
if (scenario == "plain")
{
    serverArguments.AddRange(["--auth", "plain"]);
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "xmpp://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string xmppUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
if (scenario == "fault")
{
    await surl.CallToolAsync("add_fault", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["fault"] = "refuse-login",
    });
}

// The chat client logs in and asks the server what it offers.
var curlArguments = new List<string> { "-s", "-S" };
if (scenario != "untrusted")
{
    curlArguments.AddRange(["--cacert", "server.pem"]);
}

if (scenario != "nologin")
{
    string login = scenario == "wrong" ? "alice:s3cert" : "alice:s3cret";
    curlArguments.AddRange(["-u", login]);
}

curlArguments.Add(xmppUrl + "127.0.0.1");
CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
JsonElement client = JsonDocument.Parse(ran.Content.OfType<TextContentBlock>().Single().Text).RootElement;
string standardError = client.GetProperty("standardError").GetProperty("content").GetString()!;
string firstErrorLine = standardError.Split('\n')[0].TrimEnd();
int clientExitCode = client.GetProperty("exitCode").GetInt32();
string errorShown = firstErrorLine == "" ? "" : $", {firstErrorLine}";
Console.WriteLine($"client: exit {clientExitCode}{errorShown}");

// The record is complete once the server has ended the exchange; then read the login events.
await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["kinds"] = new[] { "exchange_ended" },
    ["timeout_ms"] = 10000,
});
CallToolResult got = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["kinds"] = new[] { "login_judged" },
});
JsonElement[] judgedLogins = got.StructuredContent!.Value
    .GetProperty("events")
    .EnumerateArray()
    .ToArray();
if (judgedLogins.Length == 0)
{
    Console.WriteLine("agent: no login reached the server's judge");
    return 1;
}

// The agent's reading of each login: mechanism, account, outcome, and whether a fault decided it.
foreach (JsonElement judgedLogin in judgedLogins)
{
    string mechanism = judgedLogin.GetProperty("mechanism").GetString()!;
    string account = judgedLogin.GetProperty("account").GetString()!;
    Console.WriteLine($"agent: {account} tried {mechanism}; {DescribeOutcome(judgedLogin)}");
}

return clientExitCode == 0 ? 0 : 1;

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

static string DescribeOutcome(JsonElement judgedLogin)
{
    bool isAccepted = judgedLogin.GetProperty("is_accepted").GetBoolean();
    if (isAccepted)
    {
        return "accepted";
    }

    bool isRefusedByFault = judgedLogin.GetProperty("is_refused_by_fault").GetBoolean();
    if (isRefusedByFault)
    {
        return "refused by a fault rule, not by the password";
    }

    return "refused: the account and password did not match";
}
