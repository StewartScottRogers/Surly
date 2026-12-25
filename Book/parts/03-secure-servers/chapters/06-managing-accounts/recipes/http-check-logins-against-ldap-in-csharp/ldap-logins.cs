// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# test whose web server holds no passwords for the people: Surl.Api hosts a directory and a web
// server that checks every login it does not hold against it, and the test manages the people in the
// directory alone while both run. server.pem and server.key are in the folder.
// Run: dotnet run ldap-logins.cs [-- <case>]
//   (none)    alice, whom only the directory holds, logs in (the default)
//   starter   carol: not in the directory, then an entry only, then an entry and an account
//   leaver    alice logs in, her directory account is removed, she logs in again
//   events    the starter's logins as the web server judged them
//   shadow    bob, whom the web server also holds with a password of its own
//   no-login  a request with no login
//   entry-password  carol with her password in her directory entry and no directory account
//   own       bob with his directory password, then ops, and how many logins the directory judged
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "run";

// The directory: an LDAP server, its people seeded as entries. Its accounts check binds: alice, bob,
// and svc, the web server's service account. The certificate lets it upgrade with StartTLS.
await using SurlServer directory = await SurlServer.StartAsync(new SurlServerOptions
{
    ListenUrls = { "ldap://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    Accounts =
    {
        new SurlAccount("alice", "wonderland"),
        new SurlAccount("bob", "builder"),
        new SurlAccount("svc", "svcpass"),
    },
    RecordExchanges = true,
});
await directory.Directory.AddEntriesAsync("""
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
// directory, searched as svc. Its own accounts: ops, and an old bob.
File.WriteAllText("svc.pass", "svcpass\n");
string directoryLookup =
    $"ldap://127.0.0.1:{directory.BoundUrl.Port}/ou=people,dc=example,dc=com"
    + ";bind-dn=cn=svc,dc=example,dc=com"
    + ";bind-password-file=svc.pass"
    + ";ca-file=server.pem";
var webOptions = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    Accounts = { new SurlAccount("ops", "opspass"), new SurlAccount("bob", "localpass") },
    AdditionalArguments = { "--user-ldap", directoryLookup },
    RecordExchanges = true,
};
webOptions.Files["report.txt"] = "q3 total: 1200\n"u8.ToArray();
await using SurlServer web = await SurlServer.StartAsync(webOptions);

await using CurlClient client = CurlClient.Create(new CurlClientOptions { Timeout = TimeSpan.FromSeconds(30) });
var trustTheServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = File.ReadAllBytes("server.pem") },
};

switch (scenario)
{
    case "starter":
        await PrintStarterLoginsAsync();
        break;
    case "events":
        await PrintStarterLoginsAsTheWebServerJudgedThemAsync();
        break;
    case "entry-password":
        await PrintLoginWithPasswordInEntryOnlyAsync();
        break;
    case "own":
        await PrintOwnAccountLoginsAsync();
        break;
    case "leaver":
        await PrintLeaverLoginsAsync();
        break;
    case "shadow":
        Console.WriteLine($"bob, directory password: {await FetchReportAsync("bob", "builder")}");
        Console.WriteLine($"bob, the web server's own password: {await FetchReportAsync("bob", "localpass")}");
        break;
    case "no-login":
        Console.WriteLine($"no login: {await FetchReportAsync(null, null)}");
        break;
    default:
        Console.WriteLine($"alice: {await FetchReportAsync("alice", "wonderland")}");
        break;
}

return 0;

// carol logs in three times: not in the directory, with an entry only, with an entry and an account.
async Task<StarterLogins> AdmitStarterStepByStepAsync()
{
    string notInDirectory = await FetchReportAsync("carol", "marvel");
    await directory.Directory.AddEntriesAsync("""
        dn: uid=carol,ou=people,dc=example,dc=com
        objectClass: inetOrgPerson
        uid: carol
        cn: Carol Danvers
        sn: Danvers
        """);
    string entryOnly = await FetchReportAsync("carol", "marvel");
    directory.Accounts.Add("carol", "marvel");
    string entryAndAccount = await FetchReportAsync("carol", "marvel");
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
    var carolsLogins = new SurlEventQuery { Kind = SurlEventKind.LoginJudged, Account = "carol" };
    IEnumerable<LoginJudgedEvent> judgedLogins = web
        .FindEvents(carolsLogins)
        .Cast<LoginJudgedEvent>();
    foreach (LoginJudgedEvent judgedLogin in judgedLogins)
    {
        string verdict = judgedLogin.IsAccepted ? "accepted" : "refused";
        Console.WriteLine($"web judged: {judgedLogin.Scheme} {judgedLogin.Mechanism} {judgedLogin.Account} {verdict}");
    }
}

async Task PrintLoginWithPasswordInEntryOnlyAsync()
{
    await directory.Directory.AddEntriesAsync("""
        dn: uid=carol,ou=people,dc=example,dc=com
        objectClass: inetOrgPerson
        uid: carol
        cn: Carol Danvers
        sn: Danvers
        userPassword: marvel
        """);
    Console.WriteLine($"carol, password in her entry only: {await FetchReportAsync("carol", "marvel")}");
}

async Task PrintOwnAccountLoginsAsync()
{
    Console.WriteLine($"bob, directory password: {await FetchReportAsync("bob", "builder")}");
    Console.WriteLine($"ops: {await FetchReportAsync("ops", "opspass")}");
    var everyLogin = new SurlEventQuery { Kind = SurlEventKind.LoginJudged };
    int loginsTheDirectoryJudged = directory.FindEvents(everyLogin).Count();
    Console.WriteLine($"logins the directory judged: {loginsTheDirectoryJudged}");
}

async Task PrintLeaverLoginsAsync()
{
    Console.WriteLine($"alice: {await FetchReportAsync("alice", "wonderland")}");
    directory.Accounts.Remove("alice");
    Console.WriteLine($"alice, account removed from the directory: {await FetchReportAsync("alice", "wonderland")}");
}

// One GET of the report, with HTTP Basic when a name is given: the status, and the body when it is 200.
async Task<string> FetchReportAsync(string? userName, string? password)
{
    var request = new CurlRequest(HttpMethod.Get, $"{web.BoundUrl}report.txt")
    {
        Tls = trustTheServerCertificate,
        Authentication = userName is null
            ? null
            : new CurlAuthenticationOptions { UserName = userName, Password = password },
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string bodyText = await new StreamReader(body).ReadToEndAsync();
    if (response.StatusCode is not 200)
    {
        return $"{response.StatusCode}";
    }

    return $"200 {bodyText.TrimEnd()}";
}

record StarterLogins(string NotInDirectory, string EntryOnly, string EntryAndAccount);
