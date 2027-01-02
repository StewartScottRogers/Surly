// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An installer's download step, tested in process: Curl.Api checks each download's SHA-256 with the
// checksum extension option, which is `curl --checksum`, and the installer moves the file into place
// only when the request succeeds. Surl.Api serves the file.
// Run: dotnet run install-download.cs [-- changed|upper-case|no-algorithm|missing|missing-unchecked]
//   (no argument) download tool-2.4.1.bin with the published digest
//   changed       keep a good copy, change the served file, and download it again
//   upper-case    give the algorithm and the digest in capitals
//   no-algorithm  give a digest without its algorithm
//   missing       download a file the server does not have; the 404 page is not hashed
//   missing-unchecked  request the same missing file with no checksum option
#:package Surly.Surl.Api@1.0.1
#:package Surly.Curl.Api@1.0.4

using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

const string PublishedDigest = "sha256:ab3f7d2c7316ef056455fcc628fcb3670ece0d9636a0bf89e72089a8ae362a08";
const string ReleasedContent = "tool 2.4.1, as released\n";
const string ChangedContent = "tool 2.4.1, as released, and something added\n";

string scenario = args.Length > 0 ? args[0] : "match";

var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
options.Files["tool-2.4.1.bin"] = System.Text.Encoding.UTF8.GetBytes(ReleasedContent);
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();

return scenario switch
{
    "changed" => await DownloadAfterTheServedFileChangesAsync(),
    "upper-case" => await DownloadAsync("tool-2.4.1.bin", "SHA256:" + PublishedDigest[7..].ToUpperInvariant(), "upper.bin"),
    "no-algorithm" => await DownloadAsync("tool-2.4.1.bin", PublishedDigest[7..], "bare.bin"),
    "missing" => await DownloadAsync("tool-2.5.0.bin", PublishedDigest, "tool-2.5.0.bin"),
    "missing-unchecked" => await RequestAMissingFileWithoutADigestAsync(),
    _ => await DownloadAsync("tool-2.4.1.bin", PublishedDigest, "tool-2.4.1.bin"),
};

async Task<int> DownloadAfterTheServedFileChangesAsync()
{
    await DownloadAsync("tool-2.4.1.bin", PublishedDigest, "tool-2.4.1.bin");
    await server.Files.PutAsync("/tool-2.4.1.bin", System.Text.Encoding.UTF8.GetBytes(ChangedContent));
    int exitCode = await DownloadAsync("tool-2.4.1.bin", PublishedDigest, "tool-2.4.1.bin");

    string keptContent = File.Exists("tool-2.4.1.bin") ? File.ReadAllText("tool-2.4.1.bin").TrimEnd() : "missing";
    string partFileState = File.Exists("tool-2.4.1.bin.part") ? "left" : "gone";
    Console.WriteLine($"on disk: tool-2.4.1.bin {keptContent}; .part {partFileState}");
    return exitCode;
}

// With no checksum option a 404 is a response like any other, and nothing is thrown.
async Task<int> RequestAMissingFileWithoutADigestAsync()
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}tool-2.5.0.bin");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    Console.WriteLine($"no digest: CurlResponse, status {(int)response.StatusCode}");
    return 0;
}

// Saves the body to file.part and moves it over file only if the request succeeded. A failed
// checksum is a CurlException, so the catch is where the installer refuses the file.
async Task<int> DownloadAsync(string path, string digest, string file)
{
    string partFile = file + ".part";
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}")
    {
        ExtensionOptions = [new("checksum", digest)],
    };

    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        await using (FileStream part = File.Create(partFile))
        {
            await body.CopyToAsync(part);
        }

        File.Move(partFile, file, overwrite: true);
        Console.WriteLine($"kept {file}: {new FileInfo(file).Length} bytes");
        return 0;
    }
    catch (CurlException failure)
    {
        File.Delete(partFile);
        Console.WriteLine($"refused {file}: {(int)failure.Code} {failure.Code}");
        Console.WriteLine(failure.Message);
        return (int)failure.Code;
    }
}
