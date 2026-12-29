// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Searches an LDAP directory by base, scope, filter and attributes with Surl.Api and Curl.Api, in one process.
// Run: dotnet run program.cs
#:package Surly.Surl.Api@0.4.0-preview.38
#:package Surly.Curl.Api@0.4.0-preview.34

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

// The directory: two branches under dc=example,dc=com, seeded as LDIF text into a running server.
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

var anonymousOptions = new SurlServerOptions { ListenUrls = { "ldap://127.0.0.1:0" }, AllowAnonymous = true };
await using SurlServer server = await SurlServer.StartAsync(anonymousOptions);
await server.Directory.AddEntriesAsync(Ldif);
await using CurlClient client = CurlClient.Create();

await SearchAsync(client, server, "one, (sn=B*)", "ou=people,dc=example,dc=com?mail?one?(sn=B*)");
await SearchAsync(client, server, "base", "ou=people,dc=example,dc=com?ou?base?(objectClass=*)");
await SearchAsync(client, server, "one from the top", "dc=example,dc=com?ou?one?(objectClass=organizationalUnit)");
await SearchAsync(client, server, "sub, (cn=staff)", "dc=example,dc=com?cn?sub?(cn=staff)");
await SearchAsync(client, server, "one, (cn=staff)", "dc=example,dc=com?cn?one?(cn=staff)");
await SearchAsync(client, server, "and", "dc=example,dc=com?cn?sub?(&(objectClass=person)(mail=*example.com))");
await SearchAsync(client, server, "not", "ou=people,dc=example,dc=com?cn?one?(!(cn=bob))");
await SearchAsync(client, server, "no match", "ou=people,dc=example,dc=com?cn?one?(cn=zed)");
await SearchAsync(client, server, "missing base", "ou=nowhere,dc=example,dc=com?cn?one?(cn=alice)");

// Without AllowAnonymous the same search is refused: no account has this login.
var strictOptions = new SurlServerOptions { ListenUrls = { "ldap://127.0.0.1:0" } };
await using SurlServer strict = await SurlServer.StartAsync(strictOptions);
await SearchAsync(client, strict, "strict", "dc=example,dc=com?cn?sub?(cn=alice)");
return 0;

// One search with a made-up login, which AllowAnonymous accepts unchecked. The entries print as one line,
// each DN with its attributes, so the layout of the LDAP library underneath does not matter.
static async Task SearchAsync(CurlClient client, SurlServer server, string label, string search)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{search}")
    {
        Authentication = new CurlAuthenticationOptions { UserPassword = "guest:guest" },
    };
    try
    {
        string searchOutput = await ReadBodyAsync(client, request);
        string[] entries = DescribeEntries(searchOutput);
        string entryList = string.Join(" | ", entries);
        Console.WriteLine($"{label}: {entries.Length} [{entryList}]");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{label}: CurlException {(int)failure.Code} {failure.Code}");
    }
}

static async Task<string> ReadBodyAsync(CurlClient client, CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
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
