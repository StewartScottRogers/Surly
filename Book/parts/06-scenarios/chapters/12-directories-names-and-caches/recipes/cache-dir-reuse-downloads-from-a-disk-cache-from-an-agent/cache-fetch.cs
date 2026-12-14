// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches the same reference file again and again: surl-mcp serves it from a folder, and
// curl-mcp's curl tool fetches it with --cache-dir, so later fetches come from the disk cache.
// Run: dotnet run cache-fetch.cs [-- case]
//   (no argument)  fetch report.txt twice; the second fetch is answered from the cache
//   revalidate     fetch once, then again with Cache-Control: no-cache, and show the conditional request
//   changed        fetch once, rewrite the file with put_file, then fetch it plainly and with no-cache
//   head           fetch once, then ask for the head with -I
//   not-found      fetch a missing file twice
//   under-a-file   name a cache folder that would sit under an existing file
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: a server on a free port, serving the folder site, where report.txt waits.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--directory", "site" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// Each case keeps its own cache folder, so one case's entries never answer another's fetches.
string cacheFolder = $"cache-{scenario}";
string[] noCache = ["-H", "Cache-Control: no-cache"];

switch (scenario)
{
    case "fetch":
        await FetchAndReportAsync("fetch 1", "report.txt");
        await FetchAndReportAsync("fetch 2", "report.txt");
        Console.WriteLine($"cache: {DescribeCacheFolder()}");
        return 0;

    case "revalidate":
        await FetchAndReportAsync("fetch 1", "report.txt");
        await ShowTheConditionalRequestAsync();
        await FetchAndReportAsync("no-cache", "report.txt", noCache);
        return 0;

    case "changed":
        await FetchAndReportAsync("fetch 1", "report.txt");
        await RewriteTheReportAsync();
        await FetchAndReportAsync("plain", "report.txt");
        await FetchAndReportAsync("no-cache", "report.txt", noCache);
        // Last-Modified counts whole seconds, so a new file can look a second old and stay fresh for a tenth of one.
        await Task.Delay(TimeSpan.FromSeconds(1));
        await FetchAndReportAsync("plain", "report.txt");
        return 0;

    case "head":
        await FetchAndReportAsync("fetch 1", "report.txt");
        await AskForTheHeadAsync();
        return 0;

    case "not-found":
        await FetchAndReportAsync("fetch 1", "missing.txt");
        await FetchAndReportAsync("fetch 2", "missing.txt");
        return 0;

    case "under-a-file":
        return await TryACacheFolderUnderAFileAsync();

    default:
        Console.Error.WriteLine($"unknown case: {scenario}");
        return 2;
}

// One fetch through the curl tool: the body goes to a file, and -w prints what the agent checks.
async Task FetchAndReportAsync(string label, string fileName, string[]? extraArguments = null)
{
    List<string> curlArguments = ["-s", "--cache-dir", cacheFolder, .. extraArguments ?? [], "-o", "body.txt",
        "-w", "%{http_code} %{num_connects}", serverUrl + fileName];
    CurlAnswer answer = await RunCurlAsync(curlArguments);
    string[] statusAndConnections = answer.StandardOutput.Split(' ');
    string body = File.ReadAllText(Path.Combine(workingFolder, "body.txt")).TrimEnd();
    Console.WriteLine($"{label}: {statusAndConnections[0]}, connections {statusAndConnections[1]}, body: {body}");
}

// The same no-cache fetch with -v: the request head shows the validators curl sent, and the status line surl's answer.
async Task ShowTheConditionalRequestAsync()
{
    CurlAnswer answer = await RunCurlAsync(["-s", "-v", "--cache-dir", cacheFolder, .. noCache, "-o", "body.txt", serverUrl + "report.txt"]);
    bool didSendETag = answer.StandardError.Contains("> If-None-Match: \"");
    bool didSendDate = answer.StandardError.Contains("> If-Modified-Since: ");
    string surlStatusLine = answer.StandardError.Split('\n').First(line => line.StartsWith("< HTTP/")).TrimEnd('\r');
    Console.WriteLine($"sent If-None-Match: {YesOrNo(didSendETag)}");
    Console.WriteLine($"sent If-Modified-Since: {YesOrNo(didSendDate)}");
    Console.WriteLine($"surl answered: {surlStatusLine[2..]}");
}

async Task RewriteTheReportAsync()
{
    await surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/report.txt",
        ["text"] = "quarterly figures, final\n",
    });
    Console.WriteLine("report.txt rewritten");
}

async Task AskForTheHeadAsync()
{
    CurlAnswer answer = await RunCurlAsync(["-s", "-I", "--cache-dir", cacheFolder, "-o", "head.txt",
        "-w", "%{http_code} %{num_connects}", serverUrl + "report.txt"]);
    string[] statusAndConnections = answer.StandardOutput.Split(' ');
    Console.WriteLine($"head: {statusAndConnections[0]}, connections {statusAndConnections[1]}");
}

async Task<int> TryACacheFolderUnderAFileAsync()
{
    CurlAnswer answer = await RunCurlAsync(["-s", "-S", "--cache-dir", "site/report.txt/cache", "-o", "body.txt", serverUrl + "report.txt"]);
    Console.WriteLine($"curl exit {answer.ExitCode}, tool error {answer.IsToolError}");
    Console.Write(answer.StandardError);
    return answer.ExitCode == 0 ? 0 : 1;
}

// The curl tool answers JSON text: exitCode, and each stream's content.
async Task<CurlAnswer> RunCurlAsync(List<string> curlArguments)
{
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = ran.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    JsonElement root = answer.RootElement;
    return new CurlAnswer(
        root.GetProperty("exitCode").GetInt32(),
        ran.IsError == true,
        root.GetProperty("standardOutput").GetProperty("content").GetString() ?? "",
        root.GetProperty("standardError").GetProperty("content").GetString() ?? "");
}

string DescribeCacheFolder()
{
    string[] entries = Directory.GetFiles(Path.Combine(workingFolder, cacheFolder)).Select(Path.GetFileName).ToArray()!;
    bool isOneHashedEntry = entries.Length == 1 && System.Text.RegularExpressions.Regex.IsMatch(entries[0], "^[0-9a-f]{64}\\.entry$");
    return isOneHashedEntry ? "one entry, 64 hexadecimal digits and .entry" : string.Join(", ", entries);
}

static string YesOrNo(bool value) => value ? "yes" : "no";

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

// What one curl tool call answered.
record CurlAnswer(int ExitCode, bool IsToolError, string StandardOutput, string StandardError);
