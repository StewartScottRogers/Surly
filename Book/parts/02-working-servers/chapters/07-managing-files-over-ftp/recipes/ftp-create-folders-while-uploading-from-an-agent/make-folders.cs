// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent uploads a report into a folder path that does not exist yet on an FTP server it starts with
// surl-mcp, using curl --ftp-create-dirs through curl-mcp, and checks each folder with list_files, over the
// official MCP SDK.
// Run: dotnet run make-folders.cs [-- without|commands|uploads-off|no-login]
//   (no argument) the upload with --ftp-create-dirs, and the store listed level by level
//   without       the same upload without it
//   commands      two uploads into another new folder, and the commands the server received
//   uploads-off   a server started without --allow-uploads, with --ftp-create-dirs
//   no-login      a server started without --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "create";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();

// The report to upload is a local file, which curl -T reads from the folder curl-mcp is confined to.
File.WriteAllText("report.txt", "totals\n");

await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

(string serverId, string baseUrl) = await StartFtpServerAsync();

switch (scenario)
{
    case "create":
        await UploadAndListEachLevelAsync();
        break;
    case "commands":
        await UploadTwiceAndShowCommandsAsync();
        break;
    default:
        await UploadAndListTheRootAsync();
        break;
}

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

// surl-mcp: an FTP server on a free port holding one file in the 2026 folder, answering its server_id and its URL.
async Task<(string ServerId, string BaseUrl)> StartFtpServerAsync()
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
        ["arguments"] = SurlOptionsFor(scenario),
        ["files"] = new Dictionary<string, string> { ["2026/old.txt"] = "already here\n" },
    });
    JsonElement server = started.StructuredContent!.Value;
    string startedServerId = server.GetProperty("server_id").GetString()!;
    string startedBaseUrl = server.GetProperty("bound_urls")[0].GetString()!;
    return (startedServerId, startedBaseUrl);
}

// Each loosening option is surl's own, passed in surl's own words, and each refusal run leaves one out.
static List<string> SurlOptionsFor(string scenario)
{
    var surlOptions = new List<string>();
    bool shouldAllowAnonymous = scenario != "no-login";
    bool shouldAllowUploads = scenario != "uploads-off";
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

async Task UploadAndListEachLevelAsync()
{
    int exitCode = await UploadReportAsync("2026/11/12/report.txt", shouldCreateFolders: true);
    Console.WriteLine($"upload exit: {exitCode}");
    string[] eachLevel = ["/", "/2026", "/2026/11", "/2026/11/12"];
    foreach (string folder in eachLevel)
    {
        await ListFolderAsync(folder);
    }
}

async Task UploadTwiceAndShowCommandsAsync()
{
    await UploadReportAsync("2026/11/13/report.txt", shouldCreateFolders: true);
    await UploadReportAsync("2026/11/13/report.txt", shouldCreateFolders: true);
    List<string> commands = await WaitForFolderAndStoreCommandsAsync(expectedUploads: 2);
    Console.WriteLine($"commands: {string.Join(", ", commands)}");
}

async Task UploadAndListTheRootAsync()
{
    bool shouldCreateFolders = scenario != "without";
    int exitCode = await UploadReportAsync("2026/11/12/report.txt", shouldCreateFolders);
    Console.WriteLine($"{scenario}: upload exit {exitCode}");
    await ListFolderAsync("/");
}

// One curl-mcp call: curl -T report.txt, with --ftp-create-dirs when asked. Returns curl's exit code.
async Task<int> UploadReportAsync(string path, bool shouldCreateFolders)
{
    var curlArguments = new List<string> { "-s", "-T", "report.txt" };
    if (shouldCreateFolders)
    {
        curlArguments.Add("--ftp-create-dirs");
    }

    curlArguments.Add(baseUrl + path);
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    return answer.RootElement.GetProperty("exitCode").GetInt32();
}

// surl-mcp list_files: one folder of the server's store, names in order, a folder's with a slash after it.
async Task ListFolderAsync(string folder)
{
    CallToolResult result = await surl.CallToolAsync("list_files", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = folder,
    });
    JsonElement entries = result.StructuredContent!.Value.GetProperty("entries");
    IEnumerable<string> names = entries
        .EnumerateArray()
        .Select(NameWithFolderSlash);
    Console.WriteLine($"{folder}: {string.Join(" ", names)}");
}

static string NameWithFolderSlash(JsonElement entry)
{
    string name = entry.GetProperty("name").GetString()!;
    bool isFolder = entry.GetProperty("kind").GetString() == "folder";
    return isFolder ? name + "/" : name;
}

// The record can trail curl by a moment, so ask again until it holds a STOR per upload, for up to 10 s.
async Task<List<string>> WaitForFolderAndStoreCommandsAsync(int expectedUploads)
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    List<string> commands = await RecordedFolderAndStoreCommandsAsync();
    while (CountOfStores(commands) < expectedUploads && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        commands = await RecordedFolderAndStoreCommandsAsync();
    }

    return commands;
}

// surl-mcp get_exchanges: the commands that make folders or store files, in order, with the names they carried.
async Task<List<string>> RecordedFolderAndStoreCommandsAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    JsonElement exchanges = result.StructuredContent!.Value.GetProperty("exchanges");
    return exchanges
        .EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(FirstLineOf)
        .Where(line => line.StartsWith("MKD ") || line.StartsWith("STOR "))
        .ToList();
}

static string FirstLineOf(JsonElement chunk) =>
    chunk.GetProperty("data").GetString()!.Split("\r\n")[0];

static int CountOfStores(List<string> commands) =>
    commands.Count(command => command.StartsWith("STOR "));
