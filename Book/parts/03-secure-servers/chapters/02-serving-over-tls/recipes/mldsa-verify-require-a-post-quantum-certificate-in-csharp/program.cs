// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A client that requires an ML-DSA certificate chain, against three servers.
// Run: dotnet run program.cs -- <server> <check> [insecure] [system-tls]
//   server      pq (ML-DSA chain), classic (RSA chain) or forged (a leaf signed by a look-alike authority)
//   check       verify switches mldsa-verify on; plain leaves it off
//   insecure    also turn off the client's own certificate check (curl -k)
//   system-tls  keep session ids on, so Windows uses its own TLS library (the default) unless verify is given
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Tls;
using Surl.Api;

string serverName = args[0];
string check = args[1];
bool shouldSkipCertificateCheck = args.Contains("insecure");
bool shouldUseSystemTls = args.Contains("system-tls");

// The server: the chain file (leaf, then intermediate) and the leaf's key, as surl's --cert and --key.
var options = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    CertificateFile = $"{serverName}.pem",
    KeyFile = "leaf.key",
};
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

// The client trusts the root alone. NoRevoke is curl's --ssl-no-revoke. Turning the session id
// cache off is curl's --no-sessionid, which sends the connection through Curl's own TLS client.
var peer = new CurlTlsPeerOptions
{
    SslOptions = SslOptions.NoRevoke,
    CertificateAuthorityBlob = new ReadOnlyMemory<byte>(File.ReadAllBytes("root.pem")),
    VerifyPeer = !shouldSkipCertificateCheck,
};
var tls = new CurlTlsOptions { Origin = peer, SessionIdCache = shouldUseSystemTls };
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = tls });

// mldsa-verify is an extended option, a flag: curl --mldsa-verify, named as `curl --extended-help` names it.
var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt")
{
    ExtensionOptions = ExtensionOptionsFor(check),
};

try
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    Console.WriteLine((int)response.StatusCode);
    Console.Write(await new StreamReader(body).ReadToEndAsync());
    return 0;
}
catch (Exception failure) when (failure is CurlException or ArgumentException)
{
    string code = failure is CurlException curlFailure ? curlFailure.Code.ToString() : failure.GetType().Name;
    Console.WriteLine($"refused: {code}");
    Console.WriteLine(failure.Message);
    return 1;
}

static IReadOnlyList<KeyValuePair<string, string?>> ExtensionOptionsFor(string check)
{
    return check switch
    {
        "plain" => [],
        _ => [new("mldsa-verify", null)],
    };
}
