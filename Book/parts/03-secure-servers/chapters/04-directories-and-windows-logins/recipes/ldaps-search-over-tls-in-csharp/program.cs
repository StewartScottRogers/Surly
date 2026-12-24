// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Binds to an LDAP directory with a password over LDAPS, and over plain LDAP, with Surl.Api and Curl.Api,
// in one process. Run: dotnet run program.cs
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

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

// One server, an ldaps and an ldap listener on one directory and one account, nothing loosened.
var options = new SurlServerOptions
{
    ListenUrls = { "ldaps://127.0.0.1:0", "ldap://127.0.0.1:0" },
    SelfSigned = true,
    Accounts = { new SurlAccount("alice", "s3cret") },
};
await using SurlServer server = await SurlServer.StartAsync(options);
await server.Directory.AddEntriesAsync(Ldif);
string ldapsUrl = server.BoundUrls[0].ToString();
string ldapUrl = server.BoundUrls[1].ToString();

await using CurlClient client = CurlClient.Create();
var skipCertificateCheck = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { VerifyPeer = false, VerifyHost = false },
};
byte[] serverCertificate = Encoding.ASCII.GetBytes(server.SelfSignedCertificatePem!);
var trustServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = serverCertificate },
};

await BindAsAliceAsync(client, "ldaps, right password", ldapsUrl + BobsMailSearch, "s3cret", skipCertificateCheck);
await BindAsAliceAsync(client, "ldaps, wrong password", ldapsUrl + BobsMailSearch, "guess", skipCertificateCheck);
await BindAsAliceAsync(client, "ldap, right password", ldapUrl + BobsMailSearch, "s3cret", tls: null);
await BindAsAliceAsync(client, "ldap, wrong password", ldapUrl + BobsMailSearch, "guess", tls: null);
await BindAsAliceAsync(client, "ldaps, certificate checked", ldapsUrl + BobsMailSearch, "s3cret", tls: null);
await BindAsAliceAsync(client, "ldaps, certificate trusted", ldapsUrl + BobsMailSearch, "s3cret", trustServerCertificate);
return 0;

// One search with a simple bind as alice; prints the entry's attribute lines, or the curl error code thrown.
static async Task BindAsAliceAsync(CurlClient client, string label, string url, string password, CurlTlsOptions? tls)
{
    CurlRequest request = BuildAliceRequest(url, password, tls);
    try
    {
        string searchOutput = await ReadBodyAsync(client, request);
        Console.WriteLine($"{label}: {JoinLinesWithCommas(searchOutput)}");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{label}: CurlException {(int)failure.Code} {failure.Code}: {failure.Message}");
    }
}

// Without TLS options the request keeps the client's defaults, which check the certificate.
static CurlRequest BuildAliceRequest(string url, string password, CurlTlsOptions? tls)
{
    var request = new CurlRequest(HttpMethod.Get, url)
    {
        Authentication = new CurlAuthenticationOptions { UserName = "alice", Password = password },
    };
    if (tls is null)
    {
        return request;
    }

    return request with { Tls = tls };
}

static async Task<string> ReadBodyAsync(CurlClient client, CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
}

static string JoinLinesWithCommas(string text)
{
    IEnumerable<string> lines = text
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.Trim());
    return string.Join(", ", lines);
}
