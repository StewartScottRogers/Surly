// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Lists a blob container with Curl.Api against three Surl.Api servers, in one process: one that allows
// listings, one that does not, and one that also allows anonymous callers. Run: dotnet run program.cs
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

await using SurlServer listingServer = await StartBlobServerAsync(allowsListings: true, allowsAnonymousCallers: false);
await using SurlServer serverWithoutListings = await StartBlobServerAsync(allowsListings: false, allowsAnonymousCallers: false);
await using SurlServer anonymousServer = await StartBlobServerAsync(allowsListings: true, allowsAnonymousCallers: true);

// The client trusts the certificate. The URL is the emulator's path style: account, container, then the
// blob name; a path that ends in a slash is a listing.
await using CurlClient client = CurlClient.Create();
var trustTheServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = File.ReadAllBytes("server.pem") },
};
var bearerToken = new CurlAuthenticationOptions { XOAuth2Bearer = "t0ken-abc" };
var sharedKey = new CurlAuthenticationOptions { UserName = "devstoreaccount1", Password = "c2VjcmV0" };
var noCredentials = new CurlAuthenticationOptions();

await ShowWhatTheServerAnswersAsync("prefix", listingServer, "devstoreaccount1/photos/2026/", bearerToken);
await ShowWhatTheServerAnswersAsync("top", listingServer, "devstoreaccount1/photos/", bearerToken);
await ShowWhatTheServerAnswersAsync("empty", listingServer, "devstoreaccount1/photos/2030/", bearerToken);
await ShowWhatTheServerAnswersAsync("no container", listingServer, "devstoreaccount1/videos/", bearerToken);
await ShowWhatTheServerAnswersAsync("shared key", listingServer, "devstoreaccount1/photos/2026/", sharedKey);
await ShowWhatTheServerAnswersAsync("no token", listingServer, "devstoreaccount1/photos/2026/", noCredentials);
await ShowWhatTheServerAnswersAsync("listing off", serverWithoutListings, "devstoreaccount1/photos/", bearerToken);
await ShowWhatTheServerAnswersAsync("listing off, get", serverWithoutListings, "devstoreaccount1/photos/readme.txt", bearerToken);
await ShowWhatTheServerAnswersAsync("anonymous", anonymousServer, "devstoreaccount1/photos/2026/", noCredentials);
return 0;

// Three servers on one set of blobs, each in memory: the container photos holds four blobs.
// server.pem and server.key, a certificate for 127.0.0.1, are in the folder.
Task<SurlServer> StartBlobServerAsync(bool allowsListings, bool allowsAnonymousCallers)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "az://127.0.0.1:0" },
        CertificateFile = "server.pem",
        KeyFile = "server.key",
        ListDirectories = allowsListings,
        AllowAnonymous = allowsAnonymousCallers,
    };
    options.Accounts.Add(new SurlAccount("devstoreaccount1", "c2VjcmV0"));
    options.Accounts.Add(new SurlAccount("", "t0ken-abc"));
    options.Files["photos/readme.txt"] = "read me\n"u8.ToArray();
    options.Files["photos/2025/dec.jpg"] = "december\n"u8.ToArray();
    options.Files["photos/2026/jan.jpg"] = "january\n"u8.ToArray();
    options.Files["photos/2026/feb.jpg"] = "february\n"u8.ToArray();
    return SurlServer.StartAsync(options);
}

// One request. A listing's body is the blob names, one to a line. A refusal throws CurlException; the
// program prints its code and the first line of its message.
async Task ShowWhatTheServerAnswersAsync(string label, SurlServer server, string path, CurlAuthenticationOptions authentication)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}")
    {
        Tls = trustTheServerCertificate,
        Authentication = authentication,
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string blobNames = await new StreamReader(body).ReadToEndAsync();
        string[] blobNameLines = blobNames.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Console.WriteLine($"{label}: {response.StatusCode} [{string.Join(", ", blobNameLines)}]");
    }
    catch (CurlException failure)
    {
        string firstLineOfMessage = failure.Message.Split('\n')[0];
        Console.WriteLine($"{label}: CurlException {(int)failure.Code} {failure.Code}: {firstLineOfMessage}");
    }
}
