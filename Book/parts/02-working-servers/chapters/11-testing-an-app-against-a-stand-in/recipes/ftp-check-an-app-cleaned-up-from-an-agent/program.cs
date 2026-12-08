// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs an app that writes temporary files over FTP against a surl-mcp server, using curl-mcp's curl tool
// as the app, and names each temporary file left behind with surl-mcp's list_files. Run: dotnet run program.cs -- <case>
//   clean            the app deletes both temporary files, the check passes
//   kept             what the folder holds after a clean run
//   leaky-app        the app deletes only the first, and still finishes
//   leftover         the same app, then the check: it fails and names the file
//   delete-missing   a cleanup of a file the server does not have
//   client-listing   a server that does not allow listing: curl's listing
//   server-listing   the same server: list_files
//   uploads-off      a server that takes no uploads: the app
//   nothing-written  the same server: the check
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];
bool shouldRefuseUploads = scenario is "uploads-off" or "nothing-written";
bool canClientsListFolders = scenario is not ("client-listing" or "server-listing");

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. scratch.txt is what the app uploads.
string workingFolder = Directory.GetCurrentDirectory();
File.WriteAllText("scratch.txt", "scratch\n");
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: the stand-in, with no login, and a folder work/ holding one file the app must not remove. A client can list
// a folder only with --list-directories; list_files, the agent's own view of the store, needs no option.
var serverArguments = new List<string> { "--allow-anonymous" };
if (!shouldRefuseUploads)
{
    serverArguments.Add("--allow-uploads");
}

if (canClientsListFolders)
{
    serverArguments.Add("--list-directories");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
    ["arguments"] = serverArguments,
    ["files"] = new Dictionary<string, string> { ["work/keep.txt"] = "kept\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string boundUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string workFolderUrl = boundUrl + "work/";

switch (scenario)
{
    case "clean":
        await UploadAsync();
        await CleanupAsync("a.tmp", "b.tmp");
        await CheckAsync();
        break;
    case "kept":
        await UploadAsync();
        await CleanupAsync("a.tmp", "b.tmp");
        Console.WriteLine($"folder holds: {string.Join(" ", await NamesInWorkFolderAsync())}");
        break;
    case "leaky-app":
        await UploadAsync();
        await CleanupAsync("a.tmp");
        break;
    case "leftover":
        await UploadAsync();
        await CleanupAsync("a.tmp");
        await CheckAsync();
        break;
    case "delete-missing":
        await CleanupAsync("gone.tmp");
        break;
    case "client-listing":
        await RunCurlAsync("client listing", ["-l", workFolderUrl]);
        break;
    case "server-listing":
        Console.WriteLine($"list_files /work: {string.Join(" ", await NamesInWorkFolderAsync())}");
        break;
    case "uploads-off":
        await UploadAsync();
        break;
    default:
        await CheckAsync();
        break;
}

return 0;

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

// The app: two uploads in one curl command, as it does while it works.
Task UploadAsync()
{
    string[] uploadArguments =
    [
        "-T", "scratch.txt", workFolderUrl + "a.tmp",
        "-T", "scratch.txt", workFolderUrl + "b.tmp",
    ];
    return RunCurlAsync("app upload", uploadArguments);
}

// The app: -Q with a leading dash sends each command after the transfer, which is a listing of the folder, since a
// command needs a transfer to ride on.
Task CleanupAsync(params string[] fileNames)
{
    IEnumerable<string> deleteArguments = fileNames.SelectMany(fileName => new[] { "-Q", $"-DELE {fileName}" });
    return RunCurlAsync("app cleanup", ["-l", .. deleteArguments, workFolderUrl]);
}

// The check: the names in the store, as list_files answers them, with no client and no listing option.
async Task CheckAsync()
{
    string[] fileNames = await NamesInWorkFolderAsync();
    string[] leftoverFileNames = fileNames
        .Where(fileName => fileName.EndsWith(".tmp"))
        .ToArray();

    if (leftoverFileNames.Length > 0)
    {
        Console.WriteLine($"leftover: {string.Join(" ", leftoverFileNames)}");
        return;
    }

    Console.WriteLine("clean");
}

async Task<string[]> NamesInWorkFolderAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_files", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/work",
    });
    return listed.StructuredContent!.Value
        .GetProperty("entries")
        .EnumerateArray()
        .Select(entry => entry.GetProperty("name").GetString()!)
        .Order(StringComparer.Ordinal)
        .ToArray();
}

// The curl tool runs curl's own arguments, one list item each, with no shell; -sS hides the progress meter and keeps
// the error text. A refusal is an answer with a non-zero exitCode, not a failure of the call.
async Task RunCurlAsync(string description, string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-sS" }.Concat(curlArguments).ToArray(),
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    JsonElement exitCode = answer.GetProperty("exitCode");
    string errorText = ErrorTextOf(answer);

    if (errorText == "")
    {
        Console.WriteLine($"{description}: exit {exitCode}");
        return;
    }

    Console.WriteLine($"{description}: exit {exitCode} {errorText}");
}

string ErrorTextOf(JsonElement answer)
{
    JsonElement standardError = answer.GetProperty("standardError");
    if (standardError.ValueKind == JsonValueKind.Null)
    {
        return "";
    }

    return standardError.GetProperty("content").GetString()!.Trim();
}
