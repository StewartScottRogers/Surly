// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent adds and removes accounts on a running surl server through surl-mcp, and logs in
// with curl through curl-mcp after each change. Run: dotnet run accounts.cs -- <case>
//   solution         bob refused, added, let in, removed, refused again
//   wrong-password   an added account with the wrong password
//   no-overwrite     add_account for a user who already has an account
//   change-password  remove_account, then add_account with a new password
//   no-colon         a user name holding ':'
//   basic-in-clear   the same login sent as Basic over plain HTTP
//   no-such-account  remove_account twice, and on a server that is not running
//   last-account     remove_account on alice, the account given at start
//   first-account    add_account on a server that has no accounts left
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

CallToolResult started = await StartServerWithAliceAsync();
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

Task? scenarioRun = scenario switch
{
    "solution" => AddAndRemoveBobAsync(),
    "wrong-password" => LogInWithWrongPasswordAsync(),
    "no-overwrite" => AddBobTwiceAsync(),
    "change-password" => ChangeBobsPasswordAsync(),
    "no-colon" => AddUserNameWithColonAsync(),
    "basic-in-clear" => LogInWithBasicInClearAsync(),
    "no-such-account" => RemoveAccountsThatAreNotThereAsync(),
    "last-account" => RemoveTheLastAccountAsync(),
    "first-account" => AddAnAccountToAServerWithNoneAsync(),
    _ => null,
};

if (scenarioRun is null)
{
    Console.Error.WriteLine($"unknown case {scenario}");
    return 2;
}

await scenarioRun;
return 0;

async Task AddAndRemoveBobAsync()
{
    await FetchHelloAsync("bob before add_account", "--digest", "-u", "bob:builder");
    await AddAccountAsync("bob", "builder");
    await FetchHelloAsync("bob after add_account", "--digest", "-u", "bob:builder");
    await RemoveAccountAsync(serverId, "bob");
    await FetchHelloAsync("bob after remove_account", "--digest", "-u", "bob:builder");
}

async Task LogInWithWrongPasswordAsync()
{
    await AddAccountAsync("bob", "builder");
    await FetchHelloAsync("bob, wrong password", "--digest", "-u", "bob:wrong");
}

async Task AddBobTwiceAsync()
{
    await AddAccountAsync("bob", "builder");
    await AddAccountAsync("bob", "other");
    await FetchHelloAsync("bob, first password", "--digest", "-u", "bob:builder");
}

async Task ChangeBobsPasswordAsync()
{
    await AddAccountAsync("bob", "builder");
    await RemoveAccountAsync(serverId, "bob");
    await AddAccountAsync("bob", "other");
    await FetchHelloAsync("bob, new password", "--digest", "-u", "bob:other");
}

async Task AddUserNameWithColonAsync()
{
    await AddAccountAsync("carol:x", "pw");
}

async Task LogInWithBasicInClearAsync()
{
    await AddAccountAsync("bob", "builder");
    await FetchHelloAsync("bob, Basic", "-u", "bob:builder");
}

async Task RemoveAccountsThatAreNotThereAsync()
{
    string serverIdThatIsNotRunning = "s99";
    await AddAccountAsync("bob", "builder");
    await RemoveAccountAsync(serverId, "bob");
    await RemoveAccountAsync(serverId, "bob");
    await RemoveAccountAsync(serverIdThatIsNotRunning, "alice");
}

async Task RemoveTheLastAccountAsync()
{
    await RemoveAccountAsync(serverId, "alice");
    await FetchHelloAsync("no login");
}

async Task AddAnAccountToAServerWithNoneAsync()
{
    await RemoveAccountAsync(serverId, "alice");
    await AddAccountAsync("carol", "pw");
    await FetchHelloAsync("no login");
    await FetchHelloAsync("carol", "--digest", "-u", "carol:pw");
}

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

// A plain HTTP server on a free port, holding one file in memory, with one account: alice.
async Task<CallToolResult> StartServerWithAliceAsync()
{
    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = new[] { "--user", "alice:secret" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
}

async Task AddAccountAsync(string user, string password)
{
    CallToolResult result = await surl.CallToolAsync("add_account", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["user"] = user,
        ["password"] = password,
    });
    ReportAccountCall($"add_account {user}", result);
}

async Task RemoveAccountAsync(string targetServerId, string user)
{
    CallToolResult result = await surl.CallToolAsync("remove_account", new Dictionary<string, object?>
    {
        ["server_id"] = targetServerId,
        ["user"] = user,
    });
    ReportAccountCall($"remove_account {user}", result);
}

// add_account and remove_account answer the user back, or are a tool error that says why not.
static void ReportAccountCall(string call, CallToolResult result)
{
    bool isToolError = result.IsError == true;
    if (isToolError)
    {
        string reason = result.Content.OfType<TextContentBlock>().Single().Text;
        Console.WriteLine($"{call}: error: {reason}");
        return;
    }

    string user = result.StructuredContent!.Value.GetProperty("user").GetString()!;
    Console.WriteLine($"{call}: {user}");
}

// The curl tool runs curl's own arguments; -w "%{http_code}" puts the status after the body.
async Task FetchHelloAsync(string label, params string[] loginArguments)
{
    string[] curlArguments = new[] { "-s", "-w", "%{http_code}" }
        .Concat(loginArguments)
        .Append(serverUrl + "hello.txt")
        .ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments,
    });

    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    string output = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();

    string statusCode = output[^3..];
    string body = output[..^3].TrimEnd('\n');
    string statusAndBody = $"{label}: {statusCode} {body}".TrimEnd();
    Console.WriteLine($"{statusAndBody} (curl exit {exitCode})");
}
