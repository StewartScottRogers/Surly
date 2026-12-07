// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent appends lines to a file on an FTP server it starts with surl-mcp, using curl --append through
// curl-mcp, and reads the whole file back with read_file, over the official MCP SDK.
// Run: dotnet run append-log.cs [-- replace|edges|uploads-off|too-big|no-login]
//   (no argument) two appends, the file after each, and the commands the server received
//   replace       the same upload without --append, which replaces the file
//   edges         an append to a file that is not there, and to one with no final newline
//   uploads-off   a server started without --allow-uploads
//   too-big       a server started with --max-filesize 15
//   no-login      a server started without --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "append";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();

// The line to send is a local file, which curl -T uploads from the folder curl-mcp is confined to.
File.WriteAllText("line.txt", "second line\n");

await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

(string serverId, string baseUrl) = await StartFtpServerAsync();

switch (scenario)
{
    case "append":
        await AppendTwiceAsync();
        break;
    case "replace":
        await ReplaceAFileAsync();
        break;
    case "edges":
        await AppendAtTheEdgesAsync();
        break;
    default:
        await ShowRefusedAppendAsync();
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

// surl-mcp: an FTP server on a free port with three files in memory, answering its server_id and its URL.
async Task<(string ServerId, string BaseUrl)> StartFtpServerAsync()
{
    var storedFiles = new Dictionary<string, string>
    {
        ["log.txt"] = "first line\n",
        ["replace.txt"] = "old contents\n",
        ["no-newline.txt"] = "no newline",
    };
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
        ["arguments"] = SurlOptionsFor(scenario),
        ["files"] = storedFiles,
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
    bool shouldLimitFileSize = scenario == "too-big";
    if (shouldAllowAnonymous)
    {
        surlOptions.Add("--allow-anonymous");
    }

    if (shouldAllowUploads)
    {
        surlOptions.Add("--allow-uploads");
    }

    if (shouldLimitFileSize)
    {
        surlOptions.AddRange(["--max-filesize", "15"]);
    }

    return surlOptions;
}

async Task AppendTwiceAsync()
{
    await UploadLineAsync("log.txt", shouldAppend: true);
    await ShowStoredFileAsync("log.txt");
    await UploadLineAsync("log.txt", shouldAppend: true);
    await ShowStoredFileAsync("log.txt");
    await ShowUploadCommandsAsync(expectedUploads: 2);
}

async Task ReplaceAFileAsync()
{
    await UploadLineAsync("replace.txt", shouldAppend: false);
    await ShowStoredFileAsync("replace.txt");
    await ShowUploadCommandsAsync(expectedUploads: 1);
}

async Task AppendAtTheEdgesAsync()
{
    await UploadLineAsync("fresh.txt", shouldAppend: true);
    await ShowStoredFileAsync("fresh.txt");
    await UploadLineAsync("no-newline.txt", shouldAppend: true);
    await ShowStoredFileAsync("no-newline.txt");
}

async Task ShowRefusedAppendAsync()
{
    int exitCode = await UploadLineAsync("log.txt", shouldAppend: true);
    Console.WriteLine($"{scenario}: curl exit {exitCode}");
    await ShowStoredFileAsync("log.txt");
}

// One curl-mcp call: curl -T line.txt, with --append when asked. Returns curl's exit code.
async Task<int> UploadLineAsync(string fileName, bool shouldAppend)
{
    var curlArguments = new List<string> { "-s", "-T", "line.txt" };
    if (shouldAppend)
    {
        curlArguments.Add("--append");
    }

    curlArguments.Add(baseUrl + fileName);
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    return answer.RootElement.GetProperty("exitCode").GetInt32();
}

// surl-mcp read_file: the file as the server holds it, with its line ends written out as \n.
async Task ShowStoredFileAsync(string fileName)
{
    CallToolResult result = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/" + fileName,
    });
    string text = result.StructuredContent!.Value.GetProperty("text").GetString()!;
    string textWithLineEndsShown = text.Replace("\n", "\\n");
    Console.WriteLine($"{fileName}: {textWithLineEndsShown}");
}

async Task ShowUploadCommandsAsync(int expectedUploads)
{
    List<string> uploadCommands = await WaitForUploadCommandsAsync(expectedUploads);
    Console.WriteLine($"commands: {string.Join(", ", uploadCommands)}");
}

// The record can trail curl by a moment, so ask again until it holds one command per upload, for up to 10 s.
async Task<List<string>> WaitForUploadCommandsAsync(int expectedUploads)
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    List<string> uploadCommands = await RecordedUploadCommandsAsync();
    while (uploadCommands.Count < expectedUploads && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        uploadCommands = await RecordedUploadCommandsAsync();
    }

    return uploadCommands;
}

// surl-mcp get_exchanges: the upload commands the server received, in order, with the names they carried.
async Task<List<string>> RecordedUploadCommandsAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    JsonElement exchanges = result.StructuredContent!.Value.GetProperty("exchanges");
    return exchanges
        .EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(FirstLineOf)
        .Where(IsUploadCommand)
        .ToList();
}

static string FirstLineOf(JsonElement chunk) =>
    chunk.GetProperty("data").GetString()!.Split("\r\n")[0];

static bool IsUploadCommand(string line) =>
    line.StartsWith("APPE ") || line.StartsWith("STOR ");
