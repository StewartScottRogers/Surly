// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent audits an S3 bucket after a sync. The sync is one curl-mcp call that puts every file of out/ into
// the bucket; the audit lists the bucket's store with surl-mcp's list_files, page by page and folder by folder,
// reads what it needs with read_file and reports the objects that are missing, extra or changed against the
// manifest, which is the files in the out/ folder, read as bytes.
// server.pem and server.key are in the folder.
// Run: dotnet run audit.cs [-- drift|clean|partial|client-view|no-listing|resized|paged|nested|read-only]
//   (no argument) sync, then audit
//   drift         sync, then change one object, delete another and add a third, then audit
//   clean         sync, remove the stale object left from the last run, then audit
//   partial       a sync that names a file out/ does not have
//   client-view   compare the store's listing with the listing a client gets over S3
//   no-listing    a server started without --list-directories
//   resized       sync, then replace one object with a longer one and another with bytes that are not text
//   paged         list the store two entries at a time
//   nested        sync, then add an object whose key has a folder in it, then audit
//   read-only     a server started without --allow-uploads
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "sync";
bool isPaged = scenario == "paged";

SortedDictionary<string, byte[]> manifest = WriteTheSourceFolder();

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

JsonElement started = await StartTheS3ServerAsync();
string serverId = started.GetProperty("server_id").GetString()!;
string boundUrl = started.GetProperty("bound_urls")[0].GetString()!;
int port = new Uri(boundUrl).Port;

await RunTheSyncAsync();
await ChangeTheStoreForTheScenarioAsync();

// The audit: every object in the store, key to size, against the manifest. 1000 is the most list_files gives.
int pageSize = isPaged ? 2 : 1000;
int listFilesCalls = 0;
SortedDictionary<string, long> storedSizes = new(StringComparer.Ordinal);
await ListFolderAsync("/reports", "");

if (isPaged)
{
    Console.WriteLine($"list_files calls: {listFilesCalls}, at most {pageSize} entries each");
}

IEnumerable<string> storedObjects = storedSizes.Select(stored => $"{stored.Key}({stored.Value})");
Console.WriteLine($"store: {string.Join(" ", storedObjects)}");

List<string> findings = await CompareTheStoreWithTheManifestAsync();
PrintTheAudit(findings);
return 0;

// The source of the sync: three files in out/. The manifest is what that folder holds, name to bytes.
SortedDictionary<string, byte[]> WriteTheSourceFolder()
{
    Directory.CreateDirectory("out");
    File.WriteAllText("out/a.csv", "region,total\nnorth,1200\n");
    File.WriteAllText("out/b.csv", "region,total\nsouth,950\n");
    File.WriteAllText("out/c.csv", "region,total\neast,700\n");

    SortedDictionary<string, byte[]> sourceFiles = new(StringComparer.Ordinal);
    foreach (string file in Directory.EnumerateFiles("out", "*", SearchOption.AllDirectories))
    {
        string key = Path.GetRelativePath("out", file).Replace('\\', '/');
        sourceFiles[key] = File.ReadAllBytes(file);
    }

    return sourceFiles;
}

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

// surl-mcp: an S3 server in memory, with the bucket reports holding an object a past run left behind.
async Task<JsonElement> StartTheS3ServerAsync()
{
    var serverArguments = new List<string>
    {
        "--cert", "server.pem", "--key", "server.key", "--user", "AKIAIOSFODNN7EXAMPLE:s3cret",
    };

    bool shouldAllowUploads = scenario != "read-only";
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
        ["listen_urls"] = new[] { "s3://127.0.0.1:0" },
        ["arguments"] = serverArguments,
        ["files"] = new Dictionary<string, string> { ["reports/old.csv"] = "region,total\nwest,1\n" },
    });
    return result.StructuredContent!.Value;
}

// The sync: one curl call, a put for each file it is given.
async Task RunTheSyncAsync()
{
    string[] fileNames = scenario == "partial"
        ? ["a.csv", "gone.csv", "b.csv", "c.csv"]
        : ["a.csv", "b.csv", "c.csv"];

    List<string> syncArguments = ["-sS", .. S3Options()];
    foreach (string fileName in fileNames)
    {
        syncArguments.AddRange(["-T", $"out/{fileName}", $"s3://reports/{fileName}"]);
    }

    CurlAnswer answer = await CurlAsync(syncArguments);
    string complaint = LastCurlComplaint(answer.Text);
    string complaintPart = complaint.Length > 0 ? $", {complaint}" : "";
    Console.WriteLine($"sync: exit {answer.ExitCode}, tool error: {YesOrNo(answer.IsError)}{complaintPart}");
}

// Of curl's complaints, the last line, which carries the error code.
string LastCurlComplaint(string text)
{
    int lastComplaintStart = text.LastIndexOf("curl: (");
    if (lastComplaintStart < 0)
    {
        return text;
    }

    return text[lastComplaintStart..];
}

async Task ChangeTheStoreForTheScenarioAsync()
{
    switch (scenario)
    {
        case "drift":
            // Someone changes an object to text of the same length, deletes another and leaves a third.
            await PutTextAsync("/reports/a.csv", "region,total\nnorth,9999\n");
            await DeleteFileAsync("/reports/b.csv");
            await PutTextAsync("/reports/z.csv", "extra\n");
            break;
        case "resized":
            await PutTextAsync("/reports/a.csv", "region,total\nnorth,12000\n");
            // The same 23 bytes as b.csv, but for a zero byte at the end.
            await PutBytesAsync("/reports/b.csv", "region,total\nsouth,950\0"u8.ToArray());
            break;
        case "clean":
            await DeleteFileAsync("/reports/old.csv");
            break;
        case "nested":
            await PutTextAsync("/reports/2026/n.csv", "extra\n");
            break;
        case "client-view":
            await ShowTheClientListingAsync();
            break;
        case "no-listing":
            await ShowTheRefusedClientListingAsync();
            break;
    }
}

async Task ShowTheClientListingAsync()
{
    CurlAnswer listing = await CurlAsync(["-s", .. S3Options(), "s3://reports/"]);
    Console.WriteLine($"client listing: {listing.Text}");
}

async Task ShowTheRefusedClientListingAsync()
{
    CurlAnswer refusal = await CurlAsync(["-sS", .. S3Options(), "s3://reports/"]);
    Console.WriteLine($"client listing: exit {refusal.ExitCode}, tool error: {YesOrNo(refusal.IsError)}, {refusal.Text}");
}

async Task<List<string>> CompareTheStoreWithTheManifestAsync()
{
    List<string> differences = [];
    foreach ((string name, byte[] expectedBytes) in manifest)
    {
        string? difference = await DescribeDifferenceAsync(name, expectedBytes);
        if (difference is not null)
        {
            differences.Add(difference);
        }
    }

    IEnumerable<string> extraObjects = storedSizes.Keys
        .Where(name => !manifest.ContainsKey(name))
        .Select(name => $"extra {name}");
    differences.AddRange(extraObjects);
    return differences;
}

// Null when the stored object matches the manifest. The same size proves nothing, so the bytes are read.
async Task<string?> DescribeDifferenceAsync(string name, byte[] expectedBytes)
{
    if (!storedSizes.TryGetValue(name, out long storedSize))
    {
        return $"missing {name}";
    }

    if (storedSize != expectedBytes.Length)
    {
        return $"changed {name}: {storedSize} bytes, expected {expectedBytes.Length}";
    }

    byte[] storedBytes = await ReadFileAsync($"/reports/{name}");
    bool hasSameBytes = storedBytes.SequenceEqual(expectedBytes);
    return hasSameBytes ? null : $"changed {name}: same size, different bytes";
}

void PrintTheAudit(List<string> differences)
{
    if (differences.Count == 0)
    {
        Console.WriteLine($"audit: bucket matches the manifest, {manifest.Count} objects");
        return;
    }

    Console.WriteLine($"audit: {string.Join("; ", differences)}");
}

// The options every S3 request from curl needs: the certificate, the signing login, and a route to the server.
string[] S3Options() =>
    ["--cacert", "server.pem", "--connect-to", $"::127.0.0.1:{port}", "-u", "AKIAIOSFODNN7EXAMPLE:s3cret"];

string YesOrNo(bool answer) => answer ? "yes" : "no";

// One curl-mcp call: the exit code, whether the tool called it an error, and standard output and error together.
async Task<CurlAnswer> CurlAsync(List<string> curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerJson = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerJson);
    JsonElement root = answer.RootElement;

    string[] outputs = [ReadStream(root, "standardOutput"), ReadStream(root, "standardError")];
    string combinedOutput = string.Join(" | ", outputs.Where(output => output.Length > 0)).Replace("\n", " ");
    int exitCode = root.GetProperty("exitCode").GetInt32();
    bool isError = result.IsError == true;
    return new CurlAnswer(exitCode, isError, combinedOutput);
}

string ReadStream(JsonElement root, string streamName)
{
    string content = root.GetProperty(streamName).GetProperty("content").GetString() ?? "";
    return content.Replace("\r", "").Trim();
}

// One folder of the store, page after page until has_more is false, and every folder under it.
async Task ListFolderAsync(string path, string keyPrefix)
{
    string? lastNameSeen = null;
    bool hasMorePages = true;
    while (hasMorePages)
    {
        Dictionary<string, object?> listArguments = new()
        {
            ["server_id"] = serverId,
            ["path"] = path,
            ["limit"] = pageSize,
        };
        if (lastNameSeen is not null)
        {
            listArguments["after_name"] = lastNameSeen;
        }

        JsonElement page = await CallSurlAsync("list_files", listArguments);
        listFilesCalls++;
        foreach (JsonElement entry in page.GetProperty("entries").EnumerateArray())
        {
            lastNameSeen = entry.GetProperty("name").GetString()!;
            await RecordEntryAsync(entry, path, keyPrefix, lastNameSeen);
        }

        hasMorePages = page.GetProperty("has_more").GetBoolean();
    }
}

async Task RecordEntryAsync(JsonElement entry, string path, string keyPrefix, string name)
{
    bool isFolder = entry.GetProperty("kind").GetString() == "folder";
    if (isFolder)
    {
        await ListFolderAsync($"{path}/{name}", $"{keyPrefix}{name}/");
        return;
    }

    storedSizes[keyPrefix + name] = entry.GetProperty("byte_count").GetInt64();
}

// The bytes of a stored file: read_file answers text when they are plain UTF-8, base64 when not.
async Task<byte[]> ReadFileAsync(string path)
{
    JsonElement file = await CallSurlAsync("read_file", new() { ["server_id"] = serverId, ["path"] = path });
    if (file.TryGetProperty("text", out JsonElement text))
    {
        return Encoding.UTF8.GetBytes(text.GetString()!);
    }

    return file.GetProperty("base64").GetBytesFromBase64();
}

async Task PutTextAsync(string path, string text) =>
    await CallSurlAsync("put_file", new() { ["server_id"] = serverId, ["path"] = path, ["text"] = text });

async Task PutBytesAsync(string path, byte[] bytes) =>
    await CallSurlAsync("put_file", new() { ["server_id"] = serverId, ["path"] = path, ["base64"] = Convert.ToBase64String(bytes) });

async Task DeleteFileAsync(string path) =>
    await CallSurlAsync("delete_file", new() { ["server_id"] = serverId, ["path"] = path });

// One surl-mcp call, answered as its structured content.
async Task<JsonElement> CallSurlAsync(string tool, Dictionary<string, object?> toolArguments)
{
    CallToolResult result = await surl.CallToolAsync(tool, toolArguments);
    return result.StructuredContent!.Value;
}

record CurlAnswer(int ExitCode, bool IsError, string Text);
