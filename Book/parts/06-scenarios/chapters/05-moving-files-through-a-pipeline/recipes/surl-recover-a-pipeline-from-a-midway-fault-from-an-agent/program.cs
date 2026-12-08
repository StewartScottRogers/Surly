// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests an upload pipeline: report.csv goes over FTP to an inbox, over HTTPS to staging, then
// into an S3 bucket, one curl-mcp call per step. surl-mcp cuts the S3 step's connection once; the
// agent runs that step again and not the first two, then reads the server's record.
// server.pem, server.key and report.csv are in the folder.
// Run: dotnet run program.cs -- <case>
//   resume   a failed step is run once more, alone (the default)
//   stop     the pipeline as first written, which stops at the first failure
//   events   the default run, then the fault events and the rule's remaining uses
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "resume";
bool shouldStopAtFirstFailure = scenario == "stop";
const string ReportName = "2026-11-24.csv";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

JsonElement server = await StartTheServerAsync();
string serverId = server.GetProperty("server_id").GetString()!;
int[] ports = server.GetProperty("bound_urls")
    .EnumerateArray()
    .Select(boundUrl => new Uri(boundUrl.GetString()!).Port)
    .ToArray();

// The fault: cut an S3 answer after 1 byte, closing cleanly, once.
await surl.CallToolAsync("add_fault", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["fault"] = "drop;scheme=s3;after-bytes=1;times=1",
    ["close"] = "graceful",
});

// The pipeline's steps, each one curl call.
var steps = new (string Name, string[] CurlArguments)[]
{
    ("ftp", ["-sS", "--ssl-reqd", "--cacert", "server.pem", "-u", "nightly:s3cret", "-T", "report.csv",
        $"ftp://127.0.0.1:{ports[0]}/inbox/{ReportName}"]),
    ("https", ["-sS", "-f", "--cacert", "server.pem", "-u", "nightly:s3cret", "-T", "report.csv", "-w", "%{http_code}",
        $"https://127.0.0.1:{ports[1]}/staging/{ReportName}"]),
    ("s3", ["-sS", "-f", "--cacert", "server.pem", "--connect-to", $"::127.0.0.1:{ports[2]}",
        "-u", "AKIAIOSFODNN7EXAMPLE:s3cret", "-T", "report.csv", "-w", "%{http_code}", $"s3://archive/{ReportName}"]),
};

await RunThePipelineAsync();
await PrintTheExchangesAsync();
await PrintTheArchivedCopyAsync();

if (scenario == "events")
{
    await PrintTheFaultEventsAsync();
    await PrintTheRemainingFaultsAsync();
}

return 0;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var options = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(options));
}

// One server for the three services, in memory: FTP, HTTPS and S3, the job's login and its key pair,
// uploads on, and yesterday's report in each folder.
async Task<JsonElement> StartTheServerAsync()
{
    const string YesterdaysReport = "region,total\r\nnorth,1180\r\nsouth,940\r\n";
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "ftp://127.0.0.1:0", "https://127.0.0.1:0", "s3://127.0.0.1:0" },
        ["arguments"] = new[]
        {
            "--cert", "server.pem", "--key", "server.key",
            "--user", "nightly:s3cret", "--user", "AKIAIOSFODNN7EXAMPLE:s3cret",
            "--allow-uploads",
        },
        ["files"] = new Dictionary<string, string>
        {
            ["inbox/2026-11-23.csv"] = YesterdaysReport,
            ["staging/2026-11-23.csv"] = YesterdaysReport,
            ["archive/2026-11-23.csv"] = YesterdaysReport,
        },
    });
    return started.StructuredContent!.Value;
}

// The agent runs the steps in order and, unless told to stop, runs a failed step once more, alone.
async Task RunThePipelineAsync()
{
    foreach ((string name, string[] curlArguments) in steps)
    {
        CurlOutcome outcome = await CurlAsync(curlArguments);
        Console.WriteLine($"{name}: exitCode {outcome.ExitCode}{outcome.Printed}");
        if (outcome.HasSucceeded)
        {
            continue;
        }

        if (shouldStopAtFirstFailure)
        {
            Console.WriteLine("the pipeline stops");
            return;
        }

        CurlOutcome retried = await CurlAsync(curlArguments);
        Console.WriteLine($"{name} again: exitCode {retried.ExitCode}{retried.Printed}");
    }
}

// What the server recorded: its exchanges, by scheme.
async Task PrintTheExchangesAsync()
{
    foreach (string scheme in new[] { "ftp", "https", "s3" })
    {
        CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["scheme"] = scheme,
        });
        int exchangeCount = recorded.StructuredContent!.Value.GetProperty("exchanges").GetArrayLength();
        Console.WriteLine($"{scheme} exchanges: {exchangeCount}");
    }
}

// The archive's copy, read from the server's store.
async Task PrintTheArchivedCopyAsync()
{
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = $"/archive/{ReportName}",
    });
    string archivedText = read.StructuredContent!.Value.GetProperty("text").GetString()!;
    bool isIdenticalToReport = archivedText == File.ReadAllText("report.csv");
    string comparison = isIdenticalToReport ? "identical to report.csv" : "different";
    Console.WriteLine($"archive: {comparison}");
}

async Task PrintTheFaultEventsAsync()
{
    CallToolResult found = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
    });
    foreach (JsonElement applied in found.StructuredContent!.Value.GetProperty("events").EnumerateArray())
    {
        string listenerScheme = applied.GetProperty("target").GetString()!.Split(':')[0];
        Console.WriteLine(
            $"fault_applied: rule {applied.GetProperty("rule_id")}, {applied.GetProperty("fault_kind")}, " +
            $"stage {applied.GetProperty("stage")}, on the {listenerScheme} listener");
    }
}

async Task PrintTheRemainingFaultsAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_faults", new Dictionary<string, object?> { ["server_id"] = serverId });
    foreach (JsonElement fault in listed.StructuredContent!.Value.GetProperty("faults").EnumerateArray())
    {
        Console.WriteLine($"{fault.GetProperty("fault_id")}: {fault.GetProperty("item")}, remaining {fault.GetProperty("remaining")}");
    }
}

// One curl tool call: its exit code and, after a comma, what it printed (stdout, then stderr).
async Task<CurlOutcome> CurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerJson = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerJson);
    JsonElement root = answer.RootElement;

    string standardOutput = root.GetProperty("standardOutput").GetProperty("content").GetString() ?? "";
    string standardError = root.GetProperty("standardError").GetProperty("content").GetString() ?? "";
    string printed = $"{standardOutput} {standardError}".Replace("\r", "").Replace("\n", " ").Trim();
    string printedPart = printed.Length > 0 ? $", {printed}" : "";
    return new CurlOutcome(root.GetProperty("exitCode").GetInt32(), printedPart);
}

record CurlOutcome(int ExitCode, string Printed)
{
    public bool HasSucceeded => ExitCode == 0;
}
