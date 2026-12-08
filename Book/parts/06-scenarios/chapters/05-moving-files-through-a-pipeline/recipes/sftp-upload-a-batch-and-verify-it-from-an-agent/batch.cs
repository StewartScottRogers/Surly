// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent uploads a batch of files over SFTP to a pinned host key with curl-mcp, then lists the server's side and
// compares every name and size. host_key and host_key.pub come from setup: in recipe.yml.
// Run: dotnet run batch.cs [-- all|glob|glob-escape|wrong-pin|missing|short|repaired|uploads-off|no-listing]
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "all";

// The batch, written under the folder both hosts are confined to. Sizes are what the comparison checks.
string workingFolder = Directory.GetCurrentDirectory();
Directory.CreateDirectory("batch");
Directory.CreateDirectory("short");
File.WriteAllText("batch/notes.txt", "release notes\n");
File.WriteAllText("batch/config.ini", "[app]\nname = demo\n");
File.WriteAllText("batch/data.csv", "id,name\n1,a\n2,b\n");
File.WriteAllBytes("batch/blob.bin", new byte[1500]);
File.WriteAllBytes("short/blob.bin", new byte[1000]);
Dictionary<string, long> localSizes = Directory.GetFiles("batch")
    .ToDictionary(file => Path.GetFileName(file), file => new FileInfo(file).Length);
string[] wholeBatch = [.. localSizes.Keys];
string[] firstThreeFiles = ["notes.txt", "config.ini", "data.csv"];

// Both hosts start at once: each takes seconds to come up on a loaded machine.
Task<McpClient> surlStarting = StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
Task<McpClient> curlStarting = StartHostAsync("curl-mcp", "CURL_MCP_ROOT");
await using McpClient surl = await surlStarting;
await using McpClient curl = await curlStarting;

JsonElement started = await StartTheSftpServerAsync();
string serverId = started.GetProperty("server_id").GetString()!;
string serverRoot = started.GetProperty("bound_urls")[0].GetString()!;

// The pin: the SHA-256 of the host key's blob, in base64 without padding, as ssh-keygen -l writes it.
string publicKeyLine = File.ReadAllText("host_key.pub");
byte[] hostKeyBlob = Convert.FromBase64String(publicKeyLine.Split(' ')[1]);
string pin = Convert.ToBase64String(SHA256.HashData(hostKeyBlob)).TrimEnd('=');
string wrongPin = new('A', 43);

// Each scenario is one call of the curl tool, which is one curl process: its -T pairs upload, in order, and the folder
// URL at the end lists /inbox/ on the same connection.
switch (scenario)
{
    case "all":
        await UploadAndCheckAsync(pin, UploadPairs("batch", wholeBatch), shouldList: true);
        break;
    case "glob":
        // One -T with a glob: curl expands it, and each file goes to the folder URL under its own name.
        await UploadAndCheckAsync(pin, ["-T", "batch/{blob.bin,config.ini,data.csv,notes.txt}", $"{serverRoot}inbox/"], shouldList: true);
        break;
    case "glob-escape":
        await ShowTheGlobEscapeRefusedAsync();
        break;
    case "wrong-pin":
        await UploadAndCheckAsync(wrongPin, UploadPairs("batch", ["notes.txt"]), shouldList: false);
        break;
    case "missing":
        await UploadAndCheckAsync(pin, UploadPairs("batch", firstThreeFiles), shouldList: true);
        break;
    case "short":
        string[] shortUploads = [.. UploadPairs("batch", firstThreeFiles), .. UploadPairs("short", ["blob.bin"])];
        await UploadAndCheckAsync(pin, shortUploads, shouldList: true);
        break;
    case "repaired":
        // The short file first, then the whole batch over it, in one process.
        string[] repairingUploads =
        [
            .. UploadPairs("batch", firstThreeFiles),
            .. UploadPairs("short", ["blob.bin"]),
            .. UploadPairs("batch", wholeBatch),
        ];
        await UploadAndCheckAsync(pin, repairingUploads, shouldList: true);
        break;
    case "uploads-off":
        await UploadAndCheckAsync(pin, UploadPairs("batch", ["notes.txt"]), shouldList: false);
        break;
    case "no-listing":
        await UploadAndCheckAsync(pin, UploadPairs("batch", ["notes.txt"]), shouldList: true);
        break;
}
return 0;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var options = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(options));
}

// surl-mcp: an SFTP server on the host key from setup, with one account. Uploads and listings are on unless
// the scenario turns one off.
async Task<JsonElement> StartTheSftpServerAsync()
{
    var serverArguments = new List<string> { "--hostkey", "host_key", "--user", "alice:s3cret" };

    bool shouldAllowUploads = scenario != "uploads-off";
    if (shouldAllowUploads)
    {
        serverArguments.Add("--allow-uploads");
    }

    bool shouldListDirectories = scenario != "no-listing";
    if (shouldListDirectories)
    {
        serverArguments.Add("--list-directories");
    }

    CallToolResult result = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "sftp://127.0.0.1:0" },
        ["arguments"] = serverArguments.ToArray(),
    });
    return result.StructuredContent!.Value;
}

// curl-mcp checks every expansion of the glob; one outside CURL_MCP_ROOT refuses the call before curl runs.
async Task ShowTheGlobEscapeRefusedAsync()
{
    JsonElement refused = await CurlAsync(
        "-s", "-S", "--hostpubsha256", pin, "-u", "alice:s3cret",
        "-T", "batch/{notes.txt,../../outside.txt}", $"{serverRoot}inbox/");
    string failureKind = refused.GetProperty("failure").GetProperty("kind").GetString()!;
    Console.WriteLine($"curl-mcp: {failureKind}");
}

// The -T pairs for some files of a folder: the local path, then where it goes.
string[] UploadPairs(string folder, string[] names) => names
    .SelectMany(name => new[] { "-T", $"{folder}/{name}", $"{serverRoot}inbox/{name}" })
    .ToArray();

// One call: the pinned host key, the login, --ftp-create-dirs for /inbox/, the uploads, and the listing when asked.
// Without a listing, only the exit code matters; with one, a zero exit code carries the long listing, which is
// compared with the local batch: every name and size.
async Task UploadAndCheckAsync(string hostPin, string[] uploads, bool shouldList)
{
    var curlArguments = new List<string> { "-s", "-S", "--hostpubsha256", hostPin, "-u", "alice:s3cret", "--ftp-create-dirs" };
    curlArguments.AddRange(uploads);
    if (shouldList)
    {
        curlArguments.Add($"{serverRoot}inbox/");
    }

    JsonElement answer = await CurlAsync([.. curlArguments]);
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    if (exitCode != 0)
    {
        string whatFailed = shouldList ? "listing refused" : "upload";
        Console.WriteLine($"{whatFailed}: exit code {exitCode}");
        return;
    }

    if (!shouldList)
    {
        Console.WriteLine("upload: ok");
        return;
    }

    string listing = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Dictionary<string, long> remoteSizes = ParseLongListing(listing);
    List<string> problems = FindProblems(remoteSizes);
    if (problems.Count > 0)
    {
        problems.ForEach(Console.WriteLine);
        return;
    }

    IEnumerable<string> matchedFiles = remoteSizes
        .OrderBy(remote => remote.Key, StringComparer.Ordinal)
        .Select(remote => $"{remote.Key} {remote.Value}");
    Console.WriteLine($"all {localSizes.Count} files match: {string.Join(", ", matchedFiles)}");

    await ConfirmTheStoreAgreesAsync();
}

// The long listing: one "name size" pair for each file.
Dictionary<string, long> ParseLongListing(string listing) => listing
    .Split('\n', StringSplitOptions.RemoveEmptyEntries)
    .Select(line => line.TrimEnd('\r').Split(' ', StringSplitOptions.RemoveEmptyEntries))
    .ToDictionary(fields => fields[^1], fields => long.Parse(fields[4]));

List<string> FindProblems(Dictionary<string, long> remoteSizes)
{
    var problems = new List<string>();
    foreach ((string name, long localSize) in localSizes.OrderBy(local => local.Key, StringComparer.Ordinal))
    {
        if (!remoteSizes.TryGetValue(name, out long remoteSize))
        {
            problems.Add($"missing: {name} ({localSize})");
            continue;
        }

        if (remoteSize != localSize)
        {
            problems.Add($"size: {name} local {localSize}, remote {remoteSize}");
        }
    }

    return problems;
}

// The store agrees: surl-mcp's list_files reads what the server holds, with byte counts.
async Task ConfirmTheStoreAgreesAsync()
{
    CallToolResult stored = await surl.CallToolAsync("list_files", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/inbox",
    });
    Dictionary<string, long> storedSizes = stored.StructuredContent!.Value
        .GetProperty("entries")
        .EnumerateArray()
        .ToDictionary(entry => entry.GetProperty("name").GetString()!, entry => entry.GetProperty("byte_count").GetInt64());

    bool hasSameCount = storedSizes.Count == localSizes.Count;
    bool hasEverySize = localSizes.All(local => storedSizes.GetValueOrDefault(local.Key) == local.Value);
    bool doesStoreAgree = hasSameCount && hasEverySize;
    Console.WriteLine($"the store agrees: {doesStoreAgree}");
}

async Task<JsonElement> CurlAsync(params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerJson = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerJson).RootElement;
}
