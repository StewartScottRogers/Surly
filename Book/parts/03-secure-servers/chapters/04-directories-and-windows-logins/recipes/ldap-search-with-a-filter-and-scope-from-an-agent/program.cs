// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent seeds a directory with surl-mcp and searches it by base, scope, filter and attributes with
// curl-mcp, over the official MCP SDK. Run: dotnet run program.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The directory: two branches under dc=example,dc=com, as LDIF text.
const string Ldif = """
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
    mail: alice@example.com

    dn: cn=bob,ou=people,dc=example,dc=com
    objectClass: person
    cn: bob
    sn: Builder
    mail: bob@example.com

    dn: ou=groups,dc=example,dc=com
    objectClass: organizationalUnit
    ou: groups

    dn: cn=staff,ou=groups,dc=example,dc=com
    objectClass: groupOfNames
    cn: staff
    member: cn=alice,ou=people,dc=example,dc=com
    """;

// surl-mcp: an LDAP server that answers searches without a bind, and one that does not. Both start empty.
LdapServer server = await StartLdapServerAsync(surl, "--allow-anonymous");
LdapServer strict = await StartLdapServerAsync(surl);
JsonElement seeded = await AddEntriesAsync(surl, server, Ldif);
Console.WriteLine($"add_ldap_entries: {seeded}");

await SearchAsync(curl, server, "one, (sn=B*)", "ou=people,dc=example,dc=com?mail?one?(sn=B*)");
await SearchAsync(curl, server, "base", "ou=people,dc=example,dc=com?ou?base?(objectClass=*)");
await SearchAsync(curl, server, "one from the top", "dc=example,dc=com?ou?one?(objectClass=organizationalUnit)");
await SearchAsync(curl, server, "sub, (cn=staff)", "dc=example,dc=com?cn?sub?(cn=staff)");
await SearchAsync(curl, server, "one, (cn=staff)", "dc=example,dc=com?cn?one?(cn=staff)");
await SearchAsync(curl, server, "and", "dc=example,dc=com?cn?sub?(&(objectClass=person)(mail=*example.com))");
await SearchAsync(curl, server, "not", "ou=people,dc=example,dc=com?cn?one?(!(cn=bob))");
await SearchAsync(curl, server, "no match", "ou=people,dc=example,dc=com?cn?one?(cn=zed)");
await SearchAsync(curl, server, "missing base", "ou=nowhere,dc=example,dc=com?cn?one?(cn=alice)");
await SearchAsync(curl, strict, "strict", "dc=example,dc=com?cn?sub?(cn=alice)");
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

// start_server: the answer has the server's id and the URL it bound.
static async Task<LdapServer> StartLdapServerAsync(McpClient surl, params string[] serverOptions)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "ldap://127.0.0.1:0" },
        ["arguments"] = serverOptions,
    });
    JsonElement answer = started.StructuredContent!.Value;
    string serverId = answer.GetProperty("server_id").GetString()!;
    string serverUrl = answer.GetProperty("bound_urls")[0].GetString()!;
    return new LdapServer(serverId, serverUrl);
}

static async Task<JsonElement> AddEntriesAsync(McpClient surl, LdapServer server, string ldif)
{
    CallToolResult added = await surl.CallToolAsync("add_ldap_entries", new Dictionary<string, object?>
    {
        ["server_id"] = server.Id,
        ["ldif"] = ldif,
    });
    return added.StructuredContent!.Value;
}

// curl-mcp's curl tool runs curl's own arguments and answers in text, as JSON. -u guest:guest is made up.
// Each entry prints on one line, its DN and attributes, and the exit code stands for the error message,
// so neither the layout nor the wording of the LDAP library underneath matters.
static async Task SearchAsync(McpClient curl, LdapServer server, string label, string search)
{
    string[] curlArguments = ["-s", "-S", "-u", "guest:guest", server.Url + search];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = ReadJsonAnswer(result);
    string searchOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string[] entries = DescribeEntries(searchOutput);
    string entryList = string.Join(" | ", entries);
    Console.WriteLine($"{label}: {entries.Length} [{entryList}] exit {answer.GetProperty("exitCode")}");
}

static string[] DescribeEntries(string searchOutput)
{
    return searchOutput
        .Replace("\r", "")
        .Split("DN: ", StringSplitOptions.RemoveEmptyEntries)
        .Select(DescribeEntryOnOneLine)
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

// A running surl-mcp server: the id that later calls name, and the ldap:// URL it bound.
record LdapServer(string Id, string Url);
