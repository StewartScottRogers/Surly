// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Writes a file into an abfss Data Lake served by Surl.Api, in one process, and reads it back with
// Curl.Api. Run: dotnet run program.cs
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

// Two servers on one set of files, held in memory: one takes uploads and lists, one is read only.
// The folder data is the file system data. server.pem and server.key are in the folder.
await using SurlServer lake = await StartLakeAsync(allowsUploads: true, allowsListings: true);
await using SurlServer readOnlyLake = await StartLakeAsync(allowsUploads: false, allowsListings: false);

await using CurlClient client = CurlClient.Create();
var trustTheServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = File.ReadAllBytes("server.pem") },
};
var bearerToken = new CurlAuthenticationOptions { XOAuth2Bearer = "t0ken-abc" };
var sharedKey = new CurlAuthenticationOptions { UserName = "lake", Password = "c2VjcmV0" };
var noCredentials = new CurlAuthenticationOptions();

// The file system comes before the @ in the URL, then the path inside it.
CurlContent note = CurlContent.FromStream(new MemoryStream("uploaded over abfss\n"u8.ToArray()), 20);
await SendAsync("put", lake, HttpMethod.Put, "data", "reports/note.txt", bearerToken, note);
await SendAsync("get", lake, HttpMethod.Get, "data", "reports/note.txt", bearerToken);
SurlFileContents landed = await lake.Files.ReadAsync("/data/reports/note.txt");
Console.WriteLine($"store holds: [{Encoding.UTF8.GetString(landed.Bytes.Span).TrimEnd()}]");

CurlContent newer = CurlContent.FromStream(new MemoryStream("a newer file\n"u8.ToArray()), 13);
await SendAsync("replace", lake, HttpMethod.Put, "data", "reports/note.txt", bearerToken, newer);
await SendAsync("after replace", lake, HttpMethod.Get, "data", "reports/note.txt", bearerToken);
await SendAsync("listing", lake, HttpMethod.Get, "data", "reports/", bearerToken);
await SendAsync("shared key", lake, HttpMethod.Get, "data", "hello.txt", sharedKey);
await SendAsync("no token", lake, HttpMethod.Get, "data", "hello.txt", noCredentials);
await SendAsync("wrong token", lake, HttpMethod.Get, "data", "hello.txt", new CurlAuthenticationOptions { XOAuth2Bearer = "t0ken-xyz" });
await SendAsync("missing path", lake, HttpMethod.Get, "data", "missing.txt", bearerToken);
await SendAsync("missing file system", lake, HttpMethod.Get, "nowhere", "hello.txt", bearerToken);
await SendAsync("read only put", readOnlyLake, HttpMethod.Put, "data", "note.txt", bearerToken,
    CurlContent.FromStream(new MemoryStream("x\n"u8.ToArray()), 2));
await SendAsync("read only get", readOnlyLake, HttpMethod.Get, "data", "hello.txt", bearerToken);
await SendAsync("listing off", readOnlyLake, HttpMethod.Get, "data", "", bearerToken);
await ShowThatTheListenerNeedsACertificateAsync();
return 0;

// A server on an abfss listen URL, with a Bearer token and an account key.
Task<SurlServer> StartLakeAsync(bool allowsUploads, bool allowsListings)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "abfss://127.0.0.1:0" },
        CertificateFile = "server.pem",
        KeyFile = "server.key",
        AllowUploads = allowsUploads,
        ListDirectories = allowsListings,
    };
    options.Accounts.Add(new SurlAccount("lake", "c2VjcmV0"));
    options.Accounts.Add(new SurlAccount("", "t0ken-abc"));
    options.Files["data/hello.txt"] = "hello from surl\n"u8.ToArray();
    return SurlServer.StartAsync(options);
}

// One request. BoundUrl is abfss://127.0.0.1:<port>/; the file system goes before the @. A refusal
// throws CurlException; the program prints its code and the first line of its message.
async Task SendAsync(string label, SurlServer server, HttpMethod method, string fileSystem, string path,
    CurlAuthenticationOptions authentication, CurlContent? content = null)
{
    string url = $"abfss://{fileSystem}@127.0.0.1:{server.BoundUrls[0].Port}/{path}";
    var request = new CurlRequest(method, url)
    {
        Tls = trustTheServerCertificate,
        Authentication = authentication,
        Body = content,
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string bodyText = await new StreamReader(body).ReadToEndAsync();
        string[] bodyLines = bodyText.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Console.WriteLine($"{label}: {response.StatusCode} [{string.Join(", ", bodyLines)}]");
    }
    catch (CurlException failure)
    {
        string firstLineOfMessage = failure.Message.Split('\n')[0];
        Console.WriteLine($"{label}: CurlException {(int)failure.Code} {failure.Code}: {firstLineOfMessage}");
    }
}

// An abfss listener is TLS from the first byte, so a start with no certificate fails.
async Task ShowThatTheListenerNeedsACertificateAsync()
{
    var optionsWithNoCertificate = new SurlServerOptions { ListenUrls = { "abfss://127.0.0.1:0" } };
    optionsWithNoCertificate.Accounts.Add(new SurlAccount("", "t0ken-abc"));
    try
    {
        await using SurlServer serverThatShouldNotStart = await SurlServer.StartAsync(optionsWithNoCertificate);
    }
    catch (SurlServerStartException failure)
    {
        Console.WriteLine($"no certificate: SurlServerStartException {(int)failure.ExitCode}: {failure.Lines[0]}");
    }
}
