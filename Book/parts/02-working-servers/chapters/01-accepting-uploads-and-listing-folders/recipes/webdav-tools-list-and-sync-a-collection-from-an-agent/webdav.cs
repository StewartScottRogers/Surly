// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent lists a WebDAV collection through curl-mcp's curl tool with --webdav-list, syncs it into
// a local folder with --webdav-sync, and checks each synced file against the server's copy.
// The collection is served by dav-server.py on the port given, a stand-in that can give bad answers;
// one scenario starts a surl-mcp server without --webdav to show what --webdav-list gets from it.
// Run: dotnet run webdav.cs -- <scenario> <port of dav-server.py>
//   sync          sync the collection into mirror/, then compare each file with a transfer GET
//   list          list the collection
//   request       the listing's request and answer, from curl -v
//   again         sync twice into the same folder
//   changed       sync, change one file and add another, sync again
//   older         sync, make one file older than the server's, sync again
//   newer         sync, edit one file without changing its length, sync again
//   escape        sync a collection that lists an entry outside itself
//   locked        list a collection the server refuses with 403
//   garbled       list a collection whose 207 answer is not XML
//   outside-root  sync into a folder outside CURL_MCP_ROOT
//   transfer      send PROPFIND with curl-mcp's transfer tool
//   surl          list a surl-mcp server
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];
string collectionUrl = $"http://127.0.0.1:{int.Parse(args[1])}/";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

bool hasSucceeded = scenario switch
{
    "sync" => await SyncAndCheckAsync("mirror"),
    "list" => await ShowAnswerAsync(await RunCurlAsync(["-sS", "--webdav-list", collectionUrl])),
    "request" => await ShowListingRequestAsync(),
    "again" => await SyncTwiceAsync("again", LeaveTheCopyAlone),
    "changed" => await SyncTwiceAsync("changed", ChangeOneFileAndAddAnother),
    "older" => await SyncTwiceAsync("older", MakeOneFileOlder),
    "newer" => await SyncTwiceAsync("newer", EditOneFileKeepingItsLength),
    "escape" => await ShowAnswerAsync(await RunCurlAsync(["-sS", "--webdav-sync", "safe", collectionUrl + "escape/"])),
    "locked" => await ShowAnswerAsync(await RunCurlAsync(["-sS", "--webdav-list", collectionUrl + "locked/"])),
    "garbled" => await ShowAnswerAsync(await RunCurlAsync(["-sS", "--webdav-list", collectionUrl + "garbled/"])),
    "outside-root" => await SyncOutsideTheRootAsync(),
    "transfer" => await SendPropfindWithTransferAsync(),
    "surl" => await ListSurlAsync(),
    _ => throw new ArgumentException($"no such scenario: {scenario}"),
};

// The program's exit code is the agent's verdict: 0 when curl did what the agent asked.
return hasSucceeded ? 0 : 1;

// The solution: sync the collection, then fetch each file with transfer and compare it with the copy.
async Task<bool> SyncAndCheckAsync(string localFolder)
{
    CurlAnswer synced = await RunCurlAsync(["-sS", "--webdav-sync", localFolder, collectionUrl]);
    await ShowAnswerAsync(synced);
    if (synced.IsError)
    {
        return false;
    }

    bool isEveryCopyIdentical = true;
    foreach (string syncedLine in SyncLines(synced))
    {
        // Each line is "downloaded", a tab, and the local path; the path under the folder is the URL's.
        string localPath = ForwardSlashes(syncedLine.Split('\t')[1]);
        string pathInCollection = localPath[(localFolder.Length + 1)..];
        // Each part of the path is percent-encoded on its own, so "my trip.txt" becomes "my%20trip.txt".
        string encodedPath = string.Join("/", pathInCollection.Split('/').Select(Uri.EscapeDataString));
        JsonElement fetched = ParseToolAnswer(await curl.CallToolAsync("transfer", new Dictionary<string, object?>
        {
            ["url"] = collectionUrl + encodedPath,
        }));
        string serverCopy = fetched.GetProperty("body").GetProperty("content").GetString()!;
        bool isIdentical = serverCopy == File.ReadAllText(localPath);
        Console.WriteLine($"{localPath}: {(isIdentical ? "identical to the server's" : "differs from the server's")}");
        isEveryCopyIdentical &= isIdentical;
    }

    return isEveryCopyIdentical;
}

async Task<bool> ShowListingRequestAsync()
{
    CurlAnswer listed = await RunCurlAsync(["-s", "-v", "--webdav-list", collectionUrl]);
    Console.WriteLine($"curl: exitCode {listed.ExitCode}, failure {listed.FailureKind}, tool error: {(listed.IsError ? "yes" : "no")}");
    foreach (string traceLine in LinesOf(listed.StandardError).Where(line => Regex.IsMatch(line, "^(> PROPFIND |> Depth:|> Content-Type:|< HTTP/)")))
    {
        Console.WriteLine(traceLine);
    }

    return !listed.IsError;
}

// Sync once, let the agent work on the copy, and sync again into the same folder.
async Task<bool> SyncTwiceAsync(string localFolder, Action<string> workOnTheCopy)
{
    CurlAnswer first = await RunCurlAsync(["-sS", "--webdav-sync", localFolder, collectionUrl]);
    Console.WriteLine($"first sync: exitCode {first.ExitCode}");
    workOnTheCopy(localFolder);
    CurlAnswer second = await RunCurlAsync(["-sS", "--webdav-sync", localFolder, collectionUrl]);
    Console.WriteLine("second sync:");
    await ShowAnswerAsync(second);
    foreach (string localFile in Directory.GetFiles(localFolder).Order(StringComparer.Ordinal))
    {
        Console.WriteLine($"{ForwardSlashes(localFile)}: {File.ReadAllText(localFile).TrimEnd('\n')}");
    }

    return !second.IsError;
}

static void LeaveTheCopyAlone(string localFolder)
{
}

// A different length, and a file the server does not list.
static void ChangeOneFileAndAddAnother(string localFolder)
{
    File.WriteAllText(Path.Combine(localFolder, "notes.txt"), "Buy milk and eggs.\n");
    File.WriteAllText(Path.Combine(localFolder, "extra.txt"), "mine\n");
}

// The right length, but last written before the server's last-modified time.
static void MakeOneFileOlder(string localFolder)
{
    File.SetLastWriteTimeUtc(Path.Combine(localFolder, "notes.txt"), new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
}

// An edit that keeps the length leaves a copy newer than the server's.
static void EditOneFileKeepingItsLength(string localFolder)
{
    File.WriteAllText(Path.Combine(localFolder, "notes.txt"), "Buy eggs.\nCall the plumber.\n");
}

async Task<bool> SyncOutsideTheRootAsync()
{
    CurlAnswer synced = await RunCurlAsync(["-sS", "--webdav-sync", "../outside", collectionUrl]);
    await ShowAnswerAsync(synced);
    Console.WriteLine($"../outside exists: {Directory.Exists(Path.Combine(workingFolder, "..", "outside"))}");
    return !synced.IsError;
}

// transfer sends any method it is given, and hands the answer back as it came.
async Task<bool> SendPropfindWithTransferAsync()
{
    CallToolResult sent = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = collectionUrl,
        ["method"] = "PROPFIND",
        ["headers"] = new JsonArray(new JsonObject { ["name"] = "Depth", ["value"] = "1" }),
    });
    JsonElement answer = ParseToolAnswer(sent);
    string body = answer.GetProperty("body").GetProperty("content").GetString()!;
    int entryCount = Regex.Matches(body, "<D:response>").Count;
    Console.WriteLine($"transfer PROPFIND: statusCode {answer.GetProperty("statusCode")}, tool error: {(sent.IsError == true ? "yes" : "no")}");
    Console.WriteLine($"body: a multistatus document, {entryCount} entries, left for the agent to read");
    return sent.IsError != true;
}

// surl-mcp: an ordinary HTTP server with no login, on a port the system picks.
async Task<bool> ListSurlAsync()
{
    await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = new[] { "--allow-anonymous" },
    });
    string surlUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
    return await ShowAnswerAsync(await RunCurlAsync(["-sS", "--webdav-list", surlUrl]));
}

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}

async Task<CurlAnswer> RunCurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = ParseToolAnswer(result);
    JsonElement failure = answer.GetProperty("failure");
    string failureKind = failure.ValueKind == JsonValueKind.Null ? "null" : failure.GetProperty("kind").GetString()!;
    string failureMessage = failure.ValueKind == JsonValueKind.Null ? "" : failure.GetProperty("text").GetString() ?? "";
    JsonElement exitCode = answer.GetProperty("exitCode");
    return new CurlAnswer(
        ExitCode: exitCode.ValueKind == JsonValueKind.Null ? "null" : exitCode.GetInt32().ToString(),
        StandardOutput: ContentOf(answer.GetProperty("standardOutput")),
        StandardError: ContentOf(answer.GetProperty("standardError")),
        FailureKind: failureKind,
        FailureMessage: failureMessage,
        IsError: result.IsError == true);
}

static Task<bool> ShowAnswerAsync(CurlAnswer answer)
{
    Console.WriteLine($"curl: exitCode {answer.ExitCode}, failure {answer.FailureKind}, tool error: {(answer.IsError ? "yes" : "no")}");
    if (answer.StandardOutput.Length > 0)
    {
        Console.Write($"standardOutput:\n{ForwardSlashes(answer.StandardOutput)}");
    }

    // curl's own message, when it fails, is the last line of standard error; a refusal by
    // curl-mcp itself has no streams, only the failure's message.
    if (answer.IsError)
    {
        string lastErrorLine = answer.StandardError.Length > 0 ? LinesOf(answer.StandardError).Last() : answer.FailureMessage;
        Console.WriteLine($"error: {lastErrorLine}");
    }

    return Task.FromResult(!answer.IsError);
}

static IEnumerable<string> SyncLines(CurlAnswer answer)
{
    return LinesOf(answer.StandardOutput).Where(line => line.StartsWith("downloaded\t"));
}

static IEnumerable<string> LinesOf(string text)
{
    return text.Split('\n').Select(line => line.TrimEnd('\r')).Where(line => line.Length > 0);
}

// curl writes local paths with the platform's separator; the program prints / on every platform.
static string ForwardSlashes(string text)
{
    return text.Replace('\\', '/');
}

static string ContentOf(JsonElement stream)
{
    return stream.ValueKind == JsonValueKind.Null ? "" : stream.GetProperty("content").GetString() ?? "";
}

static JsonElement ParseToolAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

record CurlAnswer(string ExitCode, string StandardOutput, string StandardError, string FailureKind, string FailureMessage, bool IsError);
