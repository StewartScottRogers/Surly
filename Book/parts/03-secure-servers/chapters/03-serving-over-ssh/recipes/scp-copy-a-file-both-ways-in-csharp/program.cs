// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Copies a file over SCP with Surl.Api and Curl.Api: uploads it, downloads it again and checks the
// host key by pinning it.
// Run: dotnet run program.cs -- <scenario>
//   copy            upload deploy.txt, read it back from the server, download it, compare the bytes
//   download        download a file the server was given, with the pin
//   wrong-pin       the same download with a pin that is not the server's key
//   wrong-password  the same download with a wrong password
//   uploads-off     the upload, to a server that does not allow uploads
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Security.Cryptography;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Protocols;
using Surl.Api;

string scenario = args[0];
byte[] release = "release 42\n"u8.ToArray();
string pin = PinFromPublicKeyFile("host_key.pub");
string wrongPin = "AAAABAzsMLXmAESKRY/jCK1EsFDDrPxgp5uKStD2LC8";

await using SurlServer server = await StartServerAsync(allowUploads: scenario != "uploads-off");
await using CurlClient client = CurlClient.Create();
string url = $"{server.BoundUrl}deploy.txt";

switch (scenario)
{
    case "copy":
        await CopyBothWaysAsync();
        break;
    case "download":
        await server.Files.PutAsync("/deploy.txt", release, CancellationToken.None);
        Console.WriteLine($"download: {ReadText(await DownloadAsync(BuildRequest(HttpMethod.Get, pin, "s3cret")))}");
        break;
    case "wrong-pin":
        await server.Files.PutAsync("/deploy.txt", release, CancellationToken.None);
        Console.WriteLine($"wrong pin: {await FailureOfAsync(BuildRequest(HttpMethod.Get, wrongPin, "s3cret"))}");
        break;
    case "uploads-off":
        CurlRequest upload = BuildRequest(HttpMethod.Put, pin, "s3cret") with { Body = release };
        Console.WriteLine($"uploads off: {await FailureOfAsync(upload)}");
        break;
    case "wrong-password":
        await server.Files.PutAsync("/deploy.txt", release, CancellationToken.None);
        Console.WriteLine($"wrong password: {await FailureOfAsync(BuildRequest(HttpMethod.Get, pin, "wrong"))}");
        break;
    default:
        Console.Error.WriteLine($"unknown scenario: {scenario}");
        return 2;
}

return 0;

// Upload with a PUT, read the file back from the server's store, then download it with a GET.
async Task CopyBothWaysAsync()
{
    await client.SendAsync(BuildRequest(HttpMethod.Put, pin, "s3cret") with { Body = release }, CancellationToken.None);
    SurlFileContents stored = await server.Files.ReadAsync("/deploy.txt", CancellationToken.None);
    Console.WriteLine($"server holds: {ReadText(stored.Bytes.ToArray())}");

    byte[] downloaded = await DownloadAsync(BuildRequest(HttpMethod.Get, pin, "s3cret"));
    Console.WriteLine($"download: {ReadText(downloaded)}");
    Console.WriteLine($"same bytes: {downloaded.SequenceEqual(release)}");
}

// The pin, made from host_key.pub: the SHA-256 of the key's blob, in base64 without padding, as
// ssh-keygen -l writes it (curl --hostpubsha256).
static string PinFromPublicKeyFile(string publicKeyFile)
{
    string encodedKeyBlob = File.ReadAllText(publicKeyFile).Split(' ')[1];
    byte[] fingerprint = SHA256.HashData(Convert.FromBase64String(encodedKeyBlob));
    return Convert.ToBase64String(fingerprint).TrimEnd('=');
}

// An SCP server on a free port with the host key from host_key and one account.
static async Task<SurlServer> StartServerAsync(bool allowUploads)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "scp://127.0.0.1:0" },
        Accounts = { new SurlAccount("alice", "s3cret") },
        AllowUploads = allowUploads,
    };
    options.HostKeyFiles.Add("host_key");
    return await SurlServer.StartAsync(options);
}

// A PUT uploads and a GET downloads; the pin is what checks the server's host key.
CurlRequest BuildRequest(HttpMethod method, string hostKeyPin, string password)
{
    return new CurlRequest(method, url)
    {
        Authentication = new CurlAuthenticationOptions { UserName = "alice", Password = password },
        Ssh = new CurlSshOptions { HostPublicKeySha256 = hostKeyPin },
    };
}

async Task<byte[]> DownloadAsync(CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    using var bytes = new MemoryStream();
    await body.CopyToAsync(bytes);
    return bytes.ToArray();
}

async Task<string> FailureOfAsync(CurlRequest request)
{
    try
    {
        await DownloadAsync(request);
        return "no failure";
    }
    catch (CurlException failure)
    {
        return $"CurlException {(int)failure.Code} {failure.Code}";
    }
}

static string ReadText(byte[] bytes) => Encoding.UTF8.GetString(bytes).TrimEnd();
