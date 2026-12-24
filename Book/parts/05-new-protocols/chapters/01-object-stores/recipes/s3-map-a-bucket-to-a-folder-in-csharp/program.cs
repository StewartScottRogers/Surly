// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Maps a bucket onto a folder of an in-process Surl.Api server and reads, lists and writes it with
// Curl.Api. Run: dotnet run program.cs
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

// One server, an s3 and an https listener on one store held in memory. The folder gallery is the bucket
// pics, and other is a folder nobody mapped. server.pem and server.key are in the folder.
var options = new SurlServerOptions
{
    ListenUrls = { "s3://127.0.0.1:0", "https://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    AllowUploads = true,
    ListDirectories = true,
};
options.Buckets.Add("pics=/gallery");
options.Accounts.Add(new SurlAccount("AKIAIOSFODNN7EXAMPLE", "s3cret"));
options.Files["gallery/sunset.txt"] = "sunset\n"u8.ToArray();
options.Files["gallery/2026/jan.txt"] = "january\n"u8.ToArray();
options.Files["other/o.txt"] = "other\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
int s3Port = server.BoundUrls[0].Port;
string httpsUrl = server.BoundUrls[1].ToString();

await using CurlClient client = CurlClient.Create();
var trustTheServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = File.ReadAllBytes("server.pem") },
};
var signingKey = new CurlAuthenticationOptions { UserName = "AKIAIOSFODNN7EXAMPLE", Password = "s3cret" };

// An s3:// URL names the bucket as its host, and ConnectTo sends the connection to the server.
await SendAsync("pics get", HttpMethod.Get, "s3://pics/sunset.txt");
await SendAsync("pics list", HttpMethod.Get, "s3://pics/");
await SendAsync("gallery get", HttpMethod.Get, "s3://gallery/sunset.txt");
await SendAsync("other get", HttpMethod.Get, "s3://other/o.txt");
await SendAsync("no bucket", HttpMethod.Get, "s3://videos/sunset.txt");
await SendAsync("https gallery", HttpMethod.Get, $"{httpsUrl}gallery/sunset.txt");
await SendAsync("https pics", HttpMethod.Get, $"{httpsUrl}pics/sunset.txt");

// A put into the bucket pics writes the file into the folder gallery, read back from the store.
CurlContent upload = CurlContent.FromStream(new MemoryStream("uploaded\n"u8.ToArray()), 9);
await SendAsync("pics put", HttpMethod.Put, "s3://pics/up.txt", upload);
SurlFileContents landed = await server.Files.ReadAsync("/gallery/up.txt");
string landedText = Encoding.UTF8.GetString(landed.Bytes.Span).TrimEnd();
Console.WriteLine($"folder holds: [{landedText}]");
await SendAsync("gallery get", HttpMethod.Get, "s3://gallery/up.txt");

await ShowThatAMissingFolderStopsTheStartAsync();
return 0;

// One request, signed. A listing's body is the keys, one to a line. A refusal throws CurlException.
// An https:// URL goes to the server as it stands; an s3:// one names a bucket host, so ConnectTo
// sends it to the s3 listener.
async Task SendAsync(string label, HttpMethod method, string url, CurlContent? content = null)
{
    bool isHttps = url.StartsWith("https");
    CurlNetworkOptions? network = isHttps
        ? null
        : new CurlNetworkOptions { ConnectTo = [$"::127.0.0.1:{s3Port}"] };
    var request = new CurlRequest(method, url)
    {
        Network = network,
        Tls = trustTheServerCertificate,
        Authentication = signingKey,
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

// A bucket mapped onto a folder that is not on disk stops the start. DataDirectory is --directory.
async Task ShowThatAMissingFolderStopsTheStartAsync()
{
    var optionsWithAMissingFolder = new SurlServerOptions
    {
        ListenUrls = { "s3://127.0.0.1:0" },
        DataDirectory = "spare",
        CertificateFile = "server.pem",
        KeyFile = "server.key",
    };
    optionsWithAMissingFolder.Buckets.Add("pics=/nowhere");
    optionsWithAMissingFolder.Accounts.Add(new SurlAccount("AKIAIOSFODNN7EXAMPLE", "s3cret"));
    try
    {
        await using SurlServer serverThatShouldNotStart = await SurlServer.StartAsync(optionsWithAMissingFolder);
    }
    catch (SurlServerStartException failure)
    {
        Console.WriteLine($"missing folder: SurlServerStartException {(int)failure.ExitCode}: {failure.Lines[0]}");
    }
}
