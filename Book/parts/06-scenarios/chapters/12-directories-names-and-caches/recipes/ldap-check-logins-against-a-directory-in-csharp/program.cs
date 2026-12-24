// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# test of an app whose users live in LDAP: Surl.Api hosts a directory, seeded with the people, and a
// web server that checks the logins it does not hold against that directory; Curl.Api logs in as one of
// the directory's users. server.pem and server.key are in the folder.
// Run: dotnet run program.cs [-- <case>]
//   (none)    alice logs in with her directory password (the default)
//   wrong-password   alice with a password the directory does not hold for her
//   unknown-login    carol, whom the directory does not hold
//   no-login         a request with no login
//   events    what each server recorded about alice's login
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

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

string scenario = args.Length > 0 ? args[0] : "run";

// The directory: an LDAP server, seeded at run time with the people. Its accounts check binds: alice,
// bob, and svc, the web server's service account. The certificate lets it upgrade with StartTLS.
await using SurlServer directory = await SurlServer.StartAsync(new SurlServerOptions
{
    ListenUrls = { "ldap://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    Accounts = { new SurlAccount("alice", "wonderland"), new SurlAccount("bob", "builder"), new SurlAccount("svc", "svcpass") },
    RecordExchanges = true,
});
await directory.Directory.AddEntriesAsync(People);

// The web server: the report over HTTPS, ops its one account of its own, every other login checked
// against the directory, searched as svc, whose password is read from a file.
File.WriteAllText("svc.pass", "svcpass\n");
string directoryLogins =
    $"ldap://127.0.0.1:{directory.BoundUrl.Port}/ou=people,dc=example,dc=com;bind-dn=cn=svc,dc=example,dc=com;bind-password-file=svc.pass;ca-file=server.pem";
var webOptions = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    Accounts = { new SurlAccount("ops", "opspass") },
    AdditionalArguments = { "--user-ldap", directoryLogins },
    RecordExchanges = true,
};
webOptions.Files["report.txt"] = "q3 total: 1200\n"u8.ToArray();
await using SurlServer web = await SurlServer.StartAsync(webOptions);

await using CurlClient client = CurlClient.Create(new CurlClientOptions { Timeout = TimeSpan.FromSeconds(30) });
var trustServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = File.ReadAllBytes("server.pem") },
};

switch (scenario)
{
    case "wrong-password":
        Console.WriteLine($"alice, wrong password: {await GetReportAsync("alice", "queenofhearts")}");
        break;
    case "unknown-login":
        Console.WriteLine($"carol: {await GetReportAsync("carol", "x")}");
        break;
    case "no-login":
        Console.WriteLine($"no login: {await GetReportAsync(null, null)}");
        break;
    case "events":
        Console.WriteLine($"alice: {await GetReportAsync("alice", "wonderland")}");
        await PrintJudgedLoginsAsync();
        break;
    default:
        Console.WriteLine($"alice: {await GetReportAsync("alice", "wonderland")}");
        Console.WriteLine($"bob: {await GetReportAsync("bob", "builder")}");
        break;
}

return 0;

// One GET of the report, with HTTP Basic when a name is given: the status, and the body when it is 200.
async Task<string> GetReportAsync(string? userName, string? password)
{
    bool hasLogin = userName is not null;
    var request = new CurlRequest(HttpMethod.Get, $"{web.BoundUrl}report.txt")
    {
        Tls = trustServerCertificate,
        Authentication = hasLogin ? new CurlAuthenticationOptions { UserName = userName, Password = password } : null,
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string report = await new StreamReader(body).ReadToEndAsync();
    if (response.StatusCode != 200)
    {
        return $"{response.StatusCode}";
    }

    return $"200 {report.TrimEnd()}";
}

// The web server judged alice's login; the directory judged two binds on one connection.
async Task PrintJudgedLoginsAsync()
{
    PrintJudgedLogins("web", web);

    // A harness concession: the directory's exchange ends after the HTTP response is sent.
    var directoryExchangeEnded = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded, Scheme = "ldap" };
    await directory.WaitForEventAsync(directoryExchangeEnded, TimeSpan.FromSeconds(10));
    PrintJudgedLogins("directory", directory);
}

static void PrintJudgedLogins(string label, SurlServer server)
{
    var judgedLogins = new SurlEventQuery { Kind = SurlEventKind.LoginJudged };
    IEnumerable<LoginJudgedEvent> logins = server
        .FindEvents(judgedLogins)
        .OfType<LoginJudgedEvent>();
    foreach (LoginJudgedEvent login in logins)
    {
        string verdict = login.IsAccepted ? "accepted" : "refused";
        Console.WriteLine($"{label}: {login.Scheme} {login.Account} {verdict}");
    }
}
