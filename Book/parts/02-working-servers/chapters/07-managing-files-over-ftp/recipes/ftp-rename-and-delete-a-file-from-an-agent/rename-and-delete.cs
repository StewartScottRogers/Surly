// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent renames and deletes files on an FTP server it starts with surl-mcp, sending RNFR, RNTO and DELE
// with curl -Q through curl-mcp, and confirms the result with list_files, over the official MCP SDK.
// Run: dotnet run rename-and-delete.cs [-- delete|taken|missing|uploads-off|no-login]
//   (no argument) rename draft.txt to final.txt, the replies, the folder listing and the store
//   delete        a delete sent before the listing, and a delete sent after it
//   taken         a rename onto a name that is taken
//   missing       a rename of, and a delete of, a file that is not there, and a rename with no source
//   uploads-off   a server started without --allow-uploads
//   no-login      a server started without --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "rename";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();

await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

(string serverId, string baseUrl) = await StartFtpServerAsync();

switch (scenario)
{
    case "rename":
        await RenameDraftAndShowRepliesAsync();
        break;
    case "delete":
        await DeleteBeforeAndAfterTheListingAsync();
        break;
    case "taken":
        await RenameOntoATakenNameAsync();
        break;
    case "missing":
        await TryCommandsOnMissingFilesAsync();
        break;
    default:
        await ShowRefusedRenameAsync();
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

// surl-mcp: an FTP server on a free port holding four files in memory, answering its server_id and its URL.
async Task<(string ServerId, string BaseUrl)> StartFtpServerAsync()
{
    var storedFiles = new Dictionary<string, string>
    {
        ["draft.txt"] = "draft.txt\n",
        ["scratch.txt"] = "scratch.txt\n",
        ["keep.txt"] = "keep me\n",
        ["taken.txt"] = "taken.txt\n",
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

// Each option is surl's own, passed in surl's own words, and each refusal run leaves one out.
// --list-directories lets the listing through.
static List<string> SurlOptionsFor(string scenario)
{
    var surlOptions = new List<string> { "--list-directories" };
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

async Task RenameDraftAndShowRepliesAsync()
{
    JsonElement answer = await RunCurlAsync(["-s", "-v", "-l", "-Q", "RNFR draft.txt", "-Q", "RNTO final.txt", baseUrl]);
    Console.WriteLine($"listing: {StandardOutputOnOneLine(answer)}");
    Console.WriteLine($"replies: {string.Join(", ", RenameReplies(answer))}");
    await ShowStoreAsync();
}

async Task DeleteBeforeAndAfterTheListingAsync()
{
    // A command without a leading dash is sent before the transfer, one with a dash after it.
    JsonElement deletedBefore = await RunCurlAsync(["-s", "-l", "-Q", "DELE scratch.txt", baseUrl]);
    Console.WriteLine($"listing: {StandardOutputOnOneLine(deletedBefore)}");
    JsonElement deletedAfter = await RunCurlAsync(["-s", "-l", "-Q", "-DELE draft.txt", baseUrl]);
    Console.WriteLine($"listing: {StandardOutputOnOneLine(deletedAfter)}");
    await ShowStoreAsync();
}

async Task RenameOntoATakenNameAsync()
{
    await RunCurlAsync(QuoteArguments(["RNFR keep.txt", "RNTO taken.txt"]));
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/taken.txt",
    });
    string text = read.StructuredContent!.Value.GetProperty("text").GetString()!;
    string textWithLineEndsShown = text.Replace("\n", "\\n");
    Console.WriteLine($"taken.txt: {textWithLineEndsShown}");
    await ShowStoreAsync();
}

async Task TryCommandsOnMissingFilesAsync()
{
    string[][] commandsForMissingFiles =
    [
        ["RNFR nothere.txt", "RNTO y.txt"],
        ["DELE nothere.txt"],
        ["RNTO z.txt"],
    ];
    foreach (string[] commands in commandsForMissingFiles)
    {
        JsonElement answer = await RunCurlAsync(QuoteArguments(commands));
        Console.WriteLine($"{commands[0]}: curl exit {ExitCodeOf(answer)}");
    }
}

async Task ShowRefusedRenameAsync()
{
    JsonElement answer = await RunCurlAsync(QuoteArguments(["RNFR draft.txt", "RNTO final.txt"]));
    Console.WriteLine($"{scenario}: curl exit {ExitCodeOf(answer)}");
    await ShowStoreAsync();
}

// curl -Q for each command, on the root listing, saved to a file nobody reads.
string[] QuoteArguments(string[] commands)
{
    var curlArguments = new List<string> { "-s", "-o", "listing.txt" };
    foreach (string command in commands)
    {
        curlArguments.AddRange(["-Q", command]);
    }

    curlArguments.Add(baseUrl);
    return curlArguments.ToArray();
}

// One curl-mcp call: curl with these arguments. The answer is JSON text.
async Task<JsonElement> RunCurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

static int ExitCodeOf(JsonElement answer) =>
    answer.GetProperty("exitCode").GetInt32();

// What curl printed on standard output, its lines joined on one line.
static string StandardOutputOnOneLine(JsonElement answer)
{
    string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    IEnumerable<string> lines = standardOutput
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.TrimEnd('\r'));
    return string.Join(" ", lines);
}

// The replies curl -v shows on standard error to the two commands: 350 to RNFR and 250 to RNTO.
static IEnumerable<string> RenameReplies(JsonElement answer)
{
    string standardError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
    return standardError
        .Split('\n')
        .Select(line => line.TrimEnd('\r'))
        .Where(line => line.StartsWith("< 350 ") || line.StartsWith("< 250 "))
        .Select(line => line["< ".Length..]);
}

// surl-mcp list_files: the store as the server holds it, names in order.
async Task ShowStoreAsync()
{
    CallToolResult result = await surl.CallToolAsync("list_files", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/",
    });
    IEnumerable<string?> names = result.StructuredContent!.Value
        .GetProperty("entries")
        .EnumerateArray()
        .Select(entry => entry.GetProperty("name").GetString());
    Console.WriteLine($"store: {string.Join(" ", names)}");
}
