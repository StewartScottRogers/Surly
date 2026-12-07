// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs an LDAP directory and a web server that checks logins against it through surl-mcp, seeds
// the directory with the people, and logs in to the web server as one of them with curl-mcp's curl tool.
// server.pem and server.key are in the folder.
// Run: dotnet run program.cs -- <case>
//   login     alice and bob log in with their directory passwords (the default)
//   refused   a wrong password, a name not in the directory, and no login
//   events    what each server recorded about alice's login
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string People = """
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
    """;

string scenario = args.Length > 0 ? args[0] : "login";

// The service account's password, in a file so it is never in a command line.
string workingFolder = Directory.GetCurrentDirectory();
File.WriteAllText("svc.pass", "svcpass\n");

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The directory: LDAP with StartTLS, and an account for each person and for svc, the web server's service account.
string[] directoryOptions =
    ["--cert", "server.pem", "--key", "server.key", "-u", "alice:wonderland", "-u", "bob:builder", "-u", "svc:svcpass"];
RunningServer directory = await StartServerAsync("ldap://127.0.0.1:0", directoryOptions, files: null);
CallToolResult seeded = await surl.CallToolAsync("add_ldap_entries", new Dictionary<string, object?>
{
    ["server_id"] = directory.Id,
    ["ldif"] = People,
});
Console.WriteLine($"seeded: {seeded.StructuredContent!.Value.GetProperty("entry_count")} entries");

// The web server: the report over HTTPS, ops its one account of its own, every other login checked
// against the directory under ou=people, searched as svc.
int directoryPort = new Uri(directory.Url).Port;
string directoryLogins =
    $"ldap://127.0.0.1:{directoryPort}/ou=people,dc=example,dc=com;bind-dn=cn=svc,dc=example,dc=com;bind-password-file=svc.pass;ca-file=server.pem";
string[] webOptions = ["--cert", "server.pem", "--key", "server.key", "-u", "ops:opspass", "--user-ldap", directoryLogins];
var reportFiles = new Dictionary<string, string> { ["report.txt"] = "q3 total: 1200\n" };
RunningServer web = await StartServerAsync("https://127.0.0.1:0", webOptions, reportFiles);

switch (scenario)
{
    case "refused":
        Console.WriteLine($"alice, wrong password: {await GetReportAsync("alice:queenofhearts")}");
        Console.WriteLine($"carol: {await GetReportAsync("carol:x")}");
        Console.WriteLine($"no login: {await GetReportAsync(null)}");
        break;
    case "events":
        Console.WriteLine($"alice: {await GetReportAsync("alice:wonderland")}");
        await PrintJudgedLoginsAsync("web", web.Id);
        await PrintJudgedLoginsAsync("directory", directory.Id);
        break;
    default:
        Console.WriteLine($"alice: {await GetReportAsync("alice:wonderland")}");
        Console.WriteLine($"bob: {await GetReportAsync("bob:builder")}");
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

// start_server: answers the server_id and the first bound URL.
async Task<RunningServer> StartServerAsync(string listenUrl, string[] serverOptions, Dictionary<string, string>? files)
{
    var startArguments = new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { listenUrl },
        ["arguments"] = serverOptions,
    };
    if (files is not null)
    {
        startArguments["files"] = files;
    }

    CallToolResult started = await surl.CallToolAsync("start_server", startArguments);
    JsonElement startAnswer = started.StructuredContent!.Value;
    string serverId = startAnswer.GetProperty("server_id").GetString()!;
    string serverUrl = startAnswer.GetProperty("bound_urls")[0].GetString()!;
    return new RunningServer(serverId, serverUrl);
}

// One curl tool call for the report, with HTTP Basic (-u) when a login is given: the status, then the body.
async Task<string> GetReportAsync(string? login)
{
    var curlArguments = new List<string> { "-s", "-S", "--max-time", "30", "--cacert", "server.pem", "-w", " %{http_code}" };
    if (login is not null)
    {
        curlArguments.AddRange(["-u", login]);
    }

    curlArguments.Add($"{web.Url}report.txt");
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments.ToArray() });
    string answerText = ran.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;

    // -w puts the status after the body, separated by a space.
    string printed = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    int statusStart = printed.LastIndexOf(' ');
    string status = printed[(statusStart + 1)..];
    if (status != "200")
    {
        return status;
    }

    string report = printed[..statusStart].TrimEnd();
    return $"200 {report}";
}

// get_events login_judged: each login the server judged, in order.
async Task PrintJudgedLoginsAsync(string label, string serverId)
{
    CallToolResult got = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    JsonElement events = got.StructuredContent!.Value.GetProperty("events");
    foreach (JsonElement judged in events.EnumerateArray())
    {
        bool isAccepted = judged.GetProperty("is_accepted").GetBoolean();
        string verdict = isAccepted ? "accepted" : "refused";
        Console.WriteLine($"{label}: {judged.GetProperty("scheme")} {judged.GetProperty("account")} {verdict}");
    }
}

// A running surl-mcp server: the id that later calls name, and the first URL it bound.
record RunningServer(string Id, string Url);
