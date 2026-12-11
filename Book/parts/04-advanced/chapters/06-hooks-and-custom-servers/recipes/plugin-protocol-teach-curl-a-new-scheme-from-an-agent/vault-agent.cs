// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches and stores vault:// URLs through curl-mcp, which hands them to the helper
// program curl-proto-vault; the vault behind the helper is an HTTP file store that surl-mcp starts.
// Run: dotnet run vault-agent.cs -- <case>
//   get                 fetch a vault:// URL with the curl tool (the default)
//   transfer            fetch it with the transfer tool instead
//   upload              upload the curl tool's standard input with -T -
//   upload-data         upload with -d
//   missing             fetch a file the vault does not have; the helper answers error
//   no-helper           start curl-mcp without the helper's folder on its PATH
//   extensions-off      start curl-mcp with CURL_EXTENSIONS=0, then fetch with the transfer tool
//   credentials         fetch with -u
//   proxy               fetch with -x
//   noproxy             fetch with -x and --noproxy "*"
//   cmd-metacharacters  fetch a URL holding an ampersand (Windows: the helper is a .cmd file)
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "get";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
string helperFolder = Path.Combine(workingFolder, "helpers");
MakeHelperRunnable(helperFolder);

await using McpClient surl = await StartHostAsync("surl-mcp", new() { ["SURL_MCP_ROOT"] = workingFolder });

// curl looks for curl-proto-* programs on its own PATH, and curl runs inside curl-mcp,
// so the helper's folder goes first on the PATH curl-mcp is started with.
string inheritedPath = Environment.GetEnvironmentVariable("PATH") ?? "";
var curlEnvironment = new Dictionary<string, string?> { ["CURL_MCP_ROOT"] = workingFolder };
bool shouldOfferHelper = scenario != "no-helper";
if (shouldOfferHelper)
{
    curlEnvironment["PATH"] = helperFolder + Path.PathSeparator + inheritedPath;
}
if (scenario == "extensions-off")
{
    curlEnvironment["CURL_EXTENSIONS"] = "0";
}
await using McpClient curl = await StartHostAsync("curl-mcp", curlEnvironment);

// surl-mcp: the vault, an HTTP file store on a free port that takes uploads without a login.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--allow-uploads", "--allow-anonymous" },
    ["files"] = new Dictionary<string, string> { ["reports/q3.txt"] = "quarterly figures\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string storeUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// The same host and port, under the in-house scheme: vault://127.0.0.1:<port>/
string vaultUrl = "vault://" + storeUrl["http://".Length..];
string reportUrl = vaultUrl + "reports/q3.txt";

if (scenario is "transfer" or "extensions-off")
{
    return await FetchWithTransferToolAsync(curl, reportUrl);
}

(string[] curlArguments, string? standardInput) = scenario switch
{
    "get" or "no-helper" => (new[] { "-sS", reportUrl }, null),
    "upload" => (new[] { "-sS", "-T", "-", vaultUrl + "reports/note.txt" }, "draft note\n"),
    "upload-data" => (new[] { "-sS", "-d", "on budget", vaultUrl + "reports/summary.txt" }, null),
    "missing" => (new[] { "-sS", vaultUrl + "reports/q4.txt" }, null),
    "credentials" => (new[] { "-sS", "-u", "alice:s3cret", reportUrl }, null),
    "proxy" => (new[] { "-sS", "-x", "http://127.0.0.1:1", reportUrl }, null),
    "noproxy" => (new[] { "-sS", "-x", "http://127.0.0.1:1", "--noproxy", "*", reportUrl }, null),
    "cmd-metacharacters" => (new[] { "-sS", reportUrl + "?year=2026&quarter=3" }, null),
    _ => throw new ArgumentException($"unknown case: {scenario}"),
};

// curl-mcp: the curl tool runs the command line in-process, and curl hands the vault:// URL to the helper.
var curlToolArguments = new Dictionary<string, object?> { ["args"] = curlArguments, ["stdin"] = standardInput };
CallToolResult curlRun = await curl.CallToolAsync("curl", curlToolArguments);
JsonElement answer = ReadJsonAnswer(curlRun);
Console.WriteLine($"curl: exitCode {answer.GetProperty("exitCode").GetRawText()}, tool error {YesOrNo(curlRun.IsError == true)}");
PrintLines("standardOutput", answer.GetProperty("standardOutput").GetProperty("content").GetString()!);
PrintLines("standardError", answer.GetProperty("standardError").GetProperty("content").GetString()!);

// After an upload, ask surl-mcp what the vault now holds.
string? uploadedPath = scenario switch
{
    "upload" => "/reports/note.txt",
    "upload-data" => "/reports/summary.txt",
    _ => null,
};
if (uploadedPath is not null)
{
    await PrintStoredFileAsync(surl, serverId, uploadedPath);
}

return curlRun.IsError == true ? 1 : 0;

static async Task<int> FetchWithTransferToolAsync(McpClient curl, string url)
{
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = url });
    JsonElement answer = ReadJsonAnswer(fetched);
    bool isToolError = fetched.IsError == true;
    if (isToolError)
    {
        // A failed transfer has no status, headers or body; failure says why.
        JsonElement failure = answer.GetProperty("failure");
        Console.WriteLine($"transfer: failure {failure.GetProperty("kind").GetString()}, exitCode {failure.GetProperty("exitCode").GetRawText()}, tool error yes");
        PrintLines("failure", failure.GetProperty("text").GetString()!);
        return 1;
    }

    int headerCount = answer.GetProperty("headers").GetArrayLength();
    Console.WriteLine($"transfer: statusCode {answer.GetProperty("statusCode").GetRawText()}, headers {headerCount}, tool error no");
    PrintLines("body", answer.GetProperty("body").GetProperty("content").GetString()!);
    return 0;
}

static async Task PrintStoredFileAsync(McpClient surl, string serverId, string path)
{
    var readArguments = new Dictionary<string, object?> { ["server_id"] = serverId, ["path"] = path };
    CallToolResult stored = await surl.CallToolAsync("read_file", readArguments);
    // The text as JSON writes it, in quotes, so a line ending at its end can be seen.
    string storedTextAsJson = ReadJsonAnswer(stored).GetProperty("text").GetRawText();
    Console.WriteLine($"read_file {path}: {storedTextAsJson}");
}

static Task<McpClient> StartHostAsync(string command, Dictionary<string, string?> environment)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = environment,
    };
    return McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

// Elsewhere than Windows the sh script is the helper, and a program on PATH must be executable.
// On Windows curl-proto-vault.cmd, beside it, is the helper, and runs the script with sh.
static void MakeHelperRunnable(string helperFolder)
{
    if (OperatingSystem.IsWindows())
    {
        return;
    }

    string helper = Path.Combine(helperFolder, "curl-proto-vault");
    File.SetUnixFileMode(helper, File.GetUnixFileMode(helper) | UnixFileMode.UserExecute);
}

static JsonElement ReadJsonAnswer(CallToolResult result) =>
    JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text).RootElement;

// Windows shows the helper by its file name, curl-proto-vault.cmd; the program prints it
// without the extension, so every platform prints the same lines.
static void PrintLines(string label, string text)
{
    IEnumerable<string> lines = text
        .Replace("\r", "")
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.Replace("curl-proto-vault.cmd", "curl-proto-vault"));
    foreach (string line in lines)
    {
        Console.WriteLine($"{label}: {line}");
    }
}

static string YesOrNo(bool answer) => answer ? "yes" : "no";
