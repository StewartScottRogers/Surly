// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs an app that uploads a nightly export over FTP against a surl-mcp server, using curl-mcp's curl tool
// as the app, and compares what arrived with the expected file through surl-mcp's read_file.
// Run: dotnet run program.cs -- <case>
//   matches        the app uploads the right export, the check passes
//   over-http      the same file, fetched over HTTP from the same server
//   broken-app     the app uploads the export without its last row, and still finishes
//   mismatch       the same app, then the check: it fails
//   missing        the check of a file the app never uploaded
//   uploads-off    a server that takes no uploads: the app
//   login-needed   a server with no anonymous login: the app
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string ExpectedExport = "id,region,total\n1,north,42\n2,south,17\n";
const string ExportWithoutLastRow = "id,region,total\n1,north,42\n";

string scenario = args[0];

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. The app writes nightly.csv here.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: the stand-in, one in-memory store written over FTP and served over HTTP, each on a free port of its own.
var serverArguments = new List<string>();
if (scenario != "login-needed")
{
    serverArguments.Add("--allow-anonymous");
}

if (scenario != "uploads-off")
{
    serverArguments.Add("--allow-uploads");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ftp://127.0.0.1:0", "http://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string serverId = startedServer.GetProperty("server_id").GetString()!;
string ftpUrl = boundUrls[0].GetString()!;
string httpUrl = boundUrls[1].GetString()!;

switch (scenario)
{
    case "matches":
        await ExportAsync(shouldLeaveOutLastRow: false);
        await CheckAsync("/exports/nightly.csv");
        break;
    case "over-http":
        await ExportAsync(shouldLeaveOutLastRow: false);
        CurlAnswer fetched = await RunCurlAsync(["-s", httpUrl + "exports/nightly.csv"]);
        Console.Write(fetched.StandardOutput);
        break;
    case "broken-app":
        await ExportAsync(shouldLeaveOutLastRow: true);
        break;
    case "mismatch":
        await ExportAsync(shouldLeaveOutLastRow: true);
        await CheckAsync("/exports/nightly.csv");
        break;
    case "missing":
        await ExportAsync(shouldLeaveOutLastRow: false);
        await CheckAsync("/exports/nightly-2.csv");
        break;
    default:
        await ExportAsync(shouldLeaveOutLastRow: false);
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

// The app: writes tonight's export and uploads it with -T, making the exports folder if need be with
// --ftp-create-dirs. Told to leave out the last row, it does, as a bug would.
async Task ExportAsync(bool shouldLeaveOutLastRow)
{
    string export = shouldLeaveOutLastRow ? ExportWithoutLastRow : ExpectedExport;
    File.WriteAllText("nightly.csv", export);

    CurlAnswer upload = await RunCurlAsync(["-sS", "--ftp-create-dirs", "-T", "nightly.csv", ftpUrl + "exports/nightly.csv"]);
    if (upload.StandardError == "")
    {
        Console.WriteLine($"app: exit {upload.ExitCode}");
        return;
    }

    Console.WriteLine($"app: exit {upload.ExitCode} {upload.StandardError}");
}

// The check: read_file reads the file from the server's store, with no client and no login.
async Task CheckAsync(string path)
{
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = path,
    });
    if (read.IsError == true)
    {
        string toolError = read.Content.OfType<TextContentBlock>().Single().Text;
        Console.WriteLine($"read_file: {toolError}");
        return;
    }

    JsonElement file = read.StructuredContent!.Value;
    string arrivedText = file.GetProperty("text").GetString()!;
    if (arrivedText == ExpectedExport)
    {
        Console.WriteLine("matches expected");
        return;
    }

    JsonElement arrivedByteCount = file.GetProperty("byte_count");
    Console.WriteLine($"differs from expected: expected {ExpectedExport.Length} bytes, arrived {arrivedByteCount}");
}

// The curl tool runs curl's own arguments, one list item each, with no shell. A refusal is an answer with a
// non-zero exitCode, not a failure of the call.
async Task<CurlAnswer> RunCurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    return new CurlAnswer(
        ExitCode: answer.GetProperty("exitCode").ToString(),
        StandardOutput: StreamText(answer, "standardOutput"),
        StandardError: StreamText(answer, "standardError").Trim());
}

// A stream curl wrote nothing to is null in the answer.
string StreamText(JsonElement answer, string streamName)
{
    JsonElement stream = answer.GetProperty(streamName);
    if (stream.ValueKind == JsonValueKind.Null)
    {
        return "";
    }

    return stream.GetProperty("content").GetString()!;
}

record CurlAnswer(string ExitCode, string StandardOutput, string StandardError);
