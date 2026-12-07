// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent lists a folder of an FTP server it starts with surl-mcp and uploads a file into it with curl-mcp,
// then confirms with list_files and read_file, over the official MCP SDK.
// Run: dotnet run list-and-upload.cs [-- long|subfolder|listings-off|uploads-off|no-login|listings-off-reply|no-login-reply|store-alone]
//   (no argument) list names, upload notes.txt, list again, and read it back from the store
//   long          the long listing, as curl asks for it without -l
//   subfolder     list a subfolder, named with its trailing slash
//   listings-off  a server started without --list-directories
//   uploads-off   a server started without --allow-uploads
//   no-login      a server started without --allow-anonymous
//   listings-off-reply, no-login-reply  the reply surl refuses with, from curl -v
//   store-alone   list_files and read_file on a server started with none of the three options
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "list";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();

// The file to upload is local, and curl -T reads it from the folder curl-mcp is confined to.
File.WriteAllText("notes.txt", "uploaded by curl\n");

await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

(string serverId, string baseUrl) = await StartFtpServerAsync(surl, scenario);

switch (scenario)
{
    case "long":
        await ShowLongListingAsync(curl, baseUrl);
        break;
    case "subfolder":
        await ShowCurlAsync(curl, "list /sub/", "-s", "-l", baseUrl + "sub/");
        break;
    case "list":
        await ListUploadAndConfirmAsync(surl, curl, serverId, baseUrl);
        break;
    case "store-alone":
        await ConfirmFromTheStoreAsync(surl, serverId, "/hello.txt");
        break;
    case "listings-off-reply" or "no-login-reply":
        await ShowRefusingRepliesAsync(curl, "-s", "-v", "-l", baseUrl);
        break;
    default:
        await ListAndUploadAsync(curl, baseUrl);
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

// surl-mcp: an FTP server on a free port, answering its server_id and its URL.
static async Task<(string ServerId, string BaseUrl)> StartFtpServerAsync(McpClient surl, string scenario)
{
    var storedFiles = new Dictionary<string, string>
    {
        ["hello.txt"] = "hello from surl\n",
        ["sub/a.txt"] = "a\n",
        [".hidden"] = "not for you\n",
    };
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
        ["arguments"] = SurlOptionsFor(scenario),
        ["files"] = storedFiles,
    });
    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string baseUrl = server.GetProperty("bound_urls")[0].GetString()!;
    return (serverId, baseUrl);
}

// Each option that loosens something is surl's own, passed in surl's own words, and each refusal run leaves one out.
static List<string> SurlOptionsFor(string scenario)
{
    var surlOptions = new List<string>();
    bool shouldAllowAnonymous = scenario is not ("no-login" or "no-login-reply" or "store-alone");
    bool shouldListDirectories = scenario is not ("listings-off" or "listings-off-reply" or "store-alone");
    bool shouldAllowUploads = scenario is not ("uploads-off" or "store-alone");
    if (shouldAllowAnonymous)
    {
        surlOptions.Add("--allow-anonymous");
    }

    if (shouldListDirectories)
    {
        surlOptions.Add("--list-directories");
    }

    if (shouldAllowUploads)
    {
        surlOptions.Add("--allow-uploads");
    }

    return surlOptions;
}

static async Task ListAndUploadAsync(McpClient curl, string baseUrl)
{
    await ShowCurlAsync(curl, "list /", "-s", "-l", baseUrl);
    await ShowCurlAsync(curl, "upload", "-s", "-T", "notes.txt", baseUrl + "notes.txt");
}

static async Task ListUploadAndConfirmAsync(McpClient surl, McpClient curl, string serverId, string baseUrl)
{
    await ListAndUploadAsync(curl, baseUrl);
    await ShowCurlAsync(curl, "list /", "-s", "-l", baseUrl);
    await ConfirmFromTheStoreAsync(surl, serverId, "/notes.txt");
}

static async Task ConfirmFromTheStoreAsync(McpClient surl, string serverId, string filePath)
{
    await ListFilesAsync(surl, serverId, "/");
    await ReadFileAsync(surl, serverId, filePath);
}

// The long listing: each line's type letter, d for a folder, and the name at its end.
static async Task ShowLongListingAsync(McpClient curl, string baseUrl)
{
    CurlRun run = await RunCurlAsync(curl, "-s", baseUrl);
    foreach (string line in run.Lines)
    {
        char entryType = line[0];
        string entryName = line[(line.LastIndexOf(' ') + 1)..];
        Console.WriteLine($"  {entryType} {entryName}");
    }
}

static async Task ShowCurlAsync(McpClient curl, string label, params string[] curlArguments)
{
    CurlRun run = await RunCurlAsync(curl, curlArguments);
    string toolError = run.IsToolError ? "yes" : "no";
    string output = run.Lines.Length > 0 ? ", " + string.Join(" ", run.Lines) : "";
    Console.WriteLine($"{label}: exit {run.ExitCode}, tool error: {toolError}{output}");
}

// One curl-mcp call: the exit code, whether the tool called it an error, and the output lines.
static async Task<CurlRun> RunCurlAsync(McpClient curl, params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = ParseTextAnswer(result);
    string output = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString() ?? "";
    string[] lines = output
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.TrimEnd('\r'))
        .ToArray();
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    return new CurlRun(exitCode, result.IsError == true, lines);
}

// The refusing reply: the server's 5xx lines in the verbose trace curl writes to standard error.
static async Task ShowRefusingRepliesAsync(McpClient curl, params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = ParseTextAnswer(result);
    string trace = answer.RootElement.GetProperty("standardError").GetProperty("content").GetString() ?? "";
    IEnumerable<string> refusingLines = trace
        .Split('\n')
        .Where(line => line.StartsWith("< 5"));
    foreach (string line in refusingLines)
    {
        Console.WriteLine(line.TrimEnd('\r'));
    }
}

// surl-mcp read_file: one stored file, its size and its text.
static async Task ReadFileAsync(McpClient surl, string serverId, string filePath)
{
    CallToolResult result = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = filePath,
    });
    JsonElement file = result.StructuredContent!.Value;
    string text = file.GetProperty("text").GetString()!;
    Console.Write($"read_file {filePath}: {file.GetProperty("byte_count")} bytes, {text}");
}

// surl-mcp list_files: one folder of the server's store, names in order, a folder's with a slash after it.
static async Task ListFilesAsync(McpClient surl, string serverId, string folder)
{
    CallToolResult result = await surl.CallToolAsync("list_files", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = folder,
    });
    IEnumerable<string> entryNames = result.StructuredContent!.Value
        .GetProperty("entries")
        .EnumerateArray()
        .Select(EntryName);
    Console.WriteLine($"list_files {folder}: {string.Join(" ", entryNames)}");
}

static string EntryName(JsonElement entry)
{
    bool isFolder = entry.GetProperty("kind").GetString() == "folder";
    string name = entry.GetProperty("name").GetString()!;
    return isFolder ? name + "/" : name;
}

static JsonDocument ParseTextAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText);
}

record CurlRun(int ExitCode, bool IsToolError, string[] Lines);
