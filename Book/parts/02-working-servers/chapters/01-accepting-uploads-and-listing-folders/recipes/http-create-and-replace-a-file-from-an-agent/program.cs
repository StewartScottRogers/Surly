// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent uploads a file, replaces it and tries a folder that is not there, with curl-mcp's curl
// tool, and checks each result with surl-mcp's read_file.
// Run: dotnet run program.cs -- <case>
//   uploads     create, replace, then a missing folder (the default)
//   fail        the missing folder again, with -f
//   read-only   the first upload to a server started without --allow-uploads
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string caseName = args.Length > 0 ? args[0] : "uploads";
bool isReadOnly = caseName == "read-only";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: one account, uploads on unless read-only, and a drafts folder in memory.
var serverArguments = new List<string> { "--user", "alice:s3cret" };
if (!isReadOnly)
{
    serverArguments.Add("--allow-uploads");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = serverArguments,
    ["files"] = new Dictionary<string, string> { ["drafts/outline.txt"] = "an outline\n" },
});
JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;

bool wasAnyToolError = caseName switch
{
    "fail" => await UploadAndReadBackAsync("report.txt", "/archive/report.txt", "-f"),
    "read-only" => await UploadAndReadBackAsync("report.txt", "/report.txt"),
    _ => await CreateReplaceAndMissAFolderAsync(),
};
return wasAnyToolError ? 1 : 0;

// The default case: every upload runs, even after one fails, and any tool error counts.
async Task<bool> CreateReplaceAndMissAFolderAsync()
{
    bool wasCreateAToolError = await UploadAndReadBackAsync("report.txt", "/report.txt");
    bool wasReplaceAToolError = await UploadAndReadBackAsync("report-v2.txt", "/report.txt");
    bool wasMissingFolderAToolError = await UploadAndReadBackAsync("report.txt", "/archive/report.txt");
    return wasCreateAToolError || wasReplaceAToolError || wasMissingFolderAToolError;
}

// One upload with the curl tool, then read_file on the same path, on one line of output.
// Answers whether the curl call was a tool error.
async Task<bool> UploadAndReadBackAsync(string localFile, string path, params string[] extraCurlArguments)
{
    CallToolResult upload = await UploadAsync(localFile, path, extraCurlArguments);
    string storedText = await ReadStoredFileAsync(path);
    Console.WriteLine($"; read_file: {storedText}");
    return upload.IsError is true;
}

// curl -T, logged in with Digest. Prints the status, any body, the exit code and whether it was a tool error.
async Task<CallToolResult> UploadAsync(string localFile, string path, string[] extraCurlArguments)
{
    var curlArguments = new List<string> { "-s", "-w", "%{http_code}", "--digest", "-u", "alice:s3cret", "-T", localFile };
    curlArguments.AddRange(extraCurlArguments);
    curlArguments.Add(serverUrl + path.TrimStart('/'));

    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;

    string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string exitCode = answer.GetProperty("exitCode").ToString();
    string toolError = result.IsError is true ? "yes" : "no";
    Console.Write($"PUT {path}: {DescribeStatusAndBody(standardOutput)}, exitCode {exitCode}, tool error {toolError}");
    return result;
}

// surl-mcp answers read_file in structured content, or with a tool error when there is no file.
async Task<string> ReadStoredFileAsync(string path)
{
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = path,
    });
    if (read.IsError is true)
    {
        return read.Content.OfType<TextContentBlock>().Single().Text;
    }

    string storedText = read.StructuredContent!.Value.GetProperty("text").GetString()!;
    return storedText.TrimEnd('\n');
}

// -w writes the status after any body, so it is the last line; a refusal's body is one line before it.
static string DescribeStatusAndBody(string standardOutput)
{
    int lastNewline = standardOutput.LastIndexOf('\n');
    string status = standardOutput[(lastNewline + 1)..];
    bool hasBody = lastNewline > 0;
    if (!hasBody)
    {
        return status;
    }

    string body = standardOutput[..lastNewline];
    return $"{status} (body: {body})";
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
