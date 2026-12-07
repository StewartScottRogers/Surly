// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent makes and removes folders on an FTP server it starts with surl-mcp, sending MKD and RMD as quote
// commands through curl-mcp, and reads the server's answers with get_exchanges and its store with list_files,
// over the official MCP SDK.
// Run: dotnet run folders.cs -- SCENARIO
//   make            MKD reports
//   inside          MKD reports/2026, with reports there
//   exists          MKD reports, with reports there
//   missing-parent  MKD nowhere/new
//   remove          RMD archive, with archive there and empty
//   not-empty       RMD reports, with a file in it
//   clear           RMD reports, refused; the file listed and deleted; RMD reports again
//   missing         RMD of a name that is a file
//   uploads-off     MKD on a server started without --allow-uploads
//   uploads-off-rmd RMD on that server, of a folder with a file in it
//   no-login        MKD on a server started without --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "make";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();

await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

(string serverId, string baseUrl) = await StartFtpServerAsync();

// The folders that are there at the start are made with MKD, as any client would, before the one that is tried.
string[] foldersMadeFirst = FoldersMadeFirstFor(scenario);
if (foldersMadeFirst.Length > 0)
{
    await SendQuotesAsync(foldersMadeFirst);
}

if (scenario == "clear")
{
    await EmptyAndRemoveReportsAsync();
    return 0;
}

string[] commandsTried = CommandsTriedFor(scenario);
(int exitCode, string replies) = await TryQuotesAsync(commandsTried);
string store = await DescribeStoreAsync("/");
Console.WriteLine($"{scenario}: exit {exitCode}; {replies}; store: {store}");
return 0;

static async Task<McpClient> StartHostAsync(string command, string rootVariable, string rootFolder)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

// surl-mcp: an FTP server on a free port, answering its server_id and its URL.
async Task<(string ServerId, string BaseUrl)> StartFtpServerAsync()
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
        ["arguments"] = SurlOptionsFor(scenario),
        ["files"] = StoredFilesFor(scenario),
    });
    JsonElement server = started.StructuredContent!.Value;
    string startedServerId = server.GetProperty("server_id").GetString()!;
    string startedBaseUrl = server.GetProperty("bound_urls")[0].GetString()!;
    return (startedServerId, startedBaseUrl);
}

// Each option is surl's own, in surl's own words, and each refusal run leaves one out.
// --list-directories lets the FTP server list folders, which curl's quote rides on.
static List<string> SurlOptionsFor(string scenario)
{
    var surlOptions = new List<string> { "--list-directories" };
    bool shouldAllowAnonymous = scenario != "no-login";
    bool shouldAllowUploads = !scenario.StartsWith("uploads-off");
    if (shouldAllowAnonymous)
    {
        surlOptions.Add("--allow-anonymous");
    }

    if (shouldAllowUploads)
    {
        surlOptions.Add("--allow-uploads");
    }

    return surlOptions;
}

static Dictionary<string, string> StoredFilesFor(string scenario)
{
    var storedFiles = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" };
    bool shouldSeedANote = scenario is "not-empty" or "clear" or "uploads-off-rmd";
    if (shouldSeedANote)
    {
        storedFiles["reports/note.txt"] = "a note\n";
    }

    return storedFiles;
}

static string[] FoldersMadeFirstFor(string scenario) => scenario switch
{
    "inside" or "exists" => ["MKD reports"],
    "remove" => ["MKD archive"],
    _ => [],
};

static string[] CommandsTriedFor(string scenario) => scenario switch
{
    "make" or "uploads-off" or "no-login" or "exists" => ["MKD reports"],
    "inside" => ["MKD reports/2026"],
    "missing-parent" => ["MKD nowhere/new"],
    "remove" => ["RMD archive"],
    "not-empty" or "uploads-off-rmd" => ["RMD reports"],
    "missing" => ["RMD hello.txt"],
    _ => throw new ArgumentException($"unknown scenario {scenario}"),
};

// What an agent does with the refusal: read why, list the folder, delete what is in it, try again.
async Task EmptyAndRemoveReportsAsync()
{
    (int firstExitCode, string firstReplies) = await TryQuotesAsync(["RMD reports"]);
    Console.WriteLine($"first RMD: exit {firstExitCode}; {firstReplies}");
    foreach (string fileName in await FileNamesInAsync("/reports"))
    {
        await SendQuotesAsync([$"DELE reports/{fileName}"]);
        Console.WriteLine($"deleted: {fileName}");
    }

    (int secondExitCode, string secondReplies) = await TryQuotesAsync(["RMD reports"]);
    Console.WriteLine($"second RMD: exit {secondExitCode}; {secondReplies}");
    Console.WriteLine($"store: {await DescribeStoreAsync("/")}");
}

// One curl-mcp call: curl -Q for each command, on the root listing, thrown away. -s keeps the progress meter out
// of the answer. The answer is JSON text with the exit code; a refused quote is exit 21, a refused login 67.
async Task<int> SendQuotesAsync(string[] commands)
{
    var curlArguments = new List<string> { "-s", "-o", "listing.txt" };
    foreach (string command in commands)
    {
        curlArguments.AddRange(["-Q", command]);
    }

    curlArguments.Add(baseUrl);
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    return answer.RootElement.GetProperty("exitCode").GetInt32();
}

// The commands, and the server's answer to them, read from the exchange they made.
async Task<(int ExitCode, string Replies)> TryQuotesAsync(string[] commands)
{
    int exchangeOfTheTry = await CountExchangesAsync();
    int exitCode = await SendQuotesAsync(commands);
    string replies = await WaitForFolderRepliesAsync(exchangeOfTheTry);
    return (exitCode, replies);
}

async Task<int> CountExchangesAsync()
{
    JsonElement exchanges = await ReadExchangesAsync();
    return exchanges.GetArrayLength();
}

// surl-mcp get_exchanges: every exchange the server has recorded.
async Task<JsonElement> ReadExchangesAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    return result.StructuredContent!.Value.GetProperty("exchanges").Clone();
}

// The record can trail curl by a moment, so ask again until the exchange holds a reply, for up to 10 s.
async Task<string> WaitForFolderRepliesAsync(int exchangeIndex)
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    string replies = await FolderRepliesInAsync(exchangeIndex);
    while (replies.Length == 0 && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        replies = await FolderRepliesInAsync(exchangeIndex);
    }

    return replies;
}

// The server's replies that answer MKD, RMD or the login, from what it sent in one exchange.
async Task<string> FolderRepliesInAsync(int exchangeIndex)
{
    JsonElement exchanges = await ReadExchangesAsync();
    bool isExchangeRecordedYet = exchanges.GetArrayLength() > exchangeIndex;
    if (!isExchangeRecordedYet)
    {
        return "";
    }

    IEnumerable<string> folderReplies = exchanges[exchangeIndex]
        .GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "sent")
        .SelectMany(chunk => chunk.GetProperty("data").GetString()!.Split("\r\n"))
        .Where(IsFolderReply);
    return string.Join(" | ", folderReplies);
}

// A 257 created, 250 Directory, 530 or 550 line.
static bool IsFolderReply(string line) =>
    Regex.IsMatch(line, "^(257 \".+\" created|250 Directory|530|550)");

// surl-mcp list_files: one folder of the server's store, one level.
async Task<List<JsonElement>> ListEntriesAsync(string folder)
{
    CallToolResult result = await surl.CallToolAsync("list_files", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = folder,
    });
    return result.StructuredContent!.Value
        .GetProperty("entries")
        .EnumerateArray()
        .ToList();
}

async Task<List<string>> FileNamesInAsync(string folder)
{
    List<JsonElement> entries = await ListEntriesAsync(folder);
    return entries
        .Where(entry => entry.GetProperty("kind").GetString() == "file")
        .Select(NameWithFolderSlash)
        .ToList();
}

// Every folder and file of the store below a path, folders with a slash after them.
async Task<string> DescribeStoreAsync(string folder)
{
    List<JsonElement> entries = await ListEntriesAsync(folder);
    IEnumerable<string> namesInOrder = entries
        .Select(NameWithFolderSlash)
        .Order(StringComparer.Ordinal);
    var descriptions = new List<string>();
    foreach (string name in namesInOrder)
    {
        bool isFolder = name.EndsWith('/');
        string path = folder.TrimEnd('/') + "/" + name.TrimEnd('/');
        string relativePath = path[1..];
        descriptions.Add(isFolder ? relativePath + "/" : relativePath);
        if (isFolder)
        {
            string folderContents = await DescribeStoreAsync(path);
            AddUnlessEmpty(descriptions, folderContents);
        }
    }

    return string.Join(" ", descriptions);
}

static bool IsFolder(JsonElement entry) =>
    entry.GetProperty("kind").GetString() == "folder";

static string NameWithFolderSlash(JsonElement entry)
{
    string name = entry.GetProperty("name").GetString()!;
    return IsFolder(entry) ? name + "/" : name;
}

static void AddUnlessEmpty(List<string> descriptions, string description)
{
    if (description.Length == 0)
    {
        return;
    }

    descriptions.Add(description);
}
