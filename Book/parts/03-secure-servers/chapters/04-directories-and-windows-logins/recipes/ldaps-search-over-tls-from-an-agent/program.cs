// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a directory that takes a password bind over LDAPS and refuses it over plain LDAP with
// surl-mcp, and binds to both with curl-mcp, over the official MCP SDK. Run: dotnet run program.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. server.pem and
// server.key, a certificate and key for 127.0.0.1, are in it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The directory starts empty; add_ldap_entries puts two entries into it from LDIF text.
const string Ldif = """
    dn: dc=example,dc=com
    objectClass: domain
    dc: example

    dn: cn=bob,dc=example,dc=com
    objectClass: person
    cn: bob
    mail: bob@example.com
    """;
const string BobsMailSearch = "dc=example,dc=com?mail?sub?(cn=bob)";

// surl-mcp: one server, an ldaps and an ldap listener, one account, nothing loosened.
JsonElement server = await StartDirectoryServerAsync(surl);
JsonElement boundUrls = server.GetProperty("bound_urls");
string ldapsUrl = boundUrls[0].GetString()!;
string ldapUrl = boundUrls[1].GetString()!;
string serverId = server.GetProperty("server_id").GetString()!;

JsonElement added = await AddEntriesAsync(surl, serverId, Ldif);
Console.WriteLine($"add_ldap_entries: {added}");

await BindAsync(curl, "ldaps, right password", "-k", "-u", "alice:s3cret", ldapsUrl + BobsMailSearch);
await BindAsync(curl, "ldaps, wrong password", "-k", "-u", "alice:guess", ldapsUrl + BobsMailSearch);
await BindAsync(curl, "ldap, right password", "-u", "alice:s3cret", ldapUrl + BobsMailSearch);
await BindAsync(curl, "ldap, wrong password", "-u", "alice:guess", ldapUrl + BobsMailSearch);
await BindAsync(curl, "ldaps, certificate checked", "-u", "alice:s3cret", ldapsUrl + BobsMailSearch);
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

static async Task<JsonElement> StartDirectoryServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "ldaps://127.0.0.1:0", "ldap://127.0.0.1:0" },
        ["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key", "--user", "alice:s3cret" },
    });
    return started.StructuredContent!.Value;
}

static async Task<JsonElement> AddEntriesAsync(McpClient surl, string serverId, string ldif)
{
    CallToolResult added = await surl.CallToolAsync("add_ldap_entries", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["ldif"] = ldif,
    });
    return added.StructuredContent!.Value;
}

// curl-mcp's curl tool runs curl's own arguments and answers in text, as JSON. -k skips the check of the
// certificate. The program prints the exit code and which of two refusals the error message names; the rest
// of the wording is the LDAP library's.
static async Task BindAsync(McpClient curl, string label, params string[] bindArguments)
{
    string[] curlArguments = ["-s", "-S", .. bindArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = ReadJsonAnswer(result);
    string searchOutput = ReadStreamContent(answer, "standardOutput").Replace("\r", "");
    string entryLines = JoinLinesWithCommas(searchOutput);
    string refusal = NameTheRefusal(ReadStreamContent(answer, "standardError"));
    Console.WriteLine($"{label}: [{entryLines}] exit {answer.GetProperty("exitCode")} {refusal}".TrimEnd());
}

static string ReadStreamContent(JsonElement answer, string streamName)
{
    return answer.GetProperty(streamName).GetProperty("content").GetString()!;
}

static string JoinLinesWithCommas(string text)
{
    IEnumerable<string> lines = text
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.Trim());
    return string.Join(", ", lines);
}

// The phrase that tells the two refusals apart, or nothing when the message names neither.
static string NameTheRefusal(string errorMessage)
{
    string[] knownRefusals = ["Confidentiality Required", "Invalid Credentials"];
    return knownRefusals.FirstOrDefault(refusal => errorMessage.Contains(refusal)) ?? "";
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
