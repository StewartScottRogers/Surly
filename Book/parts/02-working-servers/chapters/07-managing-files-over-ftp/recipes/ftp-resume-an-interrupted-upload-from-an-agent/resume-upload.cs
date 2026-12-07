// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent finishes a half-uploaded file on an FTP server it starts with surl-mcp: it reads the size of the file
// the server holds, resumes the upload with curl -C - -T through curl-mcp, and compares what the server then
// holds with the local file, over the official MCP SDK.
// Run: dotnet run resume-upload.cs -- MODE
//   resume       a server holding the first 65,536 bytes of 200,000, resumed
//   size         the size the server reports for that partial file, before the resume
//   commands     the SIZE, APPE and STOR the server received for that resume
//   fresh        a server holding nothing
//   complete     a server holding the whole file
//   restart      the upload with no -C, over the partial file
//   offset       -C 100000, so no size is asked for
//   zeros        a partial file of the right length with other bytes in it
//   longer       a server file longer than the local one
//   uploads-off  a server started without --allow-uploads
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args.Length > 0 ? args[0] : "resume";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();

// The local file, 200,000 letters the same on every run, where curl -T reads it from.
string localFile = RandomLetters(200_000, new Random(2026));
File.WriteAllText("update.iso", localFile);

await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

(string serverId, string fileUrl) = await StartFtpServerAsync();

if (mode == "size")
{
    await ShowRemoteSizeAsync();
    return 0;
}

(int exitCode, string bytesSent) = await RunCurlAsync(ResumeArguments());
string heldFile = await ReadHeldFileAsync();
switch (mode)
{
    case "commands" or "offset":
        List<string> commands = await WaitForSizeAndStoreCommandsAsync();
        Console.WriteLine($"{mode}: sent {bytesSent}; {string.Join(", ", commands)}");
        break;
    case "uploads-off":
        Console.WriteLine($"uploads-off: curl exit {exitCode}, server holds {heldFile.Length}");
        break;
    case "longer":
        Console.WriteLine($"longer: sent {bytesSent}, server holds {heldFile.Length}");
        break;
    case "complete":
        Console.WriteLine($"complete: sent {bytesSent}");
        break;
    default:
        bool isSameAsLocal = heldFile == localFile;
        Console.WriteLine($"{mode}: curl exit {exitCode}, sent {bytesSent}, same as local: {isSameAsLocal}");
        break;
}

return 0;

static string RandomLetters(int count, Random random)
{
    char[] letters = Enumerable.Range(0, count)
        .Select(_ => (char)('a' + random.Next(26)))
        .ToArray();
    return new string(letters);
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

// What the interrupted upload left on the server: the first 65,536 letters unless the mode says otherwise.
static string PartialFileFor(string mode, string localFile) => mode switch
{
    "fresh" => "",
    "complete" => localFile,
    "zeros" => new string('0', 65_536),
    "longer" => new string('0', 300_000),
    _ => localFile[..65_536],
};

// surl-mcp: an FTP server on a free port holding that partial file in memory, answering its server_id and
// the URL of the file. --allow-uploads permits APPE as it permits STOR, and --allow-anonymous lets an
// anonymous login in and checks nothing: both for a test on your own machine only. The refusal run leaves
// --allow-uploads out.
async Task<(string ServerId, string FileUrl)> StartFtpServerAsync()
{
    var storedFiles = new Dictionary<string, string>();
    string partialFile = PartialFileFor(mode, localFile);
    if (partialFile.Length > 0)
    {
        storedFiles["update.iso"] = partialFile;
    }

    var surlOptions = new List<string> { "--allow-anonymous" };
    bool shouldAllowUploads = mode != "uploads-off";
    if (shouldAllowUploads)
    {
        surlOptions.Add("--allow-uploads");
    }

    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
        ["arguments"] = surlOptions,
        ["files"] = storedFiles,
    });
    JsonElement server = started.StructuredContent!.Value;
    string startedServerId = server.GetProperty("server_id").GetString()!;
    string baseUrl = server.GetProperty("bound_urls")[0].GetString()!;
    return (startedServerId, baseUrl + "update.iso");
}

// curl -I asks for the size and the date and prints them as headers.
async Task ShowRemoteSizeAsync()
{
    (_, string headers) = await RunCurlAsync("-s", "-I", fileUrl);
    string contentLengthLine = headers
        .Split("\r\n")
        .Single(line => line.StartsWith("Content-Length:"));
    string size = contentLengthLine["Content-Length:".Length..].Trim();
    Console.WriteLine($"size: {size}");
}

// The resume: curl -C - makes curl ask for the size itself; -C 100000 gives the offset; no -C sends it all.
string[] ResumeArguments()
{
    var resumeArguments = new List<string> { "-s", "-w", "%{size_upload}" };
    string? offset = mode switch
    {
        "restart" => null,
        "offset" => "100000",
        _ => "-",
    };
    if (offset is not null)
    {
        resumeArguments.AddRange(["-C", offset]);
    }

    resumeArguments.AddRange(["-T", "update.iso", fileUrl]);
    return resumeArguments.ToArray();
}

// One curl-mcp call: the answer is JSON text with the exit code and what curl printed.
async Task<(int ExitCode, string Output)> RunCurlAsync(params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    string standardOutput = answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;
    return (exitCode, standardOutput);
}

// surl-mcp read_file: what the server holds now.
async Task<string> ReadHeldFileAsync()
{
    CallToolResult result = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/update.iso",
    });
    return result.StructuredContent!.Value.GetProperty("text").GetString()!;
}

// The record can trail curl by a moment, so ask again until it holds the upload's APPE or STOR, for up to 10 s.
async Task<List<string>> WaitForSizeAndStoreCommandsAsync()
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    List<string> commands = await RecordedSizeAndStoreCommandsAsync();
    while (!commands.Any(IsUploadCommand) && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        commands = await RecordedSizeAndStoreCommandsAsync();
    }

    return commands;
}

// surl-mcp get_exchanges: the commands that ask for a size or store bytes, in order, with the names they carried.
async Task<List<string>> RecordedSizeAndStoreCommandsAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    JsonElement exchanges = result.StructuredContent!.Value.GetProperty("exchanges");
    return exchanges
        .EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(FirstLineOf)
        .Where(line => line.StartsWith("SIZE ") || line.StartsWith("REST ") || IsUploadCommand(line))
        .ToList();
}

static string FirstLineOf(JsonElement chunk) =>
    chunk.GetProperty("data").GetString()!.Split("\r\n")[0];

static bool IsUploadCommand(string line) =>
    line.StartsWith("APPE ") || line.StartsWith("STOR ");
