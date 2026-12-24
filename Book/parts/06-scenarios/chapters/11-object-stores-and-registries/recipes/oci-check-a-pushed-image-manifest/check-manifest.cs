// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of a build's image push against an in-process registry: the build pushes with Curl.Api,
// and the test reads the registry's store through server.Files, finds the tag in index.json, reads
// the manifest it names, and checks that the manifest and every blob it names are there, the size
// the manifest says, and hash to their names.
// Run: dotnet run check-manifest.cs [-- <case>]
//   (no argument)    the whole image is pushed, and the check passes
//   no-manifest      the build pushes the blobs and not the manifest
//   missing-layer    the manifest names a layer the build never pushed
//   lost-layer       a layer is deleted from the store after the push
//   corrupt-layer    a layer is overwritten with other bytes of the same length
//   digest-checked   the build pushes a layer under a digest that is not its own
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "";
const string BlobFolder = "/demo/app/blobs/sha256";

// The registry: TLS with a certificate it makes, one account, pushes allowed, the store in memory.
var options = new SurlServerOptions
{
    ListenUrls = { "oci://127.0.0.1:0" },
    SelfSigned = true,
    Accounts = { new SurlAccount("build", "b1ld") },
    AllowUploads = true,
};
await using SurlServer server = await SurlServer.StartAsync(options);
string repository = $"{server.BoundUrl}demo/app";
var trustTheRegistry = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions
    {
        CertificateAuthorityBlob = Encoding.ASCII.GetBytes(server.SelfSignedCertificatePem!),
    },
};
await using CurlClient client = CurlClient.Create();

// The image: the empty config, two layers and the manifest that names them by digest and size.
byte[] config = "{}"u8.ToArray();
byte[] firstLayer = "layer one bytes\n"u8.ToArray();
byte[] secondLayer = "layer two is a bit longer\n"u8.ToArray();
byte[] layerTheManifestNames = scenario == "missing-layer" ? "never pushed\n"u8.ToArray() : secondLayer;
byte[] manifest = BuildManifest(layerTheManifestNames);

await PushTheImageAsync();
await DamageTheStoreAsync();

// The check, from the store: the tag, the manifest it names, and each blob the manifest names.
string? taggedDigest = await FindTheTaggedManifestAsync();
if (taggedDigest is null)
{
    Console.WriteLine("index.json: none, so no tag points at a manifest");
    Console.WriteLine($"blobs in the store: {await CountBlobsAsync()}");
    Console.WriteLine("FAIL: image 1.0 did not land");
    return 1;
}

byte[] storedManifest = await ReadBlobAsync(taggedDigest);
string manifestHash = Digest(storedManifest) == taggedDigest ? "hash ok" : "HASH DIFFERS";
bool isThePushedManifest = storedManifest.AsSpan().SequenceEqual(manifest);
Console.WriteLine($"manifest {ShortDigest(taggedDigest)}: {manifestHash}, the pushed bytes: {isThePushedManifest}");

int problemCount = await CheckEveryBlobTheManifestNamesAsync(storedManifest);
if (problemCount > 0)
{
    Console.WriteLine($"FAIL: image 1.0 landed with {problemCount} problem(s)");
    return 1;
}

Console.WriteLine("PASS: image 1.0 landed whole");
return 0;

// The build's push: each blob by its digest, then the manifest under the tag 1.0. The first refusal ends it.
async Task PushTheImageAsync()
{
    var pushes = new List<(string Target, byte[] Bytes)>
    {
        ($"@{Digest(config)}", config),
        ($"@{Digest(firstLayer)}", firstLayer),
    };
    if (scenario != "missing-layer")
    {
        string secondLayerDigest = scenario == "digest-checked" ? Digest(firstLayer) : Digest(secondLayer);
        pushes.Add(($"@{secondLayerDigest}", secondLayer));
    }

    if (scenario != "no-manifest")
    {
        pushes.Add((":1.0", manifest));
    }

    try
    {
        foreach ((string target, byte[] bytes) in pushes)
        {
            await PushAsync(target, bytes);
        }
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"push failed: {failure.Code} ({(int)failure.Code}) {failure.Message}");
    }
}

async Task PushAsync(string target, byte[] bytes)
{
    var request = new CurlRequest(HttpMethod.Put, repository + target)
    {
        Tls = trustTheRegistry,
        Authentication = new() { UserName = "build", Password = "b1ld" },
        Body = CurlContent.FromBytes(bytes),
    };
    CurlResponse pushed = await client.SendAsync(request, CancellationToken.None);
    await pushed.Body.DisposeAsync();
}

// The lost-layer and corrupt-layer cases change the store after the push, as a faulty registry might.
async Task DamageTheStoreAsync()
{
    if (scenario == "lost-layer")
    {
        await server.Files.DeleteAsync(BlobPath(Digest(secondLayer)));
    }

    if (scenario == "corrupt-layer")
    {
        await server.Files.PutAsync(BlobPath(Digest(firstLayer)), "LAYER ONE BYTES\n"u8.ToArray());
    }
}

// The digest index.json gives the tag 1.0, or null when there is no index.json.
async Task<string?> FindTheTaggedManifestAsync()
{
    SurlFileContents indexFile;
    try
    {
        indexFile = await server.Files.ReadAsync("/demo/app/index.json");
    }
    catch (SurlNotFoundException)
    {
        return null;
    }

    using JsonDocument index = JsonDocument.Parse(indexFile.Bytes);
    JsonElement entry = index.RootElement
        .GetProperty("manifests")
        .EnumerateArray()
        .First(m => m.GetProperty("annotations").GetProperty("org.opencontainers.image.ref.name").GetString() == "1.0");
    string digest = entry.GetProperty("digest").GetString()!;
    Console.WriteLine($"index.json: 1.0 -> {ShortDigest(digest)}, {entry.GetProperty("size")} bytes");
    return digest;
}

async Task<int> CheckEveryBlobTheManifestNamesAsync(byte[] manifestBytes)
{
    using JsonDocument parsed = JsonDocument.Parse(manifestBytes);
    IEnumerable<JsonElement> descriptors = new[] { parsed.RootElement.GetProperty("config") }
        .Concat(parsed.RootElement.GetProperty("layers").EnumerateArray());
    int problemCount = 0;
    foreach (JsonElement descriptor in descriptors)
    {
        string digest = descriptor.GetProperty("digest").GetString()!;
        int size = descriptor.GetProperty("size").GetInt32();
        string verdict = await JudgeBlobAsync(digest, size);
        if (!verdict.StartsWith("present"))
        {
            problemCount++;
        }

        Console.WriteLine($"blob {ShortDigest(digest)}: {verdict}");
    }

    return problemCount;
}

// Whether a blob is there, the size the manifest says, and hashes to its name.
async Task<string> JudgeBlobAsync(string digest, int expectedSize)
{
    byte[] blob;
    try
    {
        blob = await ReadBlobAsync(digest);
    }
    catch (SurlNotFoundException)
    {
        return "MISSING";
    }

    if (blob.Length != expectedSize)
    {
        return $"{blob.Length} bytes, the manifest says {expectedSize}";
    }

    if (Digest(blob) != digest)
    {
        return $"{expectedSize} bytes as the manifest says, but the content does not hash to its name";
    }

    return $"present, {expectedSize} bytes, hash ok";
}

async Task<byte[]> ReadBlobAsync(string digest)
{
    SurlFileContents blob = await server.Files.ReadAsync(BlobPath(digest));
    return blob.Bytes.ToArray();
}

async Task<int> CountBlobsAsync()
{
    try
    {
        SurlFolderPage blobs = await server.Files.ListAsync(BlobFolder);
        return blobs.Entries.Count;
    }
    catch (SurlNotFoundException)
    {
        return 0;
    }
}

byte[] BuildManifest(byte[] lastLayer)
{
    string configDescriptor =
        $"{{\"mediaType\":\"application/vnd.oci.empty.v1+json\",\"digest\":\"{Digest(config)}\",\"size\":{config.Length}}}";
    string firstLayerDescriptor =
        $"{{\"mediaType\":\"text/plain\",\"digest\":\"{Digest(firstLayer)}\",\"size\":{firstLayer.Length}}}";
    string lastLayerDescriptor =
        $"{{\"mediaType\":\"text/plain\",\"digest\":\"{Digest(lastLayer)}\",\"size\":{lastLayer.Length}}}";
    string json = "{\"schemaVersion\":2,\"mediaType\":\"application/vnd.oci.image.manifest.v1+json\","
        + $"\"config\":{configDescriptor},"
        + $"\"layers\":[{firstLayerDescriptor},{lastLayerDescriptor}]}}\n";
    return Encoding.ASCII.GetBytes(json);
}

// A blob is stored under its hex hash, without the "sha256:" in front.
static string BlobPath(string digest) => $"{BlobFolder}/{digest["sha256:".Length..]}";

// "sha256:" and the first twelve hex digits: enough to tell the blobs apart in the output.
static string ShortDigest(string digest) => digest[..19];

static string Digest(byte[] bytes) => "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes));
