// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent downloads an FTP folder with curl-mcp: list it, tell files from subfolders, fetch each file
// into its root and compare it with what surl-mcp holds, over the official MCP SDK.
// Run: dotnet run fetch-folder.cs [-- sub|refused|folder|vanished|hidden]
//   (no argument) the folder /pub/, three files, a subfolder and a dot file
//   sub           the subfolder, fetched by the same routine
//   refused       the same server started without --list-directories
//   folder        a subfolder asked for as if it were a file
//   vanished      a name that is not on the server
//   hidden        the dot file, asked for by name
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "pub";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

bool shouldListDirectories = scenario != "refused";
(string serverId, string serverUrl) = await StartFtpServerAsync(surl, shouldListDirectories);

switch (scenario)
{
    case "pub":
        return await DownloadFolderAsync("pub");
    case "sub":
        return await DownloadFolderAsync("pub/archive");
    case "refused":
        (int listingExitCode, _) = await RunCurlAsync("-s", "-l", $"{serverUrl}pub/");
        Console.WriteLine($"listing: exit {listingExitCode}");
        return 0;
    default:
        string path = PathAskedForAsAFile(scenario);
        (int fetchExitCode, _) = await RunCurlAsync("-s", $"{serverUrl}{path}");
        Console.WriteLine($"{Path.GetFileName(path)}: exit {fetchExitCode}");
        return 0;
}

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

// surl-mcp: an anonymous FTP server that lists folders (unless this run leaves that out), holding a
// folder of three files, a subfolder and a dot file.
static async Task<(string ServerId, string ServerUrl)> StartFtpServerAsync(McpClient surl, bool shouldListDirectories)
{
    var surlArguments = new List<string> { "--allow-anonymous" };
    if (shouldListDirectories)
    {
        surlArguments.Add("--list-directories");
    }

    var textByPath = new Dictionary<string, string>
    {
        ["pub/a.txt"] = "alpha\n",
        ["pub/b.txt"] = "bravo\n",
        ["pub/c.txt"] = "charlie\n",
        ["pub/.hidden"] = "not served\n",
        ["pub/archive/old.txt"] = "from last year\n",
    };
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
        ["arguments"] = surlArguments,
        ["files"] = textByPath,
    });

    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;
    return (serverId, serverUrl);
}

static string PathAskedForAsAFile(string scenario) => scenario switch
{
    "folder" => "pub/archive",
    "hidden" => "pub/.hidden",
    _ => "pub/gone.txt",
};

// One curl-mcp call: the exit code and what curl wrote to standard output. curl-mcp answers in text, as JSON.
async Task<(int ExitCode, string StandardOutput)> RunCurlAsync(params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;

    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    return (exitCode, standardOutput.Replace("\r", ""));
}

// List the folder twice, for the names and for the types, skip the subfolders, fetch each file into
// the root, and compare it with what surl-mcp holds.
async Task<int> DownloadFolderAsync(string folder)
{
    string[] names = await ListNamesAsync(folder);
    string[] subfolders = await ListSubfoldersAsync(folder);
    Console.WriteLine($"listing: {string.Join(" ", names)}");
    Console.WriteLine($"folders: {string.Join(" ", subfolders)}");

    bool areAllIdentical = true;
    foreach (string name in names)
    {
        if (subfolders.Contains(name))
        {
            Console.WriteLine($"skip {name}/");
            continue;
        }

        areAllIdentical &= await DownloadAndCompareAsync(folder, name);
    }

    IEnumerable<string?> savedNames = Directory.GetFiles($"out/{folder}")
        .Select(Path.GetFileName)
        .Order();
    Console.WriteLine($"in out/{folder}: {string.Join(" ", savedNames)}");
    return areAllIdentical ? 0 : 1;
}

// -l: names only, in order.
async Task<string[]> ListNamesAsync(string folder)
{
    (_, string listing) = await RunCurlAsync("-s", "-l", $"{serverUrl}{folder}/");
    return listing.Split('\n', StringSplitOptions.RemoveEmptyEntries);
}

// Without -l: the long listing, where a folder's line starts with d and ends with its name.
async Task<string[]> ListSubfoldersAsync(string folder)
{
    (_, string listing) = await RunCurlAsync("-s", $"{serverUrl}{folder}/");
    return listing
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Where(line => line.StartsWith('d'))
        .Select(line => line[(line.LastIndexOf(' ') + 1)..])
        .ToArray();
}

async Task<bool> DownloadAndCompareAsync(string folder, string name)
{
    string localPath = $"out/{folder}/{name}";
    (int exitCode, _) = await RunCurlAsync("-s", "--create-dirs", "-o", localPath, $"{serverUrl}{folder}/{name}");

    string servedText = await ReadServedFileAsync($"/{folder}/{name}");
    string localText = File.ReadAllText(localPath);
    bool isIdentical = localText == servedText;

    string verdict = isIdentical ? "identical to the server's" : "DIFFERENT from the server's";
    Console.WriteLine($"get {name}: exit {exitCode}, {verdict}");
    return isIdentical;
}

async Task<string> ReadServedFileAsync(string path)
{
    CallToolResult held = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = path,
    });
    return held.StructuredContent!.Value.GetProperty("text").GetString()!;
}
