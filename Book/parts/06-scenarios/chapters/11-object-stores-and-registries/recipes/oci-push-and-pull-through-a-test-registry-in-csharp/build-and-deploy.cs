// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of a build that pushes an image and a deploy that pulls it, against an in-process
// registry: the deploy checks that the manifest it pulled hashes to the digest the build pushed,
// then pulls each blob the manifest names and checks it the same way.
// Run: dotnet run build-and-deploy.cs [-- <case>]
//   (no argument)  build 41 is pushed under 1.0 and deployed by its tag
//   moved          a rebuild pushes build 42 under 1.0 before the deploy of 1.0
//   pinned         the same, but the deploy pulls by the manifest's digest
//   unknown        the deploy asks for a tag never pushed
//   password       the deploy logs in with the wrong password
//   changed        build 41's layer is overwritten in the store before the deploy by digest
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "";

// The test registry: TLS with a certificate it makes, an account for the build and one for the
// deploy, pushes allowed, the store in memory.
var options = new SurlServerOptions
{
    ListenUrls = { "oci://127.0.0.1:0" },
    SelfSigned = true,
    Accounts = { new SurlAccount("build", "b1ld"), new SurlAccount("deploy", "d3ploy") },
    AllowUploads = true,
};
await using SurlServer server = await SurlServer.StartAsync(options);
string repository = $"{server.BoundUrl}demo/app";

// The client trusts exactly the certificate the server made, so verification stays on.
var trustTheRegistry = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions
    {
        CertificateAuthorityBlob = Encoding.ASCII.GetBytes(server.SelfSignedCertificatePem!),
    },
};
await using CurlClient client = CurlClient.Create();

// The build: push build 41 under 1.0, and keep the manifest's digest for the deploy.
string pushedDigest = await BuildAsync("app build 41\n", "1.0");
Console.WriteLine($"build pushed 1.0: {pushedDigest}");
if (scenario is "moved" or "pinned")
{
    string rebuiltDigest = await BuildAsync("app build 42\n", "1.0");
    Console.WriteLine($"rebuild pushed 1.0: {rebuiltDigest}");
}

if (scenario == "changed")
{
    // Other bytes of the same length over build 41's layer, as the store's owner, not a client.
    string build41LayerPath = $"/demo/app/blobs/sha256/{Hex("app build 41\n"u8.ToArray())}";
    await server.Files.PutAsync(build41LayerPath, "app build 42\n"u8.ToArray());
    Console.WriteLine("layer overwritten in the store");
}

string reference = scenario switch
{
    "pinned" or "changed" => $"@{pushedDigest}",
    "unknown" => ":2.0",
    _ => ":1.0",
};
string deployPassword = scenario == "password" ? "wrong" : "d3ploy";
try
{
    return await DeployAsync(reference, pushedDigest, deployPassword);
}
catch (CurlException failure)
{
    Console.WriteLine($"deploy failed: {failure.Code} ({(int)failure.Code}) {failure.Message}");
    return 1;
}

// Pushes the empty config, one layer and the manifest that names them under the tag; answers
// the manifest's digest.
async Task<string> BuildAsync(string layerText, string tag)
{
    byte[] config = "{}"u8.ToArray();
    byte[] layer = Encoding.ASCII.GetBytes(layerText);
    byte[] manifest = BuildManifest(config, layer);
    var pushes = new (string Target, byte[] Bytes)[]
    {
        ($"@sha256:{Hex(config)}", config),
        ($"@sha256:{Hex(layer)}", layer),
        (":" + tag, manifest),
    };
    foreach ((string target, byte[] bytes) in pushes)
    {
        CurlRequest request = Request(HttpMethod.Put, repository + target, "build", "b1ld") with
        {
            Body = CurlContent.FromBytes(bytes),
        };
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await response.Body.DisposeAsync();
    }

    return $"sha256:{Hex(manifest)}";
}

byte[] BuildManifest(byte[] config, byte[] layer)
{
    string configDescriptor =
        $"{{\"mediaType\":\"application/vnd.oci.empty.v1+json\",\"digest\":\"sha256:{Hex(config)}\",\"size\":{config.Length}}}";
    string layerDescriptor =
        $"{{\"mediaType\":\"text/plain\",\"digest\":\"sha256:{Hex(layer)}\",\"size\":{layer.Length}}}";
    string json = "{\"schemaVersion\":2,\"mediaType\":\"application/vnd.oci.image.manifest.v1+json\","
        + $"\"config\":{configDescriptor},"
        + $"\"layers\":[{layerDescriptor}]}}\n";
    return Encoding.ASCII.GetBytes(json);
}

// Pulls the manifest at the reference, checks it against the digest the build pushed, then pulls
// and checks each blob it names. 0 when the image is the one the build pushed.
async Task<int> DeployAsync(string reference, string expectedDigest, string password)
{
    PulledContent manifest = await PullAsync(repository + reference, password);
    string pulledDigest = $"sha256:{Hex(manifest.Bytes)}";
    string registryDigest = manifest.Response.Headers
        .First(h => h.Key.Equals("Docker-Content-Digest", StringComparison.OrdinalIgnoreCase))
        .Value;
    Console.WriteLine($"deploy pulled {reference}: {pulledDigest}, the registry says {registryDigest}");
    if (pulledDigest != expectedDigest)
    {
        Console.WriteLine($"FAIL: not the manifest the build pushed ({expectedDigest})");
        return 1;
    }

    bool isEveryBlobIntact = await CheckEveryBlobTheManifestNamesAsync(manifest.Bytes, password);
    if (!isEveryBlobIntact)
    {
        return 1;
    }

    Console.WriteLine("PASS: the deployed image is the one the build pushed");
    return 0;
}

// Stops at the first blob whose hash or size is not what the manifest says.
async Task<bool> CheckEveryBlobTheManifestNamesAsync(byte[] manifestBytes, string password)
{
    using JsonDocument manifest = JsonDocument.Parse(manifestBytes);
    IEnumerable<JsonElement> descriptors = new[] { manifest.RootElement.GetProperty("config") }
        .Concat(manifest.RootElement.GetProperty("layers").EnumerateArray());
    foreach (JsonElement descriptor in descriptors)
    {
        string digest = descriptor.GetProperty("digest").GetString()!;
        int expectedSize = descriptor.GetProperty("size").GetInt32();
        PulledContent blob = await PullAsync($"{repository}@{digest}", password);
        bool hasTheRightHash = $"sha256:{Hex(blob.Bytes)}" == digest;
        bool isIntact = hasTheRightHash && blob.Bytes.Length == expectedSize;
        string verdict = isIntact ? "hash ok" : "HASH DIFFERS";
        Console.WriteLine($"blob {ShortDigest(digest)}: {blob.Bytes.Length} bytes, {verdict}");
        if (!isIntact)
        {
            return false;
        }
    }

    return true;
}

async Task<PulledContent> PullAsync(string url, string password)
{
    CurlRequest request = Request(HttpMethod.Get, url, "deploy", password);
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    using var copy = new MemoryStream();
    await body.CopyToAsync(copy);
    return new PulledContent(response, copy.ToArray());
}

CurlRequest Request(HttpMethod method, string url, string userName, string password) => new(method, url)
{
    Tls = trustTheRegistry,
    Authentication = new() { UserName = userName, Password = password },
};

// "sha256:" and the first twelve hex digits: enough to tell the blobs apart in the output.
static string ShortDigest(string digest) => digest[..19];

static string Hex(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

record PulledContent(CurlResponse Response, byte[] Bytes);
