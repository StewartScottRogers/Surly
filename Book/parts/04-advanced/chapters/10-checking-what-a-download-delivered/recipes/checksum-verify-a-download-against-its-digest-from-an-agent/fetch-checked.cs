// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent downloads a release through curl-mcp's curl tool with --checksum and moves it into place
// only when curl exits 0; surl-mcp serves the release and, in some scenarios, changes it.
// Run: dotnet run fetch-checked.cs -- <case>
//   match         download tool-2.4.1.bin against its published SHA-256 (the default)
//   changed       keep a good copy, change the served file with put_file, and download it again
//   to-stdout     download the changed file with no -o, so its bytes come back in standardOutput
//   no-algorithm  give the digest without its algorithm
//   missing       download a file the server does not have
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string ReleaseName = "tool-2.4.1.bin";
const string PublishedChecksum = "sha256:ab3f7d2c7316ef056455fcc628fcb3670ece0d9636a0bf89e72089a8ae362a08";
const string BareDigest = "ab3f7d2c7316ef056455fcc628fcb3670ece0d9636a0bf89e72089a8ae362a08";

string scenario = args.Length > 0 ? args[0] : "match";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { [ReleaseName] = "tool 2.4.1, as released\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

return scenario switch
{
    "changed" => await DownloadAgainAfterTheServedFileChangesAsync(),
    "to-stdout" => await DownloadTheChangedFileToStandardOutputAsync(),
    "no-algorithm" => await DownloadIntoPlaceAsync(ReleaseName, BareDigest),
    "missing" => await DownloadAFileTheServerDoesNotHaveAsync(),
    _ => await DownloadIntoPlaceAsync(ReleaseName, PublishedChecksum),
};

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

async Task ChangeTheServedReleaseAsync()
{
    await surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = startedServer.GetProperty("server_id").GetString(),
        ["path"] = "/" + ReleaseName,
        ["text"] = "tool 2.4.1, as released, and something added\n",
    });
}

async Task<int> DownloadAgainAfterTheServedFileChangesAsync()
{
    await DownloadIntoPlaceAsync(ReleaseName, PublishedChecksum);
    await ChangeTheServedReleaseAsync();

    int exitCode = await DownloadIntoPlaceAsync(ReleaseName, PublishedChecksum);
    string keptContent = File.ReadAllText(ReleaseName).TrimEnd();
    Console.WriteLine($"on disk: {ReleaseName} {keptContent}; {ReleaseName}.part {StateOf(ReleaseName + ".part")}");
    return exitCode;
}

async Task<int> DownloadTheChangedFileToStandardOutputAsync()
{
    await ChangeTheServedReleaseAsync();

    var (answer, _) = await RunCurlAsync(["-fsS", "--checksum", PublishedChecksum, serverUrl + ReleaseName]);
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string printedBytes = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"exitCode {exitCode}, standardOutput held: {printedBytes.TrimEnd()}");
    return exitCode;
}

async Task<int> DownloadAFileTheServerDoesNotHaveAsync()
{
    int exitCode = await DownloadIntoPlaceAsync("tool-2.5.0.bin", PublishedChecksum);
    Console.WriteLine($"on disk: tool-2.5.0.bin {StateOf("tool-2.5.0.bin")}");
    return exitCode;
}

// Downloads to a .part file that curl checks against the digest and deletes when it fails;
// the agent moves it into place only after exit 0, so a refusal never touches a good copy.
async Task<int> DownloadIntoPlaceAsync(string releaseName, string checksum)
{
    string partFile = releaseName + ".part";
    var (answer, isToolError) = await RunCurlAsync(
        ["-fsS", "--remove-on-error", "--checksum", checksum, "-o", partFile, serverUrl + releaseName]);
    int exitCode = answer.GetProperty("exitCode").GetInt32();

    bool isRefused = exitCode != 0;
    if (isRefused)
    {
        string failureKind = answer.GetProperty("failure").GetProperty("kind").GetString()!;
        string curlError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
        string toolState = isToolError ? "tool error" : "no tool error";
        Console.WriteLine($"refused {releaseName}: exitCode {exitCode}, {toolState}, failure {failureKind}");
        Console.WriteLine(curlError.TrimEnd());
        return exitCode;
    }

    File.Move(partFile, releaseName, overwrite: true);
    long savedBytes = new FileInfo(releaseName).Length;
    Console.WriteLine($"kept {releaseName}: exitCode 0, {savedBytes} bytes");
    return 0;
}

// The curl tool answers in text, as JSON; a nonzero exit is a tool error but the answer is the same shape.
async Task<(JsonElement Answer, bool IsToolError)> RunCurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return (JsonDocument.Parse(answerText).RootElement, result.IsError == true);
}

static string StateOf(string file) => File.Exists(file) ? "written" : "missing";
