// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs a build's push and a deploy's pull against a test registry: surl-mcp is the
// registry, curl-mcp's curl tool pushes and pulls, and the agent compares three digests, the
// manifest file the build pushed, the tag the registry recorded, and the manifest the deploy
// pulled, then checks each blob the manifest names.
// Run: dotnet run push-and-pull.cs -- <case>
//   tag        build 41 pushed under 1.0 and pulled by its tag (the default)
//   moved      a rebuild pushes build 42 under 1.0 before the pull
//   pinned     the same, but the pull is by the manifest's digest
//   unknown    the pull asks for a tag never pushed
//   changed    build 41's layer is overwritten in the store before the pull by digest
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "tag";
const string Build41LayerDigest = "sha256:33984613b0129bf0f7350dad5e7e372ccbfd585857d4cc9da2f1e333ac5b7603";
const string Build42LayerDigest = "sha256:cdb288a305e18bfa3b50b6762520d8b133efab26e67ba430d803221c6bc976fc";
const string EmptyConfigDigest = "sha256:44136fa355b3678a1146ad16f7e8649e94fb4fc21fe77e8310c060f61caaff8a";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string thisFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

(string serverId, string repository) = await StartTheRegistryAsync();

string pushedDigest = await PushBuild41Async();
if (scenario is "moved" or "pinned")
{
    await PushBuild42UnderTheSameTagAsync();
}

if (scenario == "changed")
{
    await OverwriteBuild41sLayerAsync();
}

await ShowWhatTheRegistryRecordedAsync();

// The deploy: pull the manifest, compare, then pull and check each blob it names.
string reference = scenario switch
{
    "pinned" or "changed" => "@" + pushedDigest,
    "unknown" => ":2.0",
    _ => ":1.0",
};
CurlCall pull = await CurlAsync("deploy:d3ploy", repository + reference);
if (pull.Exit != 0)
{
    Console.WriteLine($"pull {reference}: exit {pull.Exit}, {pull.Text}");
    return 1;
}

string pulledDigest = Digest(Encoding.UTF8.GetBytes(pull.Text));
Console.WriteLine($"pulled {reference}: {pulledDigest}");
if (pulledDigest != pushedDigest)
{
    Console.WriteLine("verdict: not the image the build pushed");
    return 1;
}

bool isEveryBlobIntact = await CheckEveryBlobTheManifestNamesAsync(pull.Text);
if (!isEveryBlobIntact)
{
    return 1;
}

Console.WriteLine($"verdict: {reference} is the image the build pushed");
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

// The test registry: TLS with the certificate from setup, an account for the build and one for
// the deploy, pushes allowed, the store in memory.
async Task<(string ServerId, string Repository)> StartTheRegistryAsync()
{
    string[] serverArguments =
    [
        "--cert", "server.pem",
        "--key", "server.key",
        "--user", "build:b1ld",
        "--user", "deploy:d3ploy",
        "--allow-uploads",
    ];
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "oci://127.0.0.1:0" },
        ["arguments"] = serverArguments,
    });
    JsonElement answer = started.StructuredContent!.Value;
    string id = answer.GetProperty("server_id").GetString()!;
    string boundUrl = answer.GetProperty("bound_urls")[0].GetString()!;
    return (id, boundUrl + "demo/app");
}

// The build: one call pushes the config, the layer and the manifest under 1.0.
async Task<string> PushBuild41Async()
{
    CurlCall push = await CurlAsync("build:b1ld",
        "-T", "empty.json", $"{repository}@{EmptyConfigDigest}",
        "-T", "app.txt", $"{repository}@{Build41LayerDigest}",
        "-T", "manifest.json", $"{repository}:1.0");
    byte[] manifestFile = File.ReadAllBytes(Path.Combine(thisFolder, "manifest.json"));
    string manifestDigest = Digest(manifestFile);
    Console.WriteLine($"push: exit {push.Exit}, manifest.json is {manifestDigest}");
    return manifestDigest;
}

async Task PushBuild42UnderTheSameTagAsync()
{
    CurlCall rebuild = await CurlAsync("build:b1ld",
        "-T", "app-42.txt", $"{repository}@{Build42LayerDigest}",
        "-T", "manifest-42.json", $"{repository}:1.0");
    Console.WriteLine($"rebuild push: exit {rebuild.Exit}");
}

// Other bytes of the same length over build 41's layer, as the store's owner, not a client.
async Task OverwriteBuild41sLayerAsync()
{
    string layerPath = $"/demo/app/blobs/sha256/{Build41LayerDigest["sha256:".Length..]}";
    await surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = layerPath,
        ["text"] = "app build 42\n",
    });
    Console.WriteLine("layer overwritten with put_file");
}

// What the registry recorded: the tag in index.json, and the digest it points at.
async Task ShowWhatTheRegistryRecordedAsync()
{
    CallToolResult index = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/demo/app/index.json",
    });
    string indexText = index.StructuredContent!.Value.GetProperty("text").GetString()!;
    using JsonDocument layout = JsonDocument.Parse(indexText);
    foreach (JsonElement entry in layout.RootElement.GetProperty("manifests").EnumerateArray())
    {
        Console.WriteLine($"index.json: {TagOf(entry)} -> {entry.GetProperty("digest").GetString()}");
    }
}

string TagOf(JsonElement indexEntry)
{
    if (!indexEntry.TryGetProperty("annotations", out JsonElement annotations))
    {
        return "(no tag)";
    }

    return annotations.GetProperty("org.opencontainers.image.ref.name").GetString()!;
}

// Pulls each blob the manifest names and checks its hash; stops at the first that will not pull.
async Task<bool> CheckEveryBlobTheManifestNamesAsync(string manifestText)
{
    using JsonDocument manifest = JsonDocument.Parse(manifestText);
    IEnumerable<JsonElement> descriptors = new[] { manifest.RootElement.GetProperty("config") }
        .Concat(manifest.RootElement.GetProperty("layers").EnumerateArray());
    foreach (JsonElement descriptor in descriptors)
    {
        string digest = descriptor.GetProperty("digest").GetString()!;
        CurlCall blobPull = await CurlAsync("deploy:d3ploy", $"{repository}@{digest}");
        if (blobPull.Exit != 0)
        {
            Console.WriteLine($"blob {ShortDigest(digest)}: exit {blobPull.Exit}, {blobPull.Text}");
            return false;
        }

        byte[] blob = Encoding.UTF8.GetBytes(blobPull.Text);
        string hashVerdict = Digest(blob) == digest ? "hash ok" : "HASH DIFFERS";
        Console.WriteLine($"blob {ShortDigest(digest)}: {blob.Length} bytes, {hashVerdict}");
    }

    return true;
}

// One call of the curl tool with the registry's certificate and an account; answers curl's exit
// code and standard output, or the first line of standard error when curl failed.
async Task<CurlCall> CurlAsync(string account, params string[] transferArguments)
{
    string[] curlArguments = new[] { "-s", "-S", "--cacert", "server.pem", "-u", account }
        .Concat(transferArguments)
        .ToArray();
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(ran.Content.OfType<TextContentBlock>().Single().Text);
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    if (exitCode == 0)
    {
        string standardOutput = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;
        return new CurlCall(exitCode, standardOutput);
    }

    string standardError = answer.RootElement.GetProperty("standardError").GetProperty("content").GetString()!;
    string firstErrorLine = standardError.Split('\n')[0].TrimEnd('\r');
    return new CurlCall(exitCode, firstErrorLine);
}

// "sha256:" and the first twelve hex digits: enough to tell the blobs apart in the output.
static string ShortDigest(string digest) => digest[..19];

static string Digest(byte[] bytes) => "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes));

record CurlCall(int Exit, string Text);
