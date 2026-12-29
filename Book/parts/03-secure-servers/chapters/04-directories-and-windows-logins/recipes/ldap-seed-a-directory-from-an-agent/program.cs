// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent seeds the directory of a running surl-mcp server in steps, reads it back with read_directory,
// and searches it with curl-mcp, over the official MCP SDK. Run: dotnet run program.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The first batch is the tree's top and alice; the second adds bob, whose entry holds a password.
const string First = """
    dn: dc=example,dc=com
    objectClass: domain
    dc: example

    dn: ou=people,dc=example,dc=com
    objectClass: organizationalUnit
    ou: people

    dn: cn=alice,ou=people,dc=example,dc=com
    objectClass: person
    cn: alice
    sn: Liddell
    """;
const string Second = """
    dn: cn=bob,ou=people,dc=example,dc=com
    objectClass: person
    cn: bob
    sn: Builder
    userPassword: b0bpass
    """;

// A batch is all or none: carol is fine, dave's parent does not exist.
const string Mixed = """
    dn: cn=carol,ou=people,dc=example,dc=com
    objectClass: person
    cn: carol
    sn: Singer

    dn: cn=dave,ou=nowhere,dc=example,dc=com
    objectClass: person
    cn: dave
    sn: Digger
    """;

const string People = "dc=example,dc=com?cn?sub?(objectClass=person)";

// surl-mcp: an LDAP server that answers searches without a bind. Its directory starts empty.
RunningServer server = await StartServerAsync(surl, "ldap://127.0.0.1:0", "--allow-anonymous");
Console.WriteLine($"empty: {await SearchAsync(curl, server, People)}");

Console.WriteLine($"first batch: {await SeedAsync(surl, server, First)}");
Console.WriteLine($"after the first batch: {await SearchAsync(curl, server, People)}");
Console.WriteLine($"second batch: {await SeedAsync(surl, server, Second)}");
Console.WriteLine($"after the second batch: {await SearchAsync(curl, server, People)}");

Console.WriteLine($"mixed batch: {await SeedAsync(surl, server, Mixed)}");
Console.WriteLine($"carol after it: {await SearchAsync(curl, server, "dc=example,dc=com?cn?sub?(cn=carol)")}");
string aliceAlone = First[First.IndexOf("dn: cn=alice")..];
Console.WriteLine($"alice again: {await SeedAsync(surl, server, aliceAlone)}");
Console.WriteLine($"not LDIF: {await SeedAsync(surl, server, "this is not LDIF")}");

// read_directory answers the directory as LDIF, without going over LDAP.
string exported = await ReadDirectoryAsync(surl, server);
string alice = PresentOrAbsent(exported, "cn=alice,ou=people");
string bob = PresentOrAbsent(exported, "cn=bob,ou=people");
string passwordAttribute = PresentOrAbsent(exported, "userPassword");
string bobsPassword = PresentOrAbsent(exported, "b0bpass");
Console.WriteLine($"read_directory: alice {alice}, bob {bob}, userPassword {passwordAttribute}, b0bpass {bobsPassword}");

// A server with no LDAP listener has no directory to seed.
RunningServer webServer = await StartServerAsync(surl, "http://127.0.0.1:0");
Console.WriteLine($"http server: {await SeedAsync(surl, webServer, First)}");

// A second LDAP server has a directory of its own, empty again.
RunningServer otherServer = await StartServerAsync(surl, "ldap://127.0.0.1:0", "--allow-anonymous");
Console.WriteLine($"another server: {await SearchAsync(curl, otherServer, People)}");
return 0;

static string PresentOrAbsent(string text, string wanted) => text.Contains(wanted) ? "present" : "absent";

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

// start_server: the answer has the server's id and the URL it bound.
static async Task<RunningServer> StartServerAsync(McpClient surl, string listenUrl, params string[] serverOptions)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { listenUrl },
        ["arguments"] = serverOptions,
    });
    JsonElement answer = started.StructuredContent!.Value;
    string serverId = answer.GetProperty("server_id").GetString()!;
    string serverUrl = answer.GetProperty("bound_urls")[0].GetString()!;
    return new RunningServer(serverId, serverUrl);
}

// add_ldap_entries: the entry count it added, or "refused" when the tool answers an error.
static async Task<string> SeedAsync(McpClient surl, RunningServer server, string ldif)
{
    CallToolResult result = await surl.CallToolAsync("add_ldap_entries", new Dictionary<string, object?>
    {
        ["server_id"] = server.Id,
        ["ldif"] = ldif,
    });
    bool isRefused = result.IsError == true;
    if (isRefused)
    {
        return "refused";
    }

    JsonElement entryCount = result.StructuredContent!.Value.GetProperty("entry_count");
    return $"entry_count {entryCount}";
}

static async Task<string> ReadDirectoryAsync(McpClient surl, RunningServer server)
{
    CallToolResult read = await surl.CallToolAsync("read_directory", new Dictionary<string, object?> { ["server_id"] = server.Id });
    return read.Content.OfType<TextContentBlock>().Single().Text;
}

// curl-mcp's curl tool runs curl's own arguments and answers in text, as JSON. -u gives a made-up
// bind. Each entry prints on one line, its DN and attributes, sorted, and the exit code stands for the
// error message, so neither the layout nor the wording of the LDAP library underneath matters.
static async Task<string> SearchAsync(McpClient curl, RunningServer server, string search)
{
    string[] curlArguments = ["-s", "-S", "-u", "guest:guest", server.Url + search];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = ReadJsonAnswer(result);
    string[] entries = DescribeEntriesSorted(ReadStandardOutput(answer));
    string entryList = string.Join(" | ", entries);
    return $"{entries.Length} [{entryList}] exit {answer.GetProperty("exitCode")}";
}

// standardOutput is null when curl wrote nothing to it.
static string ReadStandardOutput(JsonElement answer)
{
    JsonElement standardOutput = answer.GetProperty("standardOutput");
    if (standardOutput.ValueKind is not JsonValueKind.Object)
    {
        return "";
    }

    return standardOutput.GetProperty("content").GetString()!;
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

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

// A running surl-mcp server: the id that later calls name, and the first URL it bound.
record RunningServer(string Id, string Url);
