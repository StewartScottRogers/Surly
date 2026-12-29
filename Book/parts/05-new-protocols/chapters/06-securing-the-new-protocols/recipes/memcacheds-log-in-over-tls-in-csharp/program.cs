// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A Memcached server with TLS and one account inside the test, and a client that logs in to it.
// Run: dotnet run program.cs -- <user> <password> [untrusted]
//   "none" as the user sends no login; "untrusted" leaves the certificate untrusted.
#:package Surly.Surl.Api@0.4.0-preview.38
#:package Surly.Curl.Api@0.4.0-preview.33

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string user = args[0];
string password = args[1];
bool isCertificateTrusted = !args.Contains("untrusted");

// The server: TLS from the first byte, and one account. No loosening option is needed.
var options = new SurlServerOptions
{
    ListenUrls = { "memcacheds://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    Accounts = { new SurlAccount("alice", "s3cret") },
};
await using SurlServer server = await SurlServer.StartAsync(options);

// Seeding needs no login: the server holds the value for the test.
await server.MemcachedItems.SetAsync("greeting", "hello");

// The client: the certificate to trust, and the login (curl --cacert and -u).
var originTrust = new CurlTlsPeerOptions { CertificateAuthorityFile = isCertificateTrusted ? "server.pem" : null };
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = new CurlTlsOptions { Origin = originTrust } });
CurlAuthenticationOptions? login = user == "none"
    ? null
    : new CurlAuthenticationOptions { UserName = user, Password = password };
var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}get/greeting") { Authentication = login };
try
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string value = await new StreamReader(body).ReadToEndAsync();
    Console.WriteLine($"read: {value}");
    return 0;
}
catch (CurlException refused)
{
    Console.WriteLine($"refused: curl code {(int)refused.Code} {refused.Code}: {refused.Message}");
    return (int)refused.Code;
}
