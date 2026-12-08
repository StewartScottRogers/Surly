// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent checks that a pushed image landed: curl-mcp pushes it to a registry that surl-mcp serves, and the agent
// lists the registry's store with surl-mcp and checks that the tag, the manifest and every blob the manifest names
// are there, the right size, and hash to their names. server.pem, server.key, empty.json, layer1.txt, layer2.txt,
// manifest.json and broken.json are in the folder.
// Run: dotnet run check-image.cs [-- <case>]
//   landed (default)  push the image, then check it
//   layout            list the repository's folder
//   tag               the tag in index.json and the manifest's own hash
//   pull              pull the manifest by tag and compare it with the one pushed
//   no-manifest       push the blobs and not the manifest
//   missing-layer     push a manifest that names a layer that was never pushed
//   lost-layer        push the image, then delete a layer from the store
//   corrupt-layer     push the image, then change a layer's bytes in the store, keeping its length
//   digest-checked    push a file under a digest that is not its own
//   uploads-off       push to a registry started without --allow-uploads
//   wrong-password    push with the wrong password
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "landed";
const string BlobFolder = "/demo/app/blobs/sha256";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string thisFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

(string serverId, int port) = await StartTheRegistryAsync();
string repository = $"oci://127.0.0.1:{port}/demo/app";
string[] trustAndLogIn = ["-sS", "--cacert", "server.pem", "-u", "alice:s3cret"];

// What is pushed: the config, two layers and the manifest, each as a file named by what it is.
string configDigest = Digest("empty.json");
string firstLayerDigest = Digest("layer1.txt");
string secondLayerDigest = Digest("layer2.txt");
string manifestDigest = Digest("manifest.json");
ImageBlob[] imageBlobs =
[
    new("empty.json", configDigest),
    new("layer1.txt", firstLayerDigest),
    new("layer2.txt", secondLayerDigest),
];

switch (scenario)
{
    case "layout":
        await ShowTheRepositoryLayoutAsync();
        break;
    case "tag":
        await ShowTheTagAsync();
        break;
    case "pull":
        await PullTheManifestByTagAsync();
        break;
    case "no-manifest":
        await PushAsync(imageBlobs, manifestFile: null);
        await AuditAsync();
        break;
    case "missing-layer":
        await PushAManifestWithAMissingLayerAsync();
        break;
    case "lost-layer":
        await LoseALayerAfterThePushAsync();
        break;
    case "corrupt-layer":
        await CorruptALayerAfterThePushAsync();
        break;
    case "digest-checked":
        // layer1.txt pushed under the digest of layer2.txt: curl hashes the file first and refuses it.
        await PushOneBlobAsync([.. trustAndLogIn, "-T", "layer1.txt", $"{repository}@{secondLayerDigest}"]);
        break;
    case "uploads-off":
        await PushOneBlobAsync([.. trustAndLogIn, "-T", "empty.json", $"{repository}@{configDigest}"]);
        break;
    case "wrong-password":
        await PushOneBlobAsync(["-sS", "--cacert", "server.pem", "-u", "alice:wrong", "-T", "empty.json", $"{repository}@{configDigest}"]);
        break;
    default:
        await PushAsync(imageBlobs, "manifest.json");
        await AuditAsync();
        break;
}

return 0;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = thisFolder },
    });
    return await McpClient.CreateAsync(transport);
}

// surl-mcp: an empty registry with one account.
async Task<(string ServerId, int Port)> StartTheRegistryAsync()
{
    var serverArguments = new List<string> { "--cert", "server.pem", "--key", "server.key", "--user", "alice:s3cret" };
    if (scenario != "uploads-off")
    {
        serverArguments.Add("--allow-uploads");
    }

    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "oci://127.0.0.1:0" },
        ["arguments"] = serverArguments,
    });
    JsonElement answer = started.StructuredContent!.Value;
    string id = answer.GetProperty("server_id").GetString()!;
    var boundUrl = new Uri(answer.GetProperty("bound_urls")[0].GetString()!);
    return (id, boundUrl.Port);
}

async Task ShowTheRepositoryLayoutAsync()
{
    await PushAsync(imageBlobs, "manifest.json");
    List<StoredEntry> repositoryFolder = await ListAsync("/demo/app");
    IEnumerable<string> entries = repositoryFolder.Select(e => $"{e.Name}({e.Kind})");
    Console.WriteLine($"demo/app: {string.Join(" ", entries)}");
    Console.WriteLine($"blobs: {(await ListAsync(BlobFolder)).Count}");
}

async Task ShowTheTagAsync()
{
    await PushAsync(imageBlobs, "manifest.json");
    JsonElement entry = (await FindTheTagAsync())!.Value;
    string taggedDigest = entry.GetProperty("digest").GetString()!;
    Console.WriteLine($"index.json: tag 1.0 -> {taggedDigest}, {entry.GetProperty("size")} bytes");
    Console.WriteLine($"manifest.json hashes to that digest: {taggedDigest == manifestDigest}");
}

async Task PullTheManifestByTagAsync()
{
    await PushAsync(imageBlobs, "manifest.json");
    CurlCall pull = await CurlAsync([.. trustAndLogIn, $"{repository}:1.0"]);
    bool isThePushedManifest = pull.Text == File.ReadAllText("manifest.json");
    Console.WriteLine($"pulled manifest identical to the pushed one: {isThePushedManifest}");
}

async Task PushAManifestWithAMissingLayerAsync()
{
    // broken.json names a layer, sha256:b8fe6f0d..., that nobody pushed.
    ImageBlob[] configAndFirstLayer = imageBlobs.Take(2).ToArray();
    CurlCall refused = await PushAsync(configAndFirstLayer, "broken.json");
    Console.WriteLine($"push: {Reason(refused)}");
    await AuditAsync();
}

async Task LoseALayerAfterThePushAsync()
{
    await PushAsync(imageBlobs, "manifest.json");
    await surl.CallToolAsync("delete_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = BlobPath(secondLayerDigest),
    });
    await AuditAsync();
}

async Task CorruptALayerAfterThePushAsync()
{
    // The same length as layer1.txt, other bytes: a size check passes it, a hash check does not.
    await PushAsync(imageBlobs, "manifest.json");
    await surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = BlobPath(firstLayerDigest),
        ["text"] = "layer one bytez\n",
    });
    await AuditAsync();
}

// A single blob push that is expected to be refused, and what the store holds afterwards.
async Task PushOneBlobAsync(string[] curlArguments)
{
    CurlCall push = await CurlAsync(curlArguments);
    Console.WriteLine($"push: {Reason(push)}");
    Console.WriteLine($"blobs stored: {(await ListAsync(BlobFolder)).Count}");
}

// The push: the blobs by digest, then the manifest under the tag 1.0, in one curl-mcp call, as the image's
// registry client would do it.
async Task<CurlCall> PushAsync(ImageBlob[] blobsToPush, string? manifestFile)
{
    var curlArguments = new List<string>(trustAndLogIn);
    foreach (ImageBlob blob in blobsToPush)
    {
        curlArguments.AddRange(["-T", blob.File, $"{repository}@{blob.Digest}"]);
    }

    if (manifestFile is not null)
    {
        curlArguments.AddRange(["-T", manifestFile, $"{repository}:1.0"]);
    }

    return await CurlAsync(curlArguments);
}

// The check an agent makes after a push: the tag, the manifest it points at, and each blob the manifest names.
async Task AuditAsync()
{
    JsonElement? tagEntry = await FindTheTagAsync();
    if (tagEntry is null)
    {
        Console.WriteLine("index.json: none, so no tag points at a manifest");
        Console.WriteLine($"blobs in the store: {(await ListAsync(BlobFolder)).Count}");
        Console.WriteLine("image 1.0 landed: no");
        return;
    }

    string taggedDigest = tagEntry.Value.GetProperty("digest").GetString()!;
    Console.WriteLine($"tag 1.0 -> {ShortDigest(taggedDigest)}");
    Dictionary<string, long> storedSizes = (await ListAsync(BlobFolder)).ToDictionary(e => e.Name, e => e.Size);
    string manifestText = (await ReadAsync(BlobPath(taggedDigest)))!;
    JsonElement manifest = JsonDocument.Parse(manifestText).RootElement;

    // The manifest names a config and the layers; each is checked for being there, its size and its hash.
    var wanted = new List<(string Role, JsonElement Descriptor)> { ("config", manifest.GetProperty("config")) };
    wanted.AddRange(manifest.GetProperty("layers").EnumerateArray().Select(layer => ("layer", layer)));
    int problemCount = 0;
    foreach ((string role, JsonElement descriptor) in wanted)
    {
        string digest = descriptor.GetProperty("digest").GetString()!;
        long size = descriptor.GetProperty("size").GetInt64();
        string? problem = await FindAProblemAsync(digest, size, storedSizes);
        string verdict = problem ?? $"present, {size} bytes, hash ok";
        Console.WriteLine($"{role} {ShortDigest(digest)}: {verdict}");
        if (problem is not null)
        {
            problemCount++;
        }
    }

    if (problemCount > 0)
    {
        string plural = problemCount == 1 ? "" : "s";
        Console.WriteLine($"image 1.0 landed: no, {problemCount} problem{plural}");
        return;
    }

    Console.WriteLine($"image 1.0 landed: yes, the manifest and {wanted.Count} blobs");
}

// What is wrong with one blob the manifest names, or null when it is there, the right size, and hashes to its name.
async Task<string?> FindAProblemAsync(string digest, long expectedSize, Dictionary<string, long> storedSizes)
{
    if (!storedSizes.TryGetValue(HexHash(digest), out long sizeOnDisk))
    {
        return "MISSING";
    }

    if (sizeOnDisk != expectedSize)
    {
        return $"{sizeOnDisk} bytes, the manifest says {expectedSize}";
    }

    string content = (await ReadAsync(BlobPath(digest)))!;
    string contentHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
    if (contentHash != HexHash(digest))
    {
        return $"{expectedSize} bytes as the manifest says, but the content does not hash to its name";
    }

    return null;
}

// The manifest descriptor that index.json records under the tag 1.0, or null when there is no index.json.
async Task<JsonElement?> FindTheTagAsync()
{
    string? index = await ReadAsync("/demo/app/index.json");
    if (index is null)
    {
        return null;
    }

    return JsonDocument.Parse(index).RootElement
        .GetProperty("manifests")
        .EnumerateArray()
        .First(m => m.GetProperty("annotations").GetProperty("org.opencontainers.image.ref.name").GetString() == "1.0")
        .Clone();
}

// A file of the registry's store through surl-mcp's read_file, or null when it is not there (a tool error).
async Task<string?> ReadAsync(string path)
{
    CallToolResult result = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = path,
    });
    if (result.IsError == true)
    {
        return null;
    }

    return result.StructuredContent!.Value.GetProperty("text").GetString();
}

// A folder of the store through list_files: name, kind and size of each child; empty when there is no such folder.
async Task<List<StoredEntry>> ListAsync(string path)
{
    CallToolResult result = await surl.CallToolAsync("list_files", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = path,
    });
    if (result.IsError == true)
    {
        return [];
    }

    return result.StructuredContent!.Value
        .GetProperty("entries")
        .EnumerateArray()
        .Select(e => new StoredEntry(e.GetProperty("name").GetString()!, e.GetProperty("kind").GetString()!, ByteCount(e)))
        .ToList();
}

// A folder has no byte_count, or a null one; it counts as 0.
long ByteCount(JsonElement entry)
{
    bool hasByteCount = entry.TryGetProperty("byte_count", out JsonElement byteCount)
        && byteCount.ValueKind == JsonValueKind.Number;
    return hasByteCount ? byteCount.GetInt64() : 0L;
}

// One curl-mcp call: curl's exit code, whether the tool called it an error, and standard output on success or
// standard error otherwise.
async Task<CurlCall> CurlAsync(IEnumerable<string> curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments.ToList(),
    });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    bool isToolError = result.IsError == true;
    if (exitCode == 0)
    {
        return new CurlCall(exitCode, isToolError, StreamText(answer, "standardOutput"));
    }

    return new CurlCall(exitCode, isToolError, StreamText(answer, "standardError").Trim());
}

string StreamText(JsonDocument answer, string streamName)
{
    string content = answer.RootElement.GetProperty(streamName).GetProperty("content").GetString() ?? "";
    return content.Replace("\r", "");
}

// A push's outcome in one line: its exit code, and the registry's error code, or curl's own words, from its message.
string Reason(CurlCall call)
{
    if (call.Exit == 0)
    {
        return "exit 0";
    }

    Match registryCode = Regex.Match(call.Text, @"\(([A-Z_]+)[ :)]");
    string detail = registryCode.Success ? registryCode.Groups[1].Value : CurlsOwnWords(call.Text);
    string toolError = call.IsToolError ? "yes" : "no";
    return $"exit {call.Exit}, tool error: {toolError}, {detail}";
}

// curl's message after its "(NN) " prefix.
string CurlsOwnWords(string message) => message[(message.LastIndexOf(") ") + 2)..];

string Digest(string file) => "sha256:" + Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)));

// A digest without its "sha256:" in front: the name the store keeps the blob under.
static string HexHash(string digest) => digest["sha256:".Length..];

static string BlobPath(string digest) => $"{BlobFolder}/{HexHash(digest)}";

// "sha256:" and the first twelve hex digits: enough to tell the blobs apart in the output.
static string ShortDigest(string digest) => digest[..19];

record ImageBlob(string File, string Digest);

record StoredEntry(string Name, string Kind, long Size);

record CurlCall(int Exit, bool IsToolError, string Text);
