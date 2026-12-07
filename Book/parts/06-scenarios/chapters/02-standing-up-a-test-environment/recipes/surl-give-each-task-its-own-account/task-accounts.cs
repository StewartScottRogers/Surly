// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs tasks one after another against one surl-mcp server. Each task gets an account of its
// own with add_account, works over HTTP with it through curl-mcp's curl tool, and loses the account
// (remove_account) and its files (delete_file) when it is done.
// Run: dotnet run task-accounts.cs -- <case>
//   right        two tasks in turn, each cleaned up after (the default)
//   overlap      two tasks at once: what one can read of the other's
//   no-standing  the server has no account of the agent's own
//   imap         a task account over IMAP
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "right";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHost("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHost("curl-mcp", "CURL_MCP_ROOT");

// HTTP and IMAP; uploads allowed; the agent's own account keeps the server needing a login.
var serverArguments = new List<string> { "--allow-uploads" };
bool hasStandingAccount = scenario != "no-standing";
if (hasStandingAccount)
{
    serverArguments.AddRange(["--user", "agent:agentpass"]);
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0", "imap://127.0.0.1:0" },
    ["arguments"] = serverArguments.ToArray(),
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string httpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string imapUrl = startedServer.GetProperty("bound_urls")[1].GetString()!;

switch (scenario)
{
    case "right":
        await RunTwoTasksInTurn();
        await ShowWhatIsLeftAfterwards();
        return 0;
    case "overlap":
        await ShowTwoTasksAtOnce();
        return 1;
    case "no-standing":
        await ShowAServerWithNoStandingAccount();
        return 1;
    default:
        await ShowATaskAccountOverImap();
        return 1;
}

async Task RunTwoTasksInTurn()
{
    foreach (string task in new[] { "task-1", "task-2" })
    {
        string login = $"{task}:{task}-secret";
        await Surl("add_account", new() { ["user"] = task, ["password"] = $"{task}-secret" });
        string uploadStatus = await Curl("--digest", "-u", login, "-T", "result.txt", "-o", "put.out", "-w", "%{http_code}", $"{httpUrl}{task}.txt");
        string readBackStatus = await Curl("--digest", "-u", login, "-o", "get.out", "-w", "%{http_code}", $"{httpUrl}{task}.txt");
        Console.WriteLine($"{task}: account added, upload {uploadStatus}, read back {readBackStatus}");

        await Surl("delete_file", new() { ["path"] = $"/{task}.txt" });
        await Surl("remove_account", new() { ["user"] = task });
        Console.WriteLine($"{task}: file deleted, account removed");
    }
}

async Task ShowWhatIsLeftAfterwards()
{
    string lateStatus = await Curl("--digest", "-u", "task-1:task-1-secret", "-o", "get.out", "-w", "%{http_code}", $"{httpUrl}task-1.txt");
    Console.WriteLine($"task-1 logs in afterwards: HTTP {lateStatus}");

    JsonElement rootListing = await Surl("list_files", new() { ["path"] = "/" });
    Console.WriteLine($"files left: {rootListing.GetProperty("entries").GetArrayLength()}");

    JsonElement accountEvents = await Surl("get_events", new() { ["store"] = "accounts" });
    IEnumerable<string> accountChanges = accountEvents
        .GetProperty("events")
        .EnumerateArray()
        .Select(change => $"{change.GetProperty("change")} {change.GetProperty("name")}");
    Console.WriteLine("accounts store: " + string.Join(", ", accountChanges));
}

async Task ShowTwoTasksAtOnce()
{
    await Surl("add_account", new() { ["user"] = "task-1", ["password"] = "task-1-secret" });
    await Surl("add_account", new() { ["user"] = "task-2", ["password"] = "task-2-secret" });
    await Curl("--digest", "-u", "task-1:task-1-secret", "-T", "result.txt", "-o", "put.out", $"{httpUrl}task-1.txt");
    string whatTask2Saw = await Curl("--digest", "-u", "task-2:task-2-secret", "-w", " (%{http_code})", $"{httpUrl}task-1.txt");
    Console.WriteLine($"task-2 reads task-1.txt: {whatTask2Saw.Replace("\n", "")}");
}

async Task ShowAServerWithNoStandingAccount()
{
    await Surl("put_file", new() { ["path"] = "/report.txt", ["text"] = "left behind\n" });
    await Surl("add_account", new() { ["user"] = "task-1", ["password"] = "task-1-secret" });
    string statusWithAnAccount = await Curl("-o", "get.out", "-w", "%{http_code}", $"{httpUrl}report.txt");
    Console.WriteLine($"while task-1 exists, GET with no login: HTTP {statusWithAnAccount}");

    await Surl("remove_account", new() { ["user"] = "task-1" });
    string statusWithNoAccount = await Curl("-o", "get.out", "-w", "%{http_code}", $"{httpUrl}report.txt");
    Console.WriteLine($"after the last account is removed, GET with no login: HTTP {statusWithNoAccount}");
}

// Each task account gets an INBOX of its own; mail seeded to task-1 is task-1's alone.
async Task ShowATaskAccountOverImap()
{
    await Surl("add_account", new() { ["user"] = "task-1", ["password"] = "task-1-secret" });
    await Surl("add_account", new() { ["user"] = "task-2", ["password"] = "task-2-secret" });
    await Surl("seed_mail", new() { ["to"] = "task-1@example.com", ["message"] = "Subject: job\r\n\r\nfor task-1\r\n" });
    Console.WriteLine($"task-1 IMAP INBOX: {await ListInbox("task-1:task-1-secret")}");
    Console.WriteLine($"task-2 IMAP INBOX: {await ListInbox("task-2:task-2-secret")}");

    await Surl("remove_account", new() { ["user"] = "task-1" });
    Console.WriteLine($"task-1 IMAP login after remove_account: curl exit {await CurlExit("-u", "task-1:task-1-secret", imapUrl)}");

    // The mailbox outlives the account: a new account of the same name finds the old mail.
    await Surl("add_account", new() { ["user"] = "task-1", ["password"] = "new-secret" });
    Console.WriteLine($"task-1 added again, IMAP INBOX: {await ListInbox("task-1:new-secret")}");

    JsonElement loginEvents = await Surl("get_events", new() { ["kinds"] = new[] { "login_judged" }, ["account"] = "task-1" });
    IEnumerable<string> loginVerdicts = loginEvents
        .GetProperty("events")
        .EnumerateArray()
        .Select(login => login.GetProperty("is_accepted").GetRawText());
    Console.WriteLine("login_judged: " + string.Join(", ", loginVerdicts));
}

async Task<string> ListInbox(string login)
{
    string listing = await Curl("-u", login, $"{imapUrl}INBOX?ALL");
    return listing.TrimEnd();
}

async Task<McpClient> StartHost(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}

// A surl-mcp tool on this server, answering in structured content.
async Task<JsonElement> Surl(string toolName, Dictionary<string, object?> toolArguments)
{
    toolArguments["server_id"] = serverId;
    CallToolResult result = await surl.CallToolAsync(toolName, toolArguments);
    return result.StructuredContent!.Value;
}

// The curl tool: what curl wrote to standard output, or its exit code. -s keeps the meter out.
async Task<string> Curl(params string[] curlArguments)
{
    JsonElement answer = await CurlAnswer(curlArguments);
    return answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
}

async Task<int> CurlExit(params string[] curlArguments)
{
    JsonElement answer = await CurlAnswer(curlArguments);
    return answer.GetProperty("exitCode").GetInt32();
}

async Task<JsonElement> CurlAnswer(string[] curlArguments)
{
    string[] quietArguments = curlArguments.Prepend("-s").ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
