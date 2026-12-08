// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An upload job runs over FTP and exits 0; the agent then lists and reads what the server's store holds
// and checks it against what the job meant to upload. Run: dotnet run program.cs [-- <case>]
//   job         the job uploads three files with one curl call and no --fail-early (the default)
//   fail-early  the same job with --fail-early
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "job";
bool shouldFailEarly = scenario == "fail-early";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The server: anonymous FTP that takes uploads (both loosen surl's defaults), with a reports folder.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
    ["arguments"] = new[] { "--allow-anonymous", "--allow-uploads" },
    ["files"] = new Dictionary<string, string> { ["reports/README.txt"] = "uploads land here\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string ftpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// The job: what it means to upload, local file to remote path. One target folder does not exist.
PlannedUpload[] uploadPlan =
[
    new("out/daily.csv", "/reports/daily.csv"),
    new("out/weekly.csv", "/archive/weekly.csv"),
    new("out/monthly.csv", "/reports/monthly.csv"),
];

int jobExitCode = await RunTheUploadJobAsync();

// The agent's part, from the server's store alone.
await ListTheTargetFoldersAsync();
int missingCount = await CountMissingFilesAsync();
await PrintWrittenFilesAsync();

bool didEverythingLand = missingCount == 0;
if (didEverythingLand)
{
    Console.WriteLine("verdict: everything landed");
    return 0;
}

Console.WriteLine($"verdict: {missingCount} of {uploadPlan.Length} files did not land; the job exited {jobExitCode}");
return 1;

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

// One curl call for the whole plan, the way a script would run it.
async Task<int> RunTheUploadJobAsync()
{
    var jobArguments = new List<string> { "-s", "--max-time", "20", "-w", "%{url.path} %{exitcode}\\n" };
    if (shouldFailEarly)
    {
        jobArguments.Add("--fail-early");
    }

    string ftpRoot = ftpUrl.TrimEnd('/');
    foreach (PlannedUpload upload in uploadPlan)
    {
        jobArguments.AddRange(["-T", upload.LocalPath, ftpRoot + upload.RemotePath]);
    }

    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = jobArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string perFileOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    IEnumerable<string> perFileLines = perFileOutput
        .Split('\n')
        .Select(line => line.Trim())
        .Where(line => line.Length > 0);
    Console.WriteLine($"job: curl exit {exitCode}; per file: {string.Join(" | ", perFileLines)}");
    return exitCode;
}

// list_files: what each target folder holds.
async Task ListTheTargetFoldersAsync()
{
    IEnumerable<string> targetFolders = uploadPlan
        .Select(upload => upload.RemoteFolder)
        .Distinct();
    foreach (string folder in targetFolders)
    {
        CallToolResult listed = await surl.CallToolAsync("list_files", new Dictionary<string, object?> { ["server_id"] = serverId, ["path"] = folder });
        if (listed.IsError == true)
        {
            Console.WriteLine($"{folder}: {ErrorTextOf(listed)}");
            continue;
        }

        IEnumerable<string> entries = listed.StructuredContent!.Value
            .GetProperty("entries")
            .EnumerateArray()
            .Select(entry => $"{entry.GetProperty("name")} ({entry.GetProperty("byte_count")} bytes)");
        Console.WriteLine($"{folder}: {string.Join(", ", entries)}");
    }
}

// read_file: each planned file, compared with the local bytes the job sent.
async Task<int> CountMissingFilesAsync()
{
    int missingSoFar = 0;
    foreach (PlannedUpload upload in uploadPlan)
    {
        CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?> { ["server_id"] = serverId, ["path"] = upload.RemotePath });
        if (read.IsError == true)
        {
            missingSoFar++;
            Console.WriteLine($"{upload.RemotePath}: missing ({ErrorTextOf(read)})");
            continue;
        }

        string storedText = read.StructuredContent!.Value.GetProperty("text").GetString()!;
        bool isSameAsLocal = storedText == File.ReadAllText(upload.LocalPath);
        string comparison = isSameAsLocal ? "same as" : "differs from";
        Console.WriteLine($"{upload.RemotePath}: {comparison} {upload.LocalPath}");
    }

    return missingSoFar;
}

// get_events: the store's own account of what was written.
async Task PrintWrittenFilesAsync()
{
    CallToolResult changes = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
    });
    IEnumerable<string> writtenNames = changes.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .Where(change => change.GetProperty("change").GetString() == "written")
        .Select(change => change.GetProperty("name").GetString()!);
    Console.WriteLine($"written: {string.Join(", ", writtenNames)}");
}

static string ErrorTextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;

// One file the job means to upload: where it is here, and where it should land on the server.
record PlannedUpload(string LocalPath, string RemotePath)
{
    public string RemoteFolder => RemotePath[..RemotePath.LastIndexOf('/')];
}
