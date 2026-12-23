// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Tests a provisioning job against an in-process LDAP server: the job adds bob's entry and his
// account, the test finds the entry by search and binds as it, then reads what the server recorded.
// Run: dotnet run provision-and-bind.cs [-- <mode>]
//   (no argument)  the job adds the entry and the account; bob binds with his password
//   guess          the same, but bob binds with a wrong password
//   entry-only     the job adds the entry, userPassword included, but no account
//   strict         a server that keeps the default and refuses a password sent in clear
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Protocol.Abstractions;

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

const string FindBob = "ou=people,dc=example,dc=com?cn,mail?sub?(uid=bob)";

string mode = args.Length > 0 ? args[0] : "";
bool isStrict = mode == "strict";

// The server: tester is the account the test searches as; RecordExchanges keeps the events.
var serverOptions = new SurlServerOptions
{
    ListenUrls = { "ldap://127.0.0.1:0" },
    Accounts = { new SurlAccount("tester", "t3st-pass") },
    AllowPlaintextAuthentication = !isStrict,
    RecordExchanges = true,
};
await using SurlServer server = await SurlServer.StartAsync(serverOptions);
await using CurlClient client = CurlClient.Create();
await server.Directory.AddEntriesAsync(Tree);

if (isStrict)
{
    Console.WriteLine($"bind as tester: {await SearchAsync("ou=people,dc=example,dc=com?cn?sub?(uid=alice)", "tester", "t3st-pass")}");
    return 0;
}

Console.WriteLine($"before the job: {await SearchAsync(FindBob, "tester", "t3st-pass")}");

// The job. The test stands in for it here; yours runs its own code against the server.
await server.Directory.AddEntriesAsync(Bob);
bool shouldAddAccount = mode != "entry-only";
if (shouldAddAccount)
{
    server.Accounts.Add("bob", "b0b-pass");
}

Console.WriteLine($"search as tester: {await SearchAsync(FindBob, "tester", "t3st-pass")}");
string bobsPassword = mode == "guess" ? "guess" : "b0b-pass";
Console.WriteLine($"bind as bob: {await SearchAsync($"{BobDn}?uid?base", BobDn, bobsPassword)}");

await PrintRecordedEventsAsync();

string exported = await server.Directory.ExportLdifAsync();
string bobsEntry = PresentOrAbsent(exported, $"dn: {BobDn}");
string passwordAttribute = PresentOrAbsent(exported, "userPassword");
string passwordValue = PresentOrAbsent(exported, "b0b-pass");
Console.WriteLine($"export: bob {bobsEntry}, userPassword {passwordAttribute}, b0b-pass {passwordValue}");
return 0;

static string PresentOrAbsent(string text, string wanted) => text.Contains(wanted) ? "present" : "absent";

// What the server recorded, each read waiting up to 10 seconds for its event.
async Task PrintRecordedEventsAsync()
{
    var bobsLogin = new SurlEventQuery { Kind = SurlEventKind.LoginJudged, Account = "bob" };
    var login = (LoginJudgedEvent)await server.WaitForEventAsync(bobsLogin, TimeSpan.FromSeconds(10));
    string verdict = login.IsAccepted ? "accepted" : "refused";
    Console.WriteLine($"recorded: {login.Scheme} {login.Mechanism} {login.Account} {verdict}");

    var bobsEntryAdded = new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Directory, Name = BobDn };
    var seeded = (StoreChangedEvent)await server.WaitForEventAsync(bobsEntryAdded, TimeSpan.FromSeconds(10));
    Console.WriteLine($"recorded: {seeded.Store} {seeded.Change} {seeded.Name}");
}

// One search, bound as the given name and password. The entries print as one line, each DN with its
// attributes, so the layout of the LDAP library underneath does not matter; a refusal prints its code.
async Task<string> SearchAsync(string search, string userName, string secret)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{search}")
    {
        Authentication = new CurlAuthenticationOptions { UserName = userName, Password = secret },
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string searchOutput = await new StreamReader(body).ReadToEndAsync();
        string[] entries = DescribeEntriesSorted(searchOutput);
        string entryList = string.Join(" | ", entries);
        return $"{entries.Length} [{entryList}]";
    }
    catch (CurlException failure)
    {
        return $"refused, CurlException {(int)failure.Code} {failure.Code}";
    }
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
