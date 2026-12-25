// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent syncs a folder to an S3 bucket: surl-mcp is the bucket, curl-mcp lists it with sizes and ETags and
// puts each file whose hash is not the ETag of the object of its name, and after one file changes puts only that
// one, which the listing and surl-mcp's events then prove. server.pem and server.key are in the folder.
// Run: dotnet run program.cs [-- <case>]
//   sync (default)      sync the folder, list the bucket, compare the store with the folder
//   one-put-per-file    count the objects the server stored for the sync
//   listing-with-sizes  the signed listing's size and ETag of each key
//   resync-one-file     change one file and sync again
//   one-more-put        count the objects stored after the second sync
//   listing-proves-it   the listing before and after the second sync
//   changed-file-reads-back   get the changed object
//   nothing-changed     sync twice with no change between
//   wrong-secret        a put signed with the wrong secret
//   uploads-off         a put to a bucket started without --allow-uploads
//   nothing-arrived     a get after that refused put
//   listing-off         a listing of a bucket started without --list-directories
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "sync";

// The folder to sync, inside the folder both hosts are confined to: three small reports.
Directory.CreateDirectory("site");
File.WriteAllText("site/a.csv", "region,total\nnorth,1200\n");
File.WriteAllText("site/b.csv", "region,total\nsouth,950\n");
File.WriteAllText("site/c.csv", "region,total\neast,700\n");

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string thisFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

(string serverId, int port) = await StartTheBucketAsync();
string secret = scenario == "wrong-secret" ? "wrong" : "s3cret";

switch (scenario)
{
    case "one-put-per-file":
        await SyncAsync();
        Console.WriteLine($"puts so far: {await CountStoredPutsAsync()}");
        break;
    case "listing-with-sizes":
        await ShowTheListingWithSizesAsync();
        break;
    case "resync-one-file" or "one-more-put":
        await ResyncAfterOneFileChangesAsync();
        break;
    case "listing-proves-it":
        await CompareTheListingBeforeAndAfterAsync();
        break;
    case "changed-file-reads-back":
        await SyncAsync();
        ChangeOneFile();
        await SyncAsync();
        CurlCall changed = await CurlAsync(["s3://reports/b.csv"]);
        Console.Write(changed.Text);
        break;
    case "nothing-changed":
        await SyncTwiceWithNoChangeAsync();
        break;
    case "wrong-secret" or "uploads-off":
        Console.WriteLine($"put a.csv: {DescribeRefusal(await PutAsync("a.csv"))}");
        break;
    case "nothing-arrived":
        Console.WriteLine($"put a.csv: {DescribeRefusal(await PutAsync("a.csv"))}");
        Console.WriteLine($"get a.csv: {DescribeRefusal(await CurlAsync(["s3://reports/a.csv"]))}");
        break;
    case "listing-off":
        Console.WriteLine($"list: {DescribeRefusal(await CurlAsync(["s3://reports/"]))}");
        break;
    default:
        await SyncAndCompareTheStoreWithTheFolderAsync();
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

// surl-mcp: the bucket, in memory, with an object that was there before the sync.
async Task<(string ServerId, int Port)> StartTheBucketAsync()
{
    bool areUploadsOff = scenario is "uploads-off" or "nothing-arrived";
    var serverArguments = new List<string>
    {
        "--cert", "server.pem",
        "--key", "server.key",
        "--user", "AKIAIOSFODNN7EXAMPLE:s3cret",
    };
    if (!areUploadsOff)
    {
        serverArguments.Add("--allow-uploads");
    }

    if (scenario != "listing-off")
    {
        serverArguments.Add("--list-directories");
    }

    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "s3://127.0.0.1:0" },
        ["arguments"] = serverArguments,
        ["files"] = new Dictionary<string, string> { ["reports/old.csv"] = "stale\n" },
    });
    JsonElement answer = started.StructuredContent!.Value;
    string id = answer.GetProperty("server_id").GetString()!;
    var boundUrl = new Uri(answer.GetProperty("bound_urls")[0].GetString()!);
    return (id, boundUrl.Port);
}

void ChangeOneFile() => File.WriteAllText("site/b.csv", "region,total\nsouth,19500\n");

IEnumerable<string> FilesToSync() => Directory.GetFiles("site").Order(StringComparer.Ordinal);

async Task SyncAndCompareTheStoreWithTheFolderAsync()
{
    Console.WriteLine($"synced: {string.Join(" ", await SyncAsync())}");
    Console.WriteLine($"listing: {await ListNamesAsync()}");
    // The store, read with surl-mcp's read_file, with no S3 in between.
    foreach (string file in FilesToSync())
    {
        string name = Path.GetFileName(file);
        CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["path"] = $"/reports/{name}",
        });
        string? storedText = read.StructuredContent!.Value.GetProperty("text").GetString();
        bool isTheSameAsTheFolder = storedText == File.ReadAllText(file);
        Console.WriteLine($"{name} in the store matches the folder: {isTheSameAsTheFolder}");
    }
}

async Task ShowTheListingWithSizesAsync()
{
    await SyncAsync();
    foreach ((string key, ListedObject listed) in await ListSizesAndETagsAsync())
    {
        Console.WriteLine($"{key} {listed.Size} {listed.ETag}");
    }
}

async Task ResyncAfterOneFileChangesAsync()
{
    await SyncAsync();
    ChangeOneFile();
    Console.WriteLine($"changed: {string.Join(" ", await SyncAsync())}");
    if (scenario == "one-more-put")
    {
        Console.WriteLine($"puts so far: {await CountStoredPutsAsync()}");
        return;
    }

    Console.WriteLine($"listing: {await ListNamesAsync()}");
}

async Task CompareTheListingBeforeAndAfterAsync()
{
    await SyncAsync();
    Dictionary<string, ListedObject> before = await ListSizesAndETagsAsync();
    ChangeOneFile();
    await SyncAsync();
    foreach ((string key, ListedObject after) in await ListSizesAndETagsAsync())
    {
        ListedObject earlier = before[key];
        bool isUnchanged = earlier.ETag == after.ETag;
        string comparison = isUnchanged
            ? $"unchanged, {after.Size} bytes"
            : $"{earlier.Size} -> {after.Size} bytes, new ETag";
        Console.WriteLine($"{key}: {comparison}");
    }
}

async Task SyncTwiceWithNoChangeAsync()
{
    await SyncAsync();
    List<string> putAgain = await SyncAsync();
    string secondSync = putAgain.Count > 0 ? string.Join(" ", putAgain) : "nothing";
    Console.WriteLine($"second sync put: {secondSync}");
    Console.WriteLine($"puts so far: {await CountStoredPutsAsync()}");
}

// A sync: put each file of site/ whose MD5 is not the ETag of the object of that name. Returns what it put.
async Task<List<string>> SyncAsync()
{
    Dictionary<string, ListedObject> inTheBucket = await ListSizesAndETagsAsync();
    var namesPut = new List<string>();
    foreach (string file in FilesToSync())
    {
        string name = Path.GetFileName(file);
        string md5 = Convert.ToHexStringLower(MD5.HashData(File.ReadAllBytes(file)));
        bool isAlreadyThere = inTheBucket.TryGetValue(name, out ListedObject? listed) && listed.ETag == md5;
        if (isAlreadyThere)
        {
            continue;
        }

        await PutAsync(name);
        namesPut.Add(name);
    }

    return namesPut;
}

// A put of one file of site/ through s3://, in one curl-mcp call.
Task<CurlCall> PutAsync(string name) => CurlAsync(["-T", $"site/{name}", $"s3://reports/{name}"]);

// The bucket's names, from the s3:// listing: one a line.
async Task<string> ListNamesAsync()
{
    CurlCall listing = await CurlAsync(["s3://reports/"]);
    string[] names = listing.Text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
    return string.Join(" ", names);
}

// The size and ETag of each key, from ListObjectsV2 signed with AWS Signature Version 4 over HTTPS to the
// bucket's host name. The signed request is HTTP/1.1.
async Task<Dictionary<string, ListedObject>> ListSizesAndETagsAsync()
{
    CurlCall listing = await CurlAsync(["--http1.1", "--aws-sigv4", "aws:amz:us-east-1:s3", "https://reports.s3.us-east-1.amazonaws.com/?list-type=2"]);
    return Regex.Matches(listing.Text, "<Key>([^<]*)</Key>.*?<ETag>\"([^\"]*)\"</ETag><Size>(\\d+)</Size>")
        .ToDictionary(
            m => m.Groups[1].Value,
            m => new ListedObject(long.Parse(m.Groups[3].Value), m.Groups[2].Value));
}

// One curl-mcp call. Every request goes to the server with the certificate and the login; the exit code, whether
// the tool called it an error, and the text: standard output on success, standard error otherwise.
async Task<CurlCall> CurlAsync(IEnumerable<string> transferArguments)
{
    List<string> curlArguments =
    [
        "-sS",
        "--cacert", "server.pem",
        "--connect-to", $"::127.0.0.1:{port}",
        "-u", $"AKIAIOSFODNN7EXAMPLE:{secret}",
        .. transferArguments,
    ];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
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

// A refusal as one line: curl's exit code, whether the tool called it an error, and S3's status and error code.
string DescribeRefusal(CurlCall call)
{
    Match refusal = Regex.Match(call.Text, @"S3 returned error (\d+): (\w+)");
    string toolError = call.IsToolError ? "yes" : "no";
    string status = refusal.Groups[1].Value;
    string errorCode = refusal.Groups[2].Value;
    return $"exit {call.Exit}, tool error: {toolError}, {status} {errorCode}";
}

// The content store's change events surl-mcp kept.
async Task<JsonElement> StoreChangedEventsAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "content",
    });
    return result.StructuredContent!.Value;
}

// How many objects the server has stored for requests. The object that was there before the sync was seeded,
// not put, so it has no exchange behind it. A put also stores the object's metadata, a change of its own.
async Task<int> CountStoredPutsAsync()
{
    JsonElement events = await StoreChangedEventsAsync();
    return events.GetProperty("events")
        .EnumerateArray()
        .Where(IsAWrite)
        .Count(HasAnExchangeBehindIt);
}

bool IsAWrite(JsonElement storeChange) => storeChange.GetProperty("change").GetString() == "written";

bool HasAnExchangeBehindIt(JsonElement storeChange) =>
    storeChange.TryGetProperty("exchange_id", out JsonElement exchangeId)
    && exchangeId.ValueKind == JsonValueKind.Number;

record ListedObject(long Size, string ETag);

record CurlCall(int Exit, bool IsToolError, string Text);
