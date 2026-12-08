// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests a backup tool's upload against a full disk: surl-mcp serves FTP with /backups out of
// space, curl-mcp's curl tool uploads db.dump from the folder, and list_files and get_events check what
// the server kept and refused. Then /staging fills while the server runs, and is freed again.
// Run: dotnet run program.cs -- <case>
//   full       the out-of-space server (the default)
//   append     append to last night's dump in /backups
//   subfolder  upload into /backups/2026, a folder made on the way
//   old        upload into /backups-old, beside /backups
//   closed     a server that takes no uploads at all
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "full";
bool isServerClosedToUploads = scenario == "closed";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: anonymous FTP in memory, last night's dump in /backups; uploads on and /backups full,
// or, for "closed", no uploads at all.
var serverArguments = new List<string> { "--allow-anonymous" };
if (!isServerClosedToUploads)
{
    serverArguments.AddRange(["--allow-uploads", "--fault", "out-of-space;path=/backups"]);
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
    ["arguments"] = serverArguments.ToArray(),
    ["files"] = new Dictionary<string, string> { ["backups/2026-11-19.dump"] = "pg_dump of 2026-11-19\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string rootUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

switch (scenario)
{
    case "append":
        await UploadAsync("backups/2026-11-19.dump", "--append");
        await PrintLastNightsDumpAsync();
        return 0;
    case "subfolder":
        await UploadAsync("backups/2026/2026-11-20.dump");
        await ListFolderAsync("/backups");
        await ListFolderAsync("/backups/2026");
        return 0;
    case "old":
        await UploadAsync("backups-old/2026-11-20.dump");
        await ListFolderAsync("/backups-old");
        return 0;
}

await UploadAsync("backups/2026-11-20.dump");
await ListFolderAsync("/backups");
if (isServerClosedToUploads)
{
    return 0;
}

await UploadAsync("staging/a.dump");
await UploadWhileStagingFillsAndEmptiesAsync();
await ListFolderAsync("/staging");
await PrintAppliedFaultsAsync();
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

// The disk under /staging fills while the server runs, then is freed.
async Task UploadWhileStagingFillsAndEmptiesAsync()
{
    CallToolResult added = await surl.CallToolAsync("add_fault", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["fault"] = "out-of-space;path=/staging",
    });
    string faultId = added.StructuredContent!.Value.GetProperty("fault_id").GetString()!;
    Console.WriteLine($"add_fault: {faultId}");

    await UploadAsync("staging/b.dump");

    await surl.CallToolAsync("remove_fault", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["fault_id"] = faultId,
    });
    Console.WriteLine($"remove_fault: {faultId}");

    await UploadAsync("staging/b.dump");
}

async Task PrintLastNightsDumpAsync()
{
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/backups/2026-11-19.dump",
    });
    string dumpText = read.StructuredContent!.Value.GetProperty("text").GetString()!.Trim();
    Console.WriteLine($"2026-11-19.dump: {dumpText}");
}

// surl-mcp: every time a rule acted, and on what.
async Task PrintAppliedFaultsAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
    });
    foreach (JsonElement appliedFault in events.StructuredContent!.Value.GetProperty("events").EnumerateArray())
    {
        string ruleId = appliedFault.GetProperty("rule_id").GetString()!;
        string faultKind = appliedFault.GetProperty("fault_kind").GetString()!;
        string target = appliedFault.GetProperty("target").GetString()!;
        Console.WriteLine($"fault_applied: {ruleId} {faultKind} {target}");
    }
}

// curl-mcp: the backup tool's upload of db.dump, with any folder made on the way.
async Task UploadAsync(string target, params string[] extraArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = (string[])["-sS", "--ftp-create-dirs", .. extraArguments, "-T", "db.dump", rootUrl + target],
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    JsonElement exitCode = answer.RootElement.GetProperty("exitCode");
    string errorText = answer.RootElement
        .GetProperty("standardError")
        .GetProperty("content")
        .GetString()!
        .Replace("\r", "")
        .Trim();
    bool isToolError = result.IsError == true;
    string toolErrorWord = isToolError ? "yes" : "no";

    string summary = $"upload {target}: exitCode {exitCode}, tool error {toolErrorWord}";
    if (errorText.Length > 0)
    {
        summary += $", {errorText}";
    }

    Console.WriteLine(summary);
}

// surl-mcp: a folder of the server's store, without a request.
async Task ListFolderAsync(string folder)
{
    CallToolResult listed = await surl.CallToolAsync("list_files", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = folder,
    });
    IEnumerable<string> entryNames = listed.StructuredContent!.Value
        .GetProperty("entries")
        .EnumerateArray()
        .Select(NameWithFolderMark);
    Console.WriteLine($"{folder}: {string.Join(", ", entryNames)}");
}

static string NameWithFolderMark(JsonElement entry)
{
    string name = entry.GetProperty("name").GetString()!;
    bool isFolder = entry.GetProperty("kind").GetString() == "folder";
    if (isFolder)
    {
        return name + "/";
    }

    return name;
}
