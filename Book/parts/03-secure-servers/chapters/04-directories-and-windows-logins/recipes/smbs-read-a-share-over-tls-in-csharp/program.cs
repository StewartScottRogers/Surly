// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves an SMBS share with Surl.Api and reads a file from it with Curl.Api.
// Run: dotnet run program.cs -- trusted    (also: untrusted, wrong-password, no-certificate, self-signed, self-signed-skip)
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string mode = args[0];

SurlServerOptions options = ChooseServerOptions(mode);
await using SurlServer? server = await StartServerOrReportRefusalAsync(options);
if (server is null)
{
    return 58;
}

CurlTlsPeerOptions certificateCheck = ChooseCertificateCheck(mode);
bool isWrongPassword = mode == "wrong-password";
var login = new CurlAuthenticationOptions { UserName = "alice", Password = isWrongPassword ? "guess" : "s3cret" };
var clientOptions = new CurlClientOptions { Tls = new CurlTlsOptions { Origin = certificateCheck } };
await using CurlClient client = CurlClient.Create(clientOptions);

var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}docs/readme.txt") { Authentication = login };
try
{
    string readme = await ReadBodyAsync(client, request);
    Console.WriteLine($"read: {readme.Trim()}");
}
catch (CurlException failure)
{
    Console.WriteLine($"read: CurlException {(int)failure.Code} {failure.Code}");
}

return 0;

// One account, NTLMv1 (the login curl makes in an SMB session setup), one file in the share docs.
// The certificate and key are the files openssl wrote (--cert, --key), unless the server makes its own (--self-signed).
static SurlServerOptions ChooseServerOptions(string mode)
{
    bool isSelfSigned = mode.StartsWith("self-signed");
    bool hasCertificateFiles = !isSelfSigned && mode != "no-certificate";
    var options = new SurlServerOptions
    {
        ListenUrls = { "smbs://127.0.0.1:0" },
        Accounts = { new SurlAccount("alice", "s3cret") },
        AuthenticationMethods = ["ntlmv1"],
        SelfSigned = isSelfSigned,
        CertificateFile = hasCertificateFiles ? "server.pem" : null,
        KeyFile = hasCertificateFiles ? "server.key" : null,
    };
    options.Files["docs/readme.txt"] = "read me first\n"u8.ToArray();
    return options;
}

// A refused start prints surl's reason; null stands for the refusal.
static async Task<SurlServer?> StartServerOrReportRefusalAsync(SurlServerOptions options)
{
    try
    {
        return await SurlServer.StartAsync(options);
    }
    catch (SurlServerStartException refusal)
    {
        Console.WriteLine($"server refused to start: {refusal.Message}");
        return null;
    }
}

// The client trusts server.pem (--cacert), or nothing (the default), or skips the check (-k).
static CurlTlsPeerOptions ChooseCertificateCheck(string mode) => mode switch
{
    "trusted" or "wrong-password" => new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem" },
    "self-signed-skip" => new CurlTlsPeerOptions { VerifyPeer = false },
    _ => new CurlTlsPeerOptions(),
};

static async Task<string> ReadBodyAsync(CurlClient client, CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
}
