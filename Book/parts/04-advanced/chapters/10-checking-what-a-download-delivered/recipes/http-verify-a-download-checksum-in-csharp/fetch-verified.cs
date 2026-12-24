// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An installer's download step, tested in process: it keeps a file only if its SHA-256 is the
// published one. Surl.Api serves the file; Curl.Api downloads it.
// Run: dotnet run fetch-verified.cs [-- wrong-digest|changed|missing]
//   (no argument) download tool-1.0.bin and check it against the published digest
//   wrong-digest  check the same download against another digest
//   changed       keep a good copy, change the served file, and download it again
//   missing       download a file the server does not have
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Security.Cryptography;
using Curl.Api;
using Surl.Api;

const string PublishedDigest = "0e2fb8e221331b806feda5547ebd3fa59614053f86f9f0d92b8e840976e0e80c";
const string OtherDigest = "3a781f0b1f6c0a682e41bd887f6307082508282ab9c96d8a6bf1dc62f0a237c2";
const int RefusedByDigest = 1;
const int RefusedByStatus = 22;

string scenario = args.Length > 0 ? args[0] : "match";

var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
options.Files["tool-1.0.bin"] = "installer for tool 1.0\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();

return scenario switch
{
    "wrong-digest" => await FetchVerifiedAsync("tool-1.0.bin", OtherDigest, "other.bin"),
    "changed" => await FetchAgainAfterTheServedFileChangesAsync(),
    "missing" => await FetchAFileTheServerDoesNotHaveAsync(),
    _ => await FetchVerifiedAsync("tool-1.0.bin", PublishedDigest, "tool-1.0.bin"),
};

async Task<int> FetchAgainAfterTheServedFileChangesAsync()
{
    await FetchVerifiedAsync("tool-1.0.bin", PublishedDigest, "tool-1.0.bin");
    await server.Files.PutAsync("/tool-1.0.bin", "installer for tool 1.0, with something added\n"u8.ToArray());
    int exitCode = await FetchVerifiedAsync("tool-1.0.bin", PublishedDigest, "tool-1.0.bin");

    string keptContent = File.Exists("tool-1.0.bin") ? File.ReadAllText("tool-1.0.bin").TrimEnd() : "missing";
    string partFileState = File.Exists("tool-1.0.bin.part") ? "left" : "gone";
    Console.WriteLine($"on disk: tool-1.0.bin {keptContent}; .part {partFileState}");
    return exitCode;
}

async Task<int> FetchAFileTheServerDoesNotHaveAsync()
{
    int exitCode = await FetchVerifiedAsync("tool-2.0.bin", PublishedDigest, "tool-2.0.bin");
    string fileState = File.Exists("tool-2.0.bin") ? "written" : "missing";
    Console.WriteLine($"on disk: tool-2.0.bin {fileState}");
    return exitCode;
}

// Downloads path to file.part, hashing as it writes; renames it to file only if the digest matches.
async Task<int> FetchVerifiedAsync(string path, string expectedDigest, string file)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    if (response.StatusCode >= 400)
    {
        Console.WriteLine($"refused {file}: {response.StatusCode} {response.ReasonPhrase}");
        return RefusedByStatus;
    }

    string partFile = file + ".part";
    string actualDigest = await SaveWhileHashingAsync(body, partFile);
    if (actualDigest != expectedDigest)
    {
        File.Delete(partFile);
        Console.WriteLine($"refused {file}: SHA-256 is {actualDigest}, not {expectedDigest}");
        return RefusedByDigest;
    }

    File.Move(partFile, file, overwrite: true);
    Console.WriteLine($"kept {file}: SHA-256 {actualDigest}");
    return 0;
}

// Hashing each piece as it is written means the file is read once, however large it is.
static async Task<string> SaveWhileHashingAsync(Stream body, string partFile)
{
    await using FileStream part = File.Create(partFile);
    using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    byte[] buffer = new byte[81_920];
    int bytesRead = await body.ReadAsync(buffer);
    while (bytesRead > 0)
    {
        hash.AppendData(buffer, 0, bytesRead);
        await part.WriteAsync(buffer.AsMemory(0, bytesRead));
        bytesRead = await body.ReadAsync(buffer);
    }

    return Convert.ToHexStringLower(hash.GetHashAndReset());
}
