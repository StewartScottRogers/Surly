// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent uploads report.txt through curl-mcp's curl tool with --resumable-upload, to a stand-in
// upload server that drops the connection part way, and checks that the whole file arrived.
// surl-mcp has no resumable upload server, so the uploads go to upload-server.py on the port given;
// one scenario starts a surl-mcp server to show what --resumable-upload does against it.
// Run: dotnet run resume.cs -- <scenario> <port of upload-server.py>
//   tus             upload by tus, then fetch the finished file back
//   tus-requests    the same upload, printing the requests curl -v shows
//   draft           upload by the IETF draft, then fetch the finished file back
//   draft-requests  the same upload, printing the requests curl -v shows
//   plain           a plain -T upload, with no --resumable-upload
//   transfer        the same body sent with curl-mcp's transfer tool
//   gives-up        a server that drops every append
//   no-location     a creation answered with no Location
//   surl            the upload sent to a surl-mcp server
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];
string standInUrl = $"http://127.0.0.1:{int.Parse(args[1])}";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The lines of curl -v's trace that show the upload's requests and the server's offsets.
const string UploadTraceLines =
    @"^(> (OPTIONS|POST|PUT|HEAD|PATCH) |> Upload-|> Content-Type:|< HTTP/|< Upload-Offset:|< Tus-Version:|\* Recv failure)";

bool hasArrivedWhole = scenario switch
{
    "tus" => await UploadAndFetchBackAsync($"{standInUrl}/tus/report.txt", "report.txt"),
    "tus-requests" => await UploadShowingRequestsAsync($"{standInUrl}/tus/second.txt"),
    "draft" => await UploadAndFetchBackAsync($"{standInUrl}/draft/report.txt", "report.txt"),
    "draft-requests" => await UploadShowingRequestsAsync($"{standInUrl}/draft/second.txt"),
    "plain" => await UploadPlainlyAsync($"{standInUrl}/tus/plain.txt"),
    "transfer" => await UploadWithTransferAsync($"{standInUrl}/tus/transfer.txt"),
    "gives-up" => await UploadToAServerThatAlwaysDropsAsync($"{standInUrl}/tus/always-a.txt"),
    "no-location" => await UploadShowingRequestsAsync($"{standInUrl}/no-location/report.txt"),
    "surl" => await UploadToSurlAsync(),
    _ => throw new ArgumentException($"no such scenario: {scenario}"),
};

// The program's exit code is the agent's verdict: 0 when the whole file arrived.
return hasArrivedWhole ? 0 : 1;

// The solution: the resumable upload, then a GET of the finished file to compare with report.txt.
async Task<bool> UploadAndFetchBackAsync(string uploadUrl, string finishedName)
{
    CurlAnswer uploaded = await RunCurlAsync(["-sS", "--resumable-upload", "-T", "report.txt", "-w", "%{http_code}\n", uploadUrl]);
    PrintAnswer(uploaded);
    if (uploaded.IsError)
    {
        return false;
    }

    // The stand-in gives a finished upload's bytes at /files/<name>.
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = $"{standInUrl}/files/{finishedName}",
    });
    JsonElement fetchedAnswer = ParseToolAnswer(fetched);
    string fetchedBody = fetchedAnswer.GetProperty("body").GetProperty("content").GetString()!;
    bool isIdentical = fetchedBody == File.ReadAllText("report.txt");
    Console.WriteLine($"transfer GET /files/{finishedName}: {fetchedAnswer.GetProperty("statusCode")}, identical to report.txt: {isIdentical}");
    return isIdentical;
}

async Task<bool> UploadShowingRequestsAsync(string uploadUrl)
{
    CurlAnswer uploaded = await RunCurlAsync(["-sS", "-v", "--resumable-upload", "-T", "report.txt", uploadUrl]);
    PrintAnswer(uploaded);
    foreach (string traceLine in TraceLinesMatching(uploaded, UploadTraceLines))
    {
        Console.WriteLine(traceLine);
    }

    return !uploaded.IsError;
}

async Task<bool> UploadPlainlyAsync(string uploadUrl)
{
    CurlAnswer uploaded = await RunCurlAsync(["-sS", "-T", "report.txt", uploadUrl]);
    PrintAnswer(uploaded);
    return !uploaded.IsError;
}

// transfer takes the body inline and has no field for a resumable upload.
async Task<bool> UploadWithTransferAsync(string uploadUrl)
{
    CallToolResult sent = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = uploadUrl,
        ["method"] = "PUT",
        ["body"] = new Dictionary<string, object?> { ["content"] = File.ReadAllText("report.txt"), ["isBase64"] = false },
    });
    JsonElement failure = ParseToolAnswer(sent).GetProperty("failure");
    bool isToolError = sent.IsError == true;
    Console.WriteLine($"transfer PUT: failure {failure.GetProperty("kind")}, exitCode {failure.GetProperty("exitCode")}, tool error: {(isToolError ? "yes" : "no")}");
    return !isToolError;
}

async Task<bool> UploadToAServerThatAlwaysDropsAsync(string uploadUrl)
{
    CurlAnswer uploaded = await RunCurlAsync(["-sS", "-v", "--resumable-upload", "-T", "report.txt", uploadUrl]);
    PrintAnswer(uploaded);
    int patchCount = TraceLinesMatching(uploaded, "^> PATCH ").Count();
    Console.WriteLine($"PATCH requests sent: {patchCount}");
    return !uploaded.IsError;
}

// surl-mcp: a server that takes anonymous uploads into its in-memory store.
async Task<bool> UploadToSurlAsync()
{
    await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = new[] { "--allow-uploads", "--allow-anonymous" },
    });
    JsonElement startedServer = started.StructuredContent!.Value;
    string serverId = startedServer.GetProperty("server_id").GetString()!;
    string surlUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

    bool hasArrivedWhole = await UploadShowingRequestsAsync(surlUrl + "report.txt");

    // What surl stored: read_file gives the byte_count of the file in its content store.
    CallToolResult stored = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/report.txt",
    });
    JsonElement storedFile = stored.StructuredContent!.Value;
    Console.WriteLine($"read_file /report.txt: {storedFile.GetProperty("byte_count")} bytes");
    return hasArrivedWhole;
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
    return new CurlAnswer(
        ExitCode: answer.GetProperty("exitCode").GetInt32(),
        StandardOutput: answer.GetProperty("standardOutput").GetProperty("content").GetString()!,
        StandardError: answer.GetProperty("standardError").GetProperty("content").GetString()!,
        FailureKind: failureKind,
        IsError: result.IsError == true);
}

static void PrintAnswer(CurlAnswer answer)
{
    Console.WriteLine($"curl: exitCode {answer.ExitCode}, failure {answer.FailureKind}, tool error: {(answer.IsError ? "yes" : "no")}");
    if (answer.StandardOutput.Length > 0)
    {
        Console.Write($"standardOutput: {answer.StandardOutput}");
    }

    // curl's own message, when it fails, is the last line of standard error. The words after
    // "Recv failure:" are the operating system's, so they differ between platforms.
    if (answer.IsError)
    {
        string lastErrorLine = answer.StandardError.TrimEnd().Split('\n')[^1].TrimEnd('\r');
        Console.WriteLine($"standardError: {lastErrorLine}");
    }
}

// A reset reads "Connection was reset" on Windows and "Connection reset by peer" elsewhere;
// the trace keeps only the words curl itself writes.
static IEnumerable<string> TraceLinesMatching(CurlAnswer answer, string pattern)
{
    return answer.StandardError
        .Split('\n')
        .Select(line => line.TrimEnd('\r'))
        .Where(line => Regex.IsMatch(line, pattern))
        .Select(line => line.StartsWith("* Recv failure") ? "* Recv failure" : line);
}

static JsonElement ParseToolAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

record CurlAnswer(int ExitCode, string StandardOutput, string StandardError, string FailureKind, bool IsError);
