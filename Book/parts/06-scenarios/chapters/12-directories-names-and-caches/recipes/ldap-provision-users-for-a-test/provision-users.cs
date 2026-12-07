// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent provisions a set of users for a test: it starts an LDAP server through surl-mcp, adds the
// users in one batch, reads the directory back as LDIF, and searches for each user through curl-mcp.
// Run: dotnet run provision-users.cs [-- <mode>]
//   (no argument)  the set is added, read back, searched for, then the server is reset
//   bad-batch      the set holds one user whose parent does not exist
//   strict         a server without --allow-anonymous, searched with no name and password
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args.Length > 0 ? args[0] : "";
bool isDefaultMode = mode == "";

// The users the test needs: uid, full name and the branch they sit under.
var users = new List<TestUser>
{
    new("ann", "Ann Archer", "ou=people"),
    new("ben", "Ben Baker", "ou=people"),
    new("cat", "Cat Carter", "ou=people"),
};
if (mode == "bad-batch")
{
    users.Add(new("dan", "Dan Dyer", "ou=contractors"));
}

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The server: an empty directory that anyone may search, except in strict mode.
bool shouldAllowAnonymous = mode != "strict";
string[] serverOptions = shouldAllowAnonymous ? ["--allow-anonymous"] : [];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ldap://127.0.0.1:0" },
    ["arguments"] = serverOptions,
});
JsonElement startAnswer = started.StructuredContent!.Value;
string serverId = startAnswer.GetProperty("server_id").GetString()!;
string serverUrl = startAnswer.GetProperty("bound_urls")[0].GetString()!;

CallToolResult added = await surl.CallToolAsync("add_ldap_entries", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["ldif"] = BuildLdifBatch(users),
});
bool wasBatchRefused = added.IsError == true;
if (wasBatchRefused)
{
    Console.WriteLine("added: refused");
}
else
{
    Console.WriteLine($"added: entry_count {added.StructuredContent!.Value.GetProperty("entry_count")}");
    Console.WriteLine($"recorded: {await WaitForBatchAsync(users[^1])}");
}

await PrintDirectoryReadBackAsync();

foreach (TestUser user in users.Take(3))
{
    Console.WriteLine($"search {user.Uid}: {await SearchAsync($"dc=example,dc=com?cn?sub?(uid={user.Uid})")}");
}

if (isDefaultMode)
{
    // Between tests: a reset returns the directory to how the server started, empty.
    await surl.CallToolAsync("reset_server", new Dictionary<string, object?> { ["server_id"] = serverId });
    Console.WriteLine($"after reset, search ann: {await SearchAsync("dc=example,dc=com?cn?sub?(uid=ann)")}");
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

// One LDIF batch: the top of the tree, then one entry per user.
static string BuildLdifBatch(IEnumerable<TestUser> users)
{
    var ldif = new StringBuilder("""
        dn: dc=example,dc=com
        objectClass: domain
        dc: example

        dn: ou=people,dc=example,dc=com
        objectClass: organizationalUnit
        ou: people

        """);
    foreach (TestUser user in users)
    {
        ldif.Append(DescribeUserEntry(user));
    }

    return ldif.ToString();
}

static string DescribeUserEntry(TestUser user)
{
    string surname = user.FullName.Split(' ')[1];
    return $"\ndn: uid={user.Uid},{user.Branch},dc=example,dc=com\n"
        + "objectClass: inetOrgPerson\n"
        + $"uid: {user.Uid}\n"
        + $"cn: {user.FullName}\n"
        + $"sn: {surname}\n"
        + $"userPassword: {user.Uid}-pass\n";
}

// Wait, at most 10 seconds, for the batch to be recorded: the change to the last user's entry.
async Task<string?> WaitForBatchAsync(TestUser lastUser)
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "directory",
        ["name"] = $"uid={lastUser.Uid},ou=people,dc=example,dc=com",
        ["timeout_ms"] = 10000,
    });
    bool hasEvent = waited.StructuredContent!.Value.TryGetProperty("event", out JsonElement recordedEvent);
    if (!hasEvent)
    {
        return "nothing";
    }

    return recordedEvent.GetProperty("change").GetString();
}

// read_directory answers {"ldif": ...}, the directory as LDIF text.
async Task PrintDirectoryReadBackAsync()
{
    CallToolResult read = await surl.CallToolAsync("read_directory", new Dictionary<string, object?> { ["server_id"] = serverId });
    string exported = read.StructuredContent!.Value.GetProperty("ldif").GetString()!;
    string[] distinguishedNames = exported
        .Replace("\r", "")
        .Split('\n')
        .Where(line => line.StartsWith("dn: "))
        .Select(line => line[4..])
        .ToArray();
    Console.WriteLine($"read back: {distinguishedNames.Length} [{string.Join(" | ", distinguishedNames)}]");

    string passwordAttribute = exported.Contains("userPassword") ? "present" : "absent";
    Console.WriteLine($"read back: userPassword {passwordAttribute}");
}

// One anonymous search (an empty name and password, curl's -u :) through curl-mcp's curl tool.
// The entries print as one line, so the layout of the LDAP library underneath does not matter;
// a failure prints curl's exit code.
async Task<string> SearchAsync(string search)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-S", "-u", ":", serverUrl + search },
    });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    if (exitCode != 0)
    {
        return $"curl exit {exitCode}";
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

// A user the test needs: the uid, the full name, and the branch of the tree the entry sits under.
record TestUser(string Uid, string FullName, string Branch);
