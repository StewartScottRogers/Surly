// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs test workers side by side, each with its own surl-mcp server on a free port and its
// own in-memory store, tested through curl-mcp and stopped when its tests end.
// Run: dotnet run workers.cs [-- <count> [<worker whose tests use a wrong password>] | shared-directory | shared-port]
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

if (args is ["shared-directory"] or ["shared-port"])
{
    return await ClashAsync(args[0]);
}

int workerCount = args.Length > 0 ? int.Parse(args[0]) : 4;
int workerWithWrongPassword = args.Length > 1 ? int.Parse(args[1]) : 0;

// All workers at once; each starts, tests and stops its own server.
IEnumerable<Task<WorkerResult>> runningWorkers = Enumerable
    .Range(1, workerCount)
    .Select(workerNumber => WorkerAsync(workerNumber, workerNumber == workerWithWrongPassword ? "wrong" : "s3cret"));
WorkerResult[] results = await Task.WhenAll(runningWorkers);
foreach (WorkerResult result in results)
{
    Console.WriteLine(result.Line);
}

int differentPorts = results
    .Select(result => result.Url)
    .Distinct()
    .Count();
int serversLeft = await CountServersLeftAsync();
Console.WriteLine($"ports: {differentPorts} different; servers left: {serversLeft}");

WorkerResult? firstFailure = results.FirstOrDefault(result => result.ExitCode != 0);
return firstFailure?.ExitCode ?? 0;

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

// A first server holds a data directory and a port; a second asks for one of them.
async Task<int> ClashAsync(string sharedResource)
{
    Directory.CreateDirectory("shared");
    CallToolResult firstStarted = await StartAsync("http://127.0.0.1:0", "--directory", "shared");
    string firstUrl = firstStarted.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
    CallToolResult second = sharedResource == "shared-directory"
        ? await StartAsync("http://127.0.0.1:0", "--directory", "shared")
        : await StartAsync(firstUrl);
    JsonElement refusal = second.StructuredContent!.Value;
    bool isToolError = second.IsError is true;
    Console.WriteLine($"{sharedResource}: tool error {isToolError}, {refusal.GetProperty("exit_code_name")} ({refusal.GetProperty("exit_code")})");
    return refusal.GetProperty("exit_code").GetInt32();
}

// One worker: its own server, its own tests, its own stop.
async Task<WorkerResult> WorkerAsync(int workerNumber, string password)
{
    var files = new Dictionary<string, string> { ["whoami.txt"] = $"worker {workerNumber}\n" };
    CallToolResult started = await StartWithAsync("http://127.0.0.1:0", files, "--user", "tester:s3cret", "--allow-uploads");
    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string url = server.GetProperty("bound_urls")[0].GetString()!;
    try
    {
        return await RunWorkerTestsAsync(workerNumber, password, serverId, url);
    }
    finally
    {
        await surl.CallToolAsync("stop_server", new Dictionary<string, object?> { ["server_id"] = serverId });
    }
}

// The tests: upload a result under the name every worker uses, then read it and whoami.txt back.
async Task<WorkerResult> RunWorkerTestsAsync(int workerNumber, string password, string serverId, string url)
{
    File.WriteAllText($"result-{workerNumber}.txt", $"result of worker {workerNumber}\n");
    string[] login = ["-fsS", "--digest", "-u", $"tester:{password}"];
    CurlAnswer upload = await CurlAsync([.. login, "-T", $"result-{workerNumber}.txt", url + "result.txt"]);
    if (upload.ExitCode != 0)
    {
        return new WorkerResult(url, upload.ExitCode, $"worker {workerNumber} failed: {upload.Error.TrimEnd()}");
    }

    string result = (await CurlAsync([.. login, url + "result.txt"])).Output.TrimEnd();
    string whoami = (await CurlAsync([.. login, url + "whoami.txt"])).Output.TrimEnd();
    string storedText = await ReadStoredResultAsync(serverId);
    return new WorkerResult(url, 0, $"worker {workerNumber}: {whoami}, {result}; stored {storedText}");
}

// What this worker's server recorded, read from its own store.
async Task<string> ReadStoredResultAsync(string serverId)
{
    CallToolResult stored = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/result.txt",
    });
    return stored.StructuredContent!.Value.GetProperty("text").GetString()!.TrimEnd();
}

async Task<int> CountServersLeftAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_servers", new Dictionary<string, object?>());
    return listed.StructuredContent!.Value.GetProperty("servers").GetArrayLength();
}

// start_server on one listen URL with surl's options as its words, and files for its in-memory store.
async Task<CallToolResult> StartAsync(string listenUrl, params string[] serverArguments)
{
    return await StartWithAsync(listenUrl, [], serverArguments);
}

async Task<CallToolResult> StartWithAsync(string listenUrl, Dictionary<string, string> files, params string[] serverArguments)
{
    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { listenUrl },
        ["arguments"] = serverArguments,
        ["files"] = files,
    });
}

// The curl tool with these arguments: curl's exit code, standard output and standard error.
async Task<CurlAnswer> CurlAsync(params string[] curlArguments)
{
    CallToolResult answer = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement root = JsonDocument.Parse(answer.Content.OfType<TextContentBlock>().Single().Text).RootElement;
    int exitCode = root.GetProperty("exitCode").GetInt32();
    string output = root.GetProperty("standardOutput").GetProperty("content").GetString() ?? "";
    string error = root.GetProperty("standardError").GetProperty("content").GetString() ?? "";
    return new CurlAnswer(exitCode, output, error);
}

record WorkerResult(string Url, int ExitCode, string Line);

record CurlAnswer(int ExitCode, string Output, string Error);
