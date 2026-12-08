// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs a web server that holds no passwords for the people: surl-mcp starts a directory and
// a web server that checks every login it does not hold against it, curl-mcp's curl tool logs in,
// and the agent manages the people in the directory alone while both run.
// Run: dotnet run ldap-logins.cs -- <case>
//   (none)    alice, whom only the directory holds, logs in (the default)
//   starter   carol: not in the directory, then an entry only, then an entry and an account
//   leaver    alice logs in, her directory account is removed, she logs in again
//   events    the starter's logins as the web server judged them
//   shadow    bob, whom the web server also holds, and a request with no login
//   own       ops, whom only the web server holds, logs in
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "run";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The directory: LDAP with StartTLS, accounts for alice, bob and svc, then the people as entries.
StartedServer directory = await StartServerAsync(
    "ldap://127.0.0.1:0",
    ["--cert", "server.pem", "--key", "server.key", "-u", "alice:wonderland", "-u", "bob:builder", "-u", "svc:svcpass"],
    files: null);
await AddEntriesAsync("""
    dn: dc=example,dc=com
    objectClass: domain
    dc: example

    dn: ou=people,dc=example,dc=com
    objectClass: organizationalUnit
    ou: people

    dn: uid=alice,ou=people,dc=example,dc=com
    objectClass: inetOrgPerson
    uid: alice
    cn: Alice Liddell
    sn: Liddell

    dn: uid=bob,ou=people,dc=example,dc=com
    objectClass: inetOrgPerson
    uid: bob
    cn: Bob Builder
    sn: Builder
    """);

// The web server: the report over HTTPS, every login it holds no account for checked against the
// directory, searched as svc. Its own accounts: ops, the server's own, and an old bob.
int directoryPort = new Uri(directory.BoundUrl).Port;
string directoryLookup =
    $"ldap://127.0.0.1:{directoryPort}/ou=people,dc=example,dc=com"
    + ";bind-dn=cn=svc,dc=example,dc=com"
    + ";bind-password-file=svc.pass"
    + ";ca-file=server.pem";
StartedServer web = await StartServerAsync(
    "https://127.0.0.1:0",
    ["--cert", "server.pem", "--key", "server.key", "-u", "ops:opspass", "-u", "bob:localpass", "--user-ldap", directoryLookup],
    new Dictionary<string, string> { ["report.txt"] = "q3 total: 1200\n" });

switch (scenario)
{
    case "starter":
        await PrintStarterLoginsAsync();
        break;
    case "events":
        await PrintStarterLoginsAsTheWebServerJudgedThemAsync();
        break;
    case "leaver":
        await PrintLeaverLoginsAsync();
        break;
    case "shadow":
        Console.WriteLine($"bob, directory password: {await FetchReportAsync("bob:builder")}");
        Console.WriteLine($"bob, the web server's own password: {await FetchReportAsync("bob:localpass")}");
        Console.WriteLine($"no login: {await FetchReportAsync(null)}");
        break;
    case "own":
        Console.WriteLine($"ops: {await FetchReportAsync("ops:opspass")}");
        break;
    default:
        Console.WriteLine($"alice: {await FetchReportAsync("alice:wonderland")}");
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

// start_server: the server's ID and its bound URL.
async Task<StartedServer> StartServerAsync(string listenUrl, string[] arguments, Dictionary<string, string>? files)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { listenUrl },
        ["arguments"] = arguments,
        ["files"] = files ?? [],
    });
    JsonElement startedServer = started.StructuredContent!.Value;
    string serverId = startedServer.GetProperty("server_id").GetString()!;
    string boundUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
    return new StartedServer(serverId, boundUrl);
}

// add_ldap_entries: LDIF into the running directory, all or none.
async Task AddEntriesAsync(string ldif)
{
    await surl.CallToolAsync("add_ldap_entries", new Dictionary<string, object?>
    {
        ["server_id"] = directory.Id,
        ["ldif"] = ldif,
    });
}

// carol logs in three times: not in the directory, with an entry only, with an entry and an account.
async Task<StarterLogins> AdmitStarterStepByStepAsync()
{
    string notInDirectory = await FetchReportAsync("carol:marvel");
    await AddEntriesAsync("""
        dn: uid=carol,ou=people,dc=example,dc=com
        objectClass: inetOrgPerson
        uid: carol
        cn: Carol Danvers
        sn: Danvers
        """);
    string entryOnly = await FetchReportAsync("carol:marvel");
    await surl.CallToolAsync("add_account", new Dictionary<string, object?>
    {
        ["server_id"] = directory.Id,
        ["user"] = "carol",
        ["password"] = "marvel",
    });
    string entryAndAccount = await FetchReportAsync("carol:marvel");
    return new StarterLogins(notInDirectory, entryOnly, entryAndAccount);
}

async Task PrintStarterLoginsAsync()
{
    StarterLogins logins = await AdmitStarterStepByStepAsync();
    Console.WriteLine($"carol, not in the directory: {logins.NotInDirectory}");
    Console.WriteLine($"carol, entry only: {logins.EntryOnly}");
    Console.WriteLine($"carol, entry and account: {logins.EntryAndAccount}");
}

async Task PrintStarterLoginsAsTheWebServerJudgedThemAsync()
{
    await AdmitStarterStepByStepAsync();
    CallToolResult found = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = web.Id,
        ["kinds"] = new[] { "login_judged" },
        ["account"] = "carol",
    });
    JsonElement judgedLogins = found.StructuredContent!.Value.GetProperty("events");
    foreach (JsonElement judgedLogin in judgedLogins.EnumerateArray())
    {
        string scheme = judgedLogin.GetProperty("scheme").GetString()!;
        string mechanism = judgedLogin.GetProperty("mechanism").GetString()!;
        bool isAccepted = judgedLogin.GetProperty("is_accepted").GetBoolean();
        string verdict = isAccepted ? "accepted" : "refused";
        Console.WriteLine($"web judged: {scheme} {mechanism} carol {verdict}");
    }
}

async Task PrintLeaverLoginsAsync()
{
    Console.WriteLine($"alice: {await FetchReportAsync("alice:wonderland")}");
    await surl.CallToolAsync("remove_account", new Dictionary<string, object?>
    {
        ["server_id"] = directory.Id,
        ["user"] = "alice",
    });
    Console.WriteLine($"alice, account removed from the directory: {await FetchReportAsync("alice:wonderland")}");
}

// The curl tool: one GET of the report, with -u when a login is given; the status, and the body when it is 200.
async Task<string> FetchReportAsync(string? login)
{
    string[] loginArguments = login is null ? [] : ["-u", login];
    string[] curlArguments =
    [
        "-s", "-S", "--max-time", "30", "--cacert", "server.pem", "-o", "report.out", "-w", "%{http_code}",
        .. loginArguments,
        web.BoundUrl + "report.txt",
    ];
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = ran.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    string statusCode = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
    if (statusCode != "200")
    {
        return statusCode;
    }

    string report = File.ReadAllText(Path.Combine(workingFolder, "report.out"));
    return $"200 {report.TrimEnd()}";
}

record StartedServer(string Id, string BoundUrl);

record StarterLogins(string NotInDirectory, string EntryOnly, string EntryAndAccount);
