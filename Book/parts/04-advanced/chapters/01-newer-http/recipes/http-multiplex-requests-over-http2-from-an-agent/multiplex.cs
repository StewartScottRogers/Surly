// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches five files at once over HTTP/2 through curl-mcp's curl tool, from a surl-mcp
// server, and asks the server how many connections it accepted.
// Run: dotnet run multiplex.cs [-- slow | http1.1]
//   (no argument) curl -Z with --http2-prior-knowledge
//   slow          the server holds every request 2 s; times the five with -Z and without it
//   http1.1       curl -Z with --http1.1, which cannot share a connection
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "";
bool isSlowScenario = scenario == "slow";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: five small files in memory; with slow, every request is held 2 s.
Dictionary<string, string> files = FiveSmallFiles();
string[] serverArguments = isSlowScenario ? ["--fault", "delay;stage=command;ms=2000"] : [];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = files,
    ["arguments"] = serverArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string fiveFileUrls = startedServer.GetProperty("bound_urls")[0].GetString()! + "f[1-5].txt";

if (isSlowScenario)
{
    await CompareParallelWithOneAfterAnotherAsync();
    return 0;
}

// curl-mcp's curl tool: one command line, five URLs from the glob; -w prints one line per transfer.
string versionOption = scenario == "http1.1" ? "--http1.1" : "--http2-prior-knowledge";
JsonElement answer = await FetchFiveFilesAsync([versionOption, "-Z", "-w", "%{http_version} %{num_connects}\n"]);
string[] transferLines = answer
    .GetProperty("standardOutput")
    .GetProperty("content")
    .GetString()!
    .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
IEnumerable<string> httpVersions = transferLines
    .Select(line => line.Split(' ')[0])
    .Distinct();
int transfersThatOpenedAConnection = transferLines.Count(line => line.EndsWith(" 1"));

Console.WriteLine($"exitCode: {answer.GetProperty("exitCode")}");
Console.WriteLine($"versions: {string.Join(" ", httpVersions)}");
Console.WriteLine($"transfers: {transferLines.Length}, that opened a connection: {transfersThatOpenedAConnection}");
Console.WriteLine($"connections: {await ConnectionsTheServerAcceptedAsync()}");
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

Dictionary<string, string> FiveSmallFiles()
{
    var smallFiles = new Dictionary<string, string>();
    for (int fileNumber = 1; fileNumber <= 5; fileNumber++)
    {
        smallFiles[$"f{fileNumber}.txt"] = $"file {fileNumber}\n";
    }

    return smallFiles;
}

async Task CompareParallelWithOneAfterAnotherAsync()
{
    TimeSpan parallelTime = await TimeFiveFilesAsync(["--http2-prior-knowledge", "-Z"]);
    Console.WriteLine($"with -Z: {(int)parallelTime.TotalSeconds} s");

    TimeSpan oneAfterAnotherTime = await TimeFiveFilesAsync(["--http2-prior-knowledge"]);
    Console.WriteLine($"without -Z: {(int)oneAfterAnotherTime.TotalSeconds} s");

    // The comparison of the two runs is the proof, not a fixed bound: a loaded machine stretches both.
    bool didParallelTakeLess = parallelTime < oneAfterAnotherTime;
    Console.WriteLine($"with -Z took less: {(didParallelTakeLess ? "yes" : "no")}");
    Console.WriteLine($"connections: {await ConnectionsTheServerAcceptedAsync()}");
}

async Task<TimeSpan> TimeFiveFilesAsync(string[] options)
{
    Stopwatch clock = Stopwatch.StartNew();
    await FetchFiveFilesAsync(options);
    return clock.Elapsed;
}

async Task<JsonElement> FetchFiveFilesAsync(string[] options)
{
    string[] commandLine = [.. options, "-s", "-o", "got/f#1.txt", "--create-dirs", fiveFileUrls];
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = commandLine,
    });
    string answerText = ran.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}

// surl-mcp's list_servers: exchange_count is the connections the server has accepted.
async Task<int> ConnectionsTheServerAcceptedAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_servers", new Dictionary<string, object?>());
    JsonElement thisServer = listed.StructuredContent!.Value
        .GetProperty("servers")
        .EnumerateArray()
        .Single(listedServer => listedServer.GetProperty("server_id").GetString() == serverId);
    return thisServer.GetProperty("exchange_count").GetInt32();
}
