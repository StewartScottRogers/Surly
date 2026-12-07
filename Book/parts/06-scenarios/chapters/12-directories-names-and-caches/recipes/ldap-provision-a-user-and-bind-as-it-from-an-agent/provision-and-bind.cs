// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests a provisioning job: it starts an LDAP server through surl-mcp, writes bob's entry
// and account as the job would, finds the entry by search and binds as it through curl-mcp, then
// waits for what the server recorded.
// Run: dotnet run provision-and-bind.cs [-- <mode>]
//   (no argument)  the job adds the entry and the account; bob binds with his password
//   guess          the same, but bob binds with a wrong password
//   entry-only     the job adds the entry, userPassword included, but no account
//   strict         a server that keeps the default and refuses a password sent in clear
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string Tree = """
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
    mail: alice@example.com
    """;

// What the job writes: bob's entry, and his account with the same password.
const string BobDn = "uid=bob,ou=people,dc=example,dc=com";
const string Bob = """
    dn: uid=bob,ou=people,dc=example,dc=com
    objectClass: inetOrgPerson
    uid: bob
    cn: Bob Jones
    sn: Jones
    mail: bob@example.com
    userPassword: b0b-pass
    """;

const string TesterLogin = "tester:t3st-pass";
const string FindBob = "ou=people,dc=example,dc=com?cn,mail?sub?(uid=bob)";

string mode = args.Length > 0 ? args[0] : "";
bool isStrict = mode == "strict";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The server: tester is the account the test searches as. A password over ldap:// needs
// --allow-plaintext-auth, which strict leaves out.
var serverOptions = new List<string> { "--user", TesterLogin };
if (!isStrict)
{
    serverOptions.Add("--allow-plaintext-auth");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ldap://127.0.0.1:0" },
    ["arguments"] = serverOptions.ToArray(),
});
JsonElement startAnswer = started.StructuredContent!.Value;
string serverId = startAnswer.GetProperty("server_id").GetString()!;
string serverUrl = startAnswer.GetProperty("bound_urls")[0].GetString()!;
await CallServerToolAsync("add_ldap_entries", new() { ["ldif"] = Tree });

if (isStrict)
{
    Console.WriteLine($"bind as tester: {await SearchAsync("ou=people,dc=example,dc=com?cn?sub?(uid=alice)", TesterLogin)}");
    return 0;
}

Console.WriteLine($"before the job: {await SearchAsync(FindBob, TesterLogin)}");

// The job. The agent stands in for it here; yours runs its own code against the server.
await CallServerToolAsync("add_ldap_entries", new() { ["ldif"] = Bob });
bool shouldAddAccount = mode != "entry-only";
if (shouldAddAccount)
{
    await CallServerToolAsync("add_account", new() { ["user"] = "bob", ["password"] = "b0b-pass" });
}

Console.WriteLine($"search as tester: {await SearchAsync(FindBob, TesterLogin)}");
string bobsPassword = mode == "guess" ? "guess" : "b0b-pass";
Console.WriteLine($"bind as bob: {await SearchAsync($"{BobDn}?uid?base", $"{BobDn}:{bobsPassword}")}");

await PrintRecordedEventsAsync();
await PrintExportAsync();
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

static string PresentOrAbsent(string text, string wanted) => text.Contains(wanted) ? "present" : "absent";

// What the server recorded, each read waiting up to 10 seconds for its event.
async Task PrintRecordedEventsAsync()
{
    JsonElement waitedForLogin = await CallServerToolAsync("wait_for_event", new()
    {
        ["kinds"] = new[] { "login_judged" },
        ["account"] = "bob",
        ["timeout_ms"] = 10000,
    });
    JsonElement login = waitedForLogin.GetProperty("event");
    string verdict = login.GetProperty("is_accepted").GetBoolean() ? "accepted" : "refused";
    Console.WriteLine($"recorded: {login.GetProperty("scheme")} {login.GetProperty("mechanism")} {login.GetProperty("account")} {verdict}");

    JsonElement waitedForSeed = await CallServerToolAsync("wait_for_event", new()
    {
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "directory",
        ["name"] = BobDn,
        ["timeout_ms"] = 10000,
    });
    JsonElement seeded = waitedForSeed.GetProperty("event");
    Console.WriteLine($"recorded: {seeded.GetProperty("store")} {seeded.GetProperty("change")} {seeded.GetProperty("name")}");
}

async Task PrintExportAsync()
{
    CallToolResult read = await surl.CallToolAsync("read_directory", new Dictionary<string, object?> { ["server_id"] = serverId });
    string exported = read.StructuredContent!.Value.GetProperty("ldif").GetString()!;
    string bobsEntry = PresentOrAbsent(exported, $"dn: {BobDn}");
    string passwordAttribute = PresentOrAbsent(exported, "userPassword");
    string passwordValue = PresentOrAbsent(exported, "b0b-pass");
    Console.WriteLine($"export: bob {bobsEntry}, userPassword {passwordAttribute}, b0b-pass {passwordValue}");
}

// A surl-mcp tool on this server; its structured answer.
async Task<JsonElement> CallServerToolAsync(string toolName, Dictionary<string, object?> toolArguments)
{
    toolArguments["server_id"] = serverId;
    CallToolResult result = await surl.CallToolAsync(toolName, toolArguments);
    bool isToolError = result.IsError == true;
    if (isToolError)
    {
        throw new InvalidOperationException($"{toolName}: {result.Content.OfType<TextContentBlock>().First().Text}");
    }

    return result.StructuredContent!.Value;
}

// One search through curl-mcp's curl tool, bound as user:password. The entries print as one line,
// each DN with its attributes, so the layout of the LDAP library underneath does not matter; a
// refusal prints curl's exit code.
async Task<string> SearchAsync(string search, string login)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-S", "-u", login, serverUrl + search },
    });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    if (exitCode != 0)
    {
        return $"refused, curl exit {exitCode}";
    }

    string[] entries = DescribeEntriesSorted(ReadStandardOutput(answer.RootElement));
    string entryList = string.Join(" | ", entries);
    return $"{entries.Length} [{entryList}]";
}

// standardOutput is null when curl wrote nothing to it.
static string ReadStandardOutput(JsonElement answer)
{
    JsonElement standardOutput = answer.GetProperty("standardOutput");
    if (standardOutput.ValueKind is not JsonValueKind.Object)
    {
        return "";
    }

    return standardOutput.GetProperty("content").GetString() ?? "";
}

static string[] DescribeEntriesSorted(string searchOutput)
{
    return searchOutput
        .Replace("\r", "")
        .Split("DN: ", StringSplitOptions.RemoveEmptyEntries)
        .Select(DescribeEntryOnOneLine)
        .Order()
        .ToArray();
}

static string DescribeEntryOnOneLine(string entry)
{
    IEnumerable<string> lines = entry
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.Trim());
    return string.Join(", ", lines);
}
