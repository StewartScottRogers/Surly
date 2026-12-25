// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run chain.cs -- SCENARIO`. The certificates come from setup: in
// recipe.yml, which makes root.pem, a leaf chain.pem and others, in the program's folder.
//   fetch (the default), leaf-only, no-trust, root-in-the-file, leaf-first, key-match
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Tls;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "fetch";

(string certificateFile, string keyFile) = CertificateAndKeyFor(scenario);
var options = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    CertificateFile = certificateFile,
    KeyFile = keyFile,
};
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();

SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refusal)
{
    // A certificate file the server cannot use stops the start, as it stops surl: exit 58.
    Console.WriteLine($"start refused: {refusal.ExitCode} ({(int)refusal.ExitCode})");
    bool isCertificateLoadFailure = refusal.Message.StartsWith("(58) Could not load the server certificate: ");
    Console.WriteLine(isCertificateLoadFailure);
    return 0;
}

await using SurlServer _ = server;

// The client trusts the root alone, or nothing. NoRevoke is curl's --ssl-no-revoke: the test
// certificates carry no revocation address, which Windows' Schannel would otherwise insist on.
var peer = new CurlTlsPeerOptions
{
    SslOptions = SslOptions.NoRevoke,
    CertificateAuthorityBlob = TrustedRootFor(scenario),
};
await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = new CurlTlsOptions { Origin = peer } });
try
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    Console.WriteLine((int)response.StatusCode);
    Console.Write(await new StreamReader(body).ReadToEndAsync());
}
catch (CurlException failure)
{
    Console.WriteLine($"verification failed: {failure.Code} ({(int)failure.Code})");
}

return 0;

// Which certificate file the server sends, and the key for the leaf at its head.
static (string CertificateFile, string KeyFile) CertificateAndKeyFor(string scenario)
{
    return scenario switch
    {
        "leaf-only" => ("leaf2.pem", "leaf2.key"),
        "root-in-the-file" => ("full.pem", "leaf.key"),
        "leaf-first" => ("reversed.pem", "leaf.key"),
        "key-match" => ("chain.pem", "inter.key"),
        _ => ("chain.pem", "leaf.key"),
    };
}

// No trust is a null blob, not an empty one: an empty blob is a CA bundle holding nothing,
// which the OpenSSL build (Linux, macOS) refuses with SslCacertBadfile, 77.
static ReadOnlyMemory<byte>? TrustedRootFor(string scenario)
{
    if (scenario == "no-trust")
    {
        return null;
    }

    return new ReadOnlyMemory<byte>(File.ReadAllBytes("root.pem"));
}
