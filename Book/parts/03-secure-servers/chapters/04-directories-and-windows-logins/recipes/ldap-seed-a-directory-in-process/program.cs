// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Seeds the LDAP directory of a running Surl.Api server from LDIF text, in steps, and reads it back
// two ways: searched over LDAP with Curl.Api, and exported as LDIF. Run: dotnet run program.cs
#:package Surly.Surl.Api@0.4.0-preview.38
#:package Surly.Curl.Api@0.4.0-preview.33

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

// Each test seeds the people it needs. The first batch is the tree's top and alice.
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

// The second batch adds bob to the running server. His entry holds a password.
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

var options = new SurlServerOptions { ListenUrls = { "ldap://127.0.0.1:0" }, AllowAnonymous = true };
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();

Console.WriteLine($"empty: {await SearchAsync(client, server, People)}");

await server.Directory.AddEntriesAsync(First);
Console.WriteLine($"after the first batch: {await SearchAsync(client, server, People)}");

await server.Directory.AddEntriesAsync(Second);
Console.WriteLine($"after the second batch: {await SearchAsync(client, server, People)}");

Console.WriteLine($"mixed batch: {await SeedAsync(server, Mixed)}");
Console.WriteLine($"carol after it: {await SearchAsync(client, server, "dc=example,dc=com?cn?sub?(cn=carol)")}");
string aliceAlone = First.Split("\n\n")[2];
Console.WriteLine($"alice again: {await SeedAsync(server, aliceAlone)}");
Console.WriteLine($"not LDIF: {await SeedAsync(server, "this is not LDIF")}");

string exported = await server.Directory.ExportLdifAsync();
string alice = PresentOrAbsent(exported, "cn=alice,ou=people");
string bob = PresentOrAbsent(exported, "cn=bob,ou=people");
string passwordAttribute = PresentOrAbsent(exported, "userPassword");
string bobsPassword = PresentOrAbsent(exported, "b0bpass");
Console.WriteLine($"export: alice {alice}, bob {bob}, userPassword {passwordAttribute}, b0bpass {bobsPassword}");

// A second server is its own directory, empty again.
await using SurlServer other = await SurlServer.StartAsync(options);
Console.WriteLine($"another server: {await SearchAsync(client, other, People)}");
return 0;

static string PresentOrAbsent(string text, string wanted) => text.Contains(wanted) ? "present" : "absent";

// Seeds a batch and says what happened: nothing thrown, or SurlSeedRefusedException.
static async Task<string> SeedAsync(SurlServer server, string ldif)
{
    try
    {
        await server.Directory.AddEntriesAsync(ldif);
        return "added";
    }
    catch (SurlSeedRefusedException)
    {
        return "refused";
    }
}

// One search with a made-up login, which AllowAnonymous accepts unchecked. The entries print as
// one line, each DN with its attributes, sorted, so the layout of the LDAP library underneath does
// not matter.
static async Task<string> SearchAsync(CurlClient client, SurlServer server, string search)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{search}")
    {
        Authentication = new CurlAuthenticationOptions { UserPassword = "guest:guest" },
    };
    try
    {
        string searchOutput = await ReadBodyAsync(client, request);
        string[] entries = DescribeEntriesSorted(searchOutput);
        string entryList = string.Join(" | ", entries);
        return $"{entries.Length} [{entryList}]";
    }
    catch (CurlException failure)
    {
        return $"CurlException {(int)failure.Code} {failure.Code}";
    }
}

static async Task<string> ReadBodyAsync(CurlClient client, CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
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
