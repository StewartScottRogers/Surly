// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Produces each S3 refusal on purpose with Curl.Api against two Surl.Api servers and names it from the
// exception, in one process. Run: dotnet run program.cs
#:package Surly.Surl.Api@0.1.18
#:package Surly.Curl.Api@0.4.0-preview.13

using System.Text;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

await using SurlServer strictServer = await StartBucketServer(isLoosened: false);
await using SurlServer openServer = await StartBucketServer(isLoosened: true);

await using CurlClient client = CurlClient.Create();
var trustTheServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = File.ReadAllBytes("server.pem") },
};

const string AccessKey = "AKIAIOSFODNN7EXAMPLE";
var unsigned = new CurlAuthenticationOptions();
await Send("signed", strictServer, "s3://photos/hello.txt", SigningKey(AccessKey, "s3cret"));
await Send("unsigned", strictServer, "s3://photos/hello.txt", unsigned);
await Send("unknown key", strictServer, "s3://photos/hello.txt", SigningKey("AKIAOTHEREXAMPLE", "s3cret"));
await Send("wrong secret", strictServer, "s3://photos/hello.txt", SigningKey(AccessKey, "wrong"));
await Send("signed put", strictServer, "s3://photos/note.txt", SigningKey(AccessKey, "s3cret"), "a note\n");
await Send("signed listing", strictServer, "s3://photos/", SigningKey(AccessKey, "s3cret"));
await Send("missing key", strictServer, "s3://photos/missing.txt", SigningKey(AccessKey, "s3cret"));
await Send("missing bucket", strictServer, "s3://videos/hello.txt", SigningKey(AccessKey, "s3cret"));
await Send("anonymous read", openServer, "s3://photos/hello.txt", unsigned);
await Send("anonymous put", openServer, "s3://photos/note.txt", unsigned, "a note\n");
await Send("anonymous unknown key", openServer, "s3://photos/hello.txt", SigningKey("AKIAOTHEREXAMPLE", "s3cret"));
await Send("anonymous wrong secret", openServer, "s3://photos/hello.txt", SigningKey(AccessKey, "wrong"));
return 0;

// Two servers on the same object, each in memory. The strict one has one account and nothing loosened; the
// open one also allows anonymous callers and uploads. server.pem and server.key are in the folder.
Task<SurlServer> StartBucketServer(bool isLoosened)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "s3://127.0.0.1:0" },
        CertificateFile = "server.pem",
        KeyFile = "server.key",
        AllowAnonymous = isLoosened,
        AllowUploads = isLoosened,
    };
    options.Accounts.Add(new SurlAccount("AKIAIOSFODNN7EXAMPLE", "s3cret"));
    options.Files["photos/hello.txt"] = "hello from surl\n"u8.ToArray();
    return SurlServer.StartAsync(options);
}

CurlAuthenticationOptions SigningKey(string accessKey, string secret)
{
    return new CurlAuthenticationOptions { UserName = accessKey, Password = secret };
}

// One request, a get, or a put when there is a body. An answer prints its status and body; a refusal throws
// CurlException, and the program names it from the status and S3 error code in the message, which is how a
// client explains why S3 said no.
async Task Send(string label, SurlServer server, string url, CurlAuthenticationOptions login, string? upload = null)
{
    bool isUpload = upload is not null;
    var request = new CurlRequest(isUpload ? HttpMethod.Put : HttpMethod.Get, url)
    {
        Network = new CurlNetworkOptions { ConnectTo = [$"::127.0.0.1:{server.BoundUrl.Port}"] },
        Tls = trustTheServerCertificate,
        Authentication = login,
        Body = isUpload ? Encoding.UTF8.GetBytes(upload!) : null,
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string bodyText = (await new StreamReader(body).ReadToEndAsync()).TrimEnd();
        Console.WriteLine($"{label}: {response.StatusCode} {bodyText}");
    }
    catch (CurlException failure)
    {
        Match refusal = Regex.Match(failure.Message, @"returned error (\d+): (\w+): (.*)");
        string status = refusal.Groups[1].Value;
        string errorCode = refusal.Groups[2].Value;
        string errorMessage = refusal.Groups[3].Value.TrimEnd();
        Console.WriteLine($"{label}: {failure.Code} {status} {errorCode} ({errorMessage})");
    }
}
