// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves HTTPS and plain HTTP with Basic as the only method, and tries both with Curl.Api, in one process.
// Run: dotnet run program.cs
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Surl.Api;

// One server, two listeners, one account, Basic the only method on offer.
var options = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0", "http://127.0.0.1:0" },
    SelfSigned = true,
    AuthenticationMethods = ["basic"],
    Accounts = { new SurlAccount("alice", "s3cret") },
};
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
string httpsFileUrl = server.BoundUrls[0] + "hello.txt";
string httpFileUrl = server.BoundUrls[1] + "hello.txt";

// The client trusts exactly the certificate the server made, so TLS verification stays on.
byte[] serverCertificate = Encoding.ASCII.GetBytes(server.SelfSignedCertificatePem!);
var trustServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = serverCertificate },
};
await using CurlClient client = CurlClient.Create();

await ShowLoginAttemptAsync("https, right password", httpsFileUrl, "alice", "s3cret", tls: trustServerCertificate);
await ShowLoginAttemptAsync("https, wrong password", httpsFileUrl, "alice", "guess", tls: trustServerCertificate);
await ShowLoginAttemptAsync("https, no login", httpsFileUrl, null, null, tls: trustServerCertificate);
await ShowLoginAttemptAsync("http, right password", httpFileUrl, "alice", "s3cret", tls: null);
await ShowLoginAttemptAsync("http, wrong password", httpFileUrl, "alice", "guess", tls: null);
await ShowLoginAttemptAsync("http, no login", httpFileUrl, null, null, tls: null);
return 0;

// One GET: prints the status, the WWW-Authenticate headers the answer carries, and the body if it was 200
// (a refusal's body is one line naming its status).
async Task ShowLoginAttemptAsync(string label, string url, string? user, string? password, CurlTlsOptions? tls)
{
    CurlRequest request = BuildRequest(url, user, password, tls);
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string bodyText = await new StreamReader(body).ReadToEndAsync();

    IEnumerable<string> challenges = response.Headers
        .Where(header => header.Key.Equals("WWW-Authenticate", StringComparison.OrdinalIgnoreCase))
        .Select(header => header.Value);
    string offeredMethods = string.Join("; ", challenges);

    bool wasFileServed = response.StatusCode == 200;
    string printedBody = wasFileServed ? bodyText : "";
    Console.WriteLine($"{label}: {response.StatusCode} [{offeredMethods}] {printedBody}".TrimEnd());
}

CurlRequest BuildRequest(string url, string? user, string? password, CurlTlsOptions? tls)
{
    var request = new CurlRequest(HttpMethod.Get, url);
    if (user is not null)
    {
        var login = new CurlAuthenticationOptions { UserName = user, Password = password };
        request = request with { Authentication = login };
    }

    if (tls is not null)
    {
        request = request with { Tls = tls };
    }

    return request;
}
