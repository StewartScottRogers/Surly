// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Lists a bucket with Curl.Api against three Surl.Api servers, in one process: one that allows listings,
// one that does not, and one that also allows anonymous callers. Run: dotnet run program.cs
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

await using SurlServer listingServer = await StartBucketServerAsync(allowsListings: true, allowsAnonymousCallers: false);
await using SurlServer serverWithoutListings = await StartBucketServerAsync(allowsListings: false, allowsAnonymousCallers: false);
await using SurlServer anonymousServer = await StartBucketServerAsync(allowsListings: true, allowsAnonymousCallers: true);

// The client trusts the certificate. An s3:// URL names the bucket as its host and curl sends it to
// <bucket>.s3.us-east-1.amazonaws.com; ConnectTo (--connect-to) sends the connection to the server instead.
await using CurlClient client = CurlClient.Create();
var trustTheServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = File.ReadAllBytes("server.pem") },
};

await ShowWhatTheServerAnswersAsync("prefix", listingServer, "s3://photos/2026/", isSigned: true);
await ShowWhatTheServerAnswersAsync("top", listingServer, "s3://photos/", isSigned: true);
await ShowWhatTheServerAnswersAsync("empty", listingServer, "s3://photos/2030/", isSigned: true);
await ShowWhatTheServerAnswersAsync("no bucket", listingServer, "s3://videos/", isSigned: true);
await ShowWhatTheServerAnswersAsync("unsigned", listingServer, "s3://photos/2026/", isSigned: false);
await ShowWhatTheServerAnswersAsync("listing off", serverWithoutListings, "s3://photos/", isSigned: true);
await ShowWhatTheServerAnswersAsync("listing off, get", serverWithoutListings, "s3://photos/readme.txt", isSigned: true);
await ShowWhatTheServerAnswersAsync("anonymous", anonymousServer, "s3://photos/2026/", isSigned: false);
return 0;

// Three servers on one set of files, each in memory: the bucket photos holds three objects.
// server.pem and server.key, a certificate for 127.0.0.1 and for every bucket's host name, are in the folder.
Task<SurlServer> StartBucketServerAsync(bool allowsListings, bool allowsAnonymousCallers)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "s3://127.0.0.1:0" },
        CertificateFile = "server.pem",
        KeyFile = "server.key",
        ListDirectories = allowsListings,
        AllowAnonymous = allowsAnonymousCallers,
    };
    options.Accounts.Add(new SurlAccount("AKIAIOSFODNN7EXAMPLE", "s3cret"));
    options.Files["photos/readme.txt"] = "read me\n"u8.ToArray();
    options.Files["photos/2025/dec.jpg"] = "december\n"u8.ToArray();
    options.Files["photos/2026/jan.jpg"] = "january\n"u8.ToArray();
    options.Files["photos/2026/feb.jpg"] = "february\n"u8.ToArray();
    return SurlServer.StartAsync(options);
}

// One request. A listing is a URL that ends in a slash, and its body is the keys, one to a line. A refusal
// throws CurlException; the program prints its code and message.
async Task ShowWhatTheServerAnswersAsync(string label, SurlServer server, string url, bool isSigned)
{
    CurlAuthenticationOptions authentication = isSigned
        ? new CurlAuthenticationOptions { UserName = "AKIAIOSFODNN7EXAMPLE", Password = "s3cret" }
        : new CurlAuthenticationOptions();
    var request = new CurlRequest(HttpMethod.Get, url)
    {
        Network = new CurlNetworkOptions { ConnectTo = [$"::127.0.0.1:{server.BoundUrl.Port}"] },
        Tls = trustTheServerCertificate,
        Authentication = authentication,
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string keys = await new StreamReader(body).ReadToEndAsync();
        string[] keyLines = keys.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Console.WriteLine($"{label}: {response.StatusCode} [{string.Join(", ", keyLines)}]");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{label}: CurlException {(int)failure.Code} {failure.Code}: {failure.Message}");
    }
}
