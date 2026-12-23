// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A client that requires a certificate logged in Certificate Transparency, against two servers.
// Run: dotnet run program.cs -- <server> <list> [insecure]
//   server    logged (the leaf carries an SCT) or unlogged (the same leaf without one)
//   list      a log list file for require-sct; none leaves the option off; no-value gives it no list
//   insecure  also turn off the client's own certificate check (curl -k)
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Tls;
using Surl.Api;

string serverName = args[0];
string logList = args[1];
bool shouldSkipCertificateCheck = args.Length > 2 && args[2] == "insecure";

// The server: the chain file (leaf, then intermediate) and the leaf's key, as surl's --cert and --key.
string certificateFile = serverName == "logged" ? "logged.pem" : "unlogged.pem";
var options = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    CertificateFile = certificateFile,
    KeyFile = "leaf.key",
};
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

// The client trusts the root alone. NoRevoke is curl's --ssl-no-revoke: the test certificates
// carry no revocation address, which Windows' Schannel would otherwise insist on.
var peer = new CurlTlsPeerOptions
{
    SslOptions = SslOptions.NoRevoke,
    CertificateAuthorityBlob = new ReadOnlyMemory<byte>(File.ReadAllBytes("root.pem")),
    VerifyPeer = !shouldSkipCertificateCheck,
};
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = new CurlTlsOptions { Origin = peer } });

// require-sct is an extended option: curl --require-sct log-list.json, named as `curl --extended-help` names it.
var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt")
{
    ExtensionOptions = ExtensionOptionsFor(logList),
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

static IReadOnlyList<KeyValuePair<string, string?>> ExtensionOptionsFor(string logList)
{
    return logList switch
    {
        "none" => [],
        "no-value" => [new("require-sct", null)],
        _ => [new("require-sct", logList)],
    };
}
