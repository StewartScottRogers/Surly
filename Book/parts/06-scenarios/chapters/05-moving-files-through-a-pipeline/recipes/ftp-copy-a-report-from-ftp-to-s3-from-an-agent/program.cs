// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests a nightly job: one curl-mcp call downloads a report over FTP with TLS and puts it in an
// S3 bucket; surl-mcp's read_file then compares the object with the source. server.pem and server.key
// are in the folder.
// Run: dotnet run program.cs -- <case>
//   copy           the hop for out/report.csv (the default)
//   missing        the hop for a report the FTP server does not have, with --fail-early
//   stale          the same, without --fail-early, after a good run
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "copy";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: the FTP server with tonight's report, and the S3 server with a bucket. Both in memory.
const string TonightsReport = "region,total\r\nnorth,1200\r\nsouth,950\r\n";
const string LastNightsReport = "region,total\r\nnorth,1180\r\nsouth,940\r\n";
(string Id, int Port) ftpServer = await StartServerAsync(
    "ftp://127.0.0.1:0",
    ["--user", "nightly:s3cret"],
    new() { ["out/report.csv"] = TonightsReport });
(string Id, int Port) s3Server = await StartServerAsync(
    "s3://127.0.0.1:0",
    ["--user", "AKIAIOSFODNN7EXAMPLE:s3cret", "--allow-uploads"],
    new() { ["reports/2026-11-19.csv"] = LastNightsReport });

// The job: one curl call, the download, --next, the upload.
switch (scenario)
{
    case "stale":
        await CopyReportAsync("out/report.csv", "2026-11-20.csv", shouldFailEarly: true);
        await CopyReportAsync("out/missing.csv", "2026-11-21.csv", shouldFailEarly: false);
        break;
    case "missing":
        await CopyReportAsync("out/missing.csv", "2026-11-21.csv", shouldFailEarly: true);
        break;
    default:
        await CopyReportAsync("out/report.csv", "2026-11-20.csv", shouldFailEarly: true);
        break;
}

// surl-mcp: compare the object with the source, both read from the servers' stores.
string sourceReport = await ReadStoredTextAsync(ftpServer.Id, "/out/report.csv") ?? "";
foreach (string objectName in new[] { "2026-11-20.csv", "2026-11-21.csv" })
{
    string? storedObject = await ReadStoredTextAsync(s3Server.Id, "/reports/" + objectName);
    Console.WriteLine($"{objectName}: {DescribeObject(storedObject, sourceReport)}");
}

return 0;

static string DescribeObject(string? storedObject, string sourceReport)
{
    if (storedObject is null)
    {
        return "none";
    }

    if (storedObject == sourceReport)
    {
        return $"{storedObject.Length} bytes, identical to the source";
    }

    return "different from the source";
}

async Task<(string, int)> StartServerAsync(string listenUrl, string[] extraArguments, Dictionary<string, string> files)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { listenUrl },
        ["arguments"] = (string[])["--cert", "server.pem", "--key", "server.key", .. extraArguments],
        ["files"] = files,
    });
    JsonElement startedServer = started.StructuredContent!.Value;
    string serverId = startedServer.GetProperty("server_id").GetString()!;
    var boundUrl = new Uri(startedServer.GetProperty("bound_urls")[0].GetString()!);
    return (serverId, boundUrl.Port);
}

async Task CopyReportAsync(string sourcePath, string objectName, bool shouldFailEarly)
{
    string[] failEarlyOption = shouldFailEarly ? ["--fail-early"] : [];
    List<string> curlArguments =
    [
        .. failEarlyOption, "-sS",
        "--ssl-reqd", "--cacert", "server.pem", "-u", "nightly:s3cret", "-o", "report.csv", $"ftp://127.0.0.1:{ftpServer.Port}/{sourcePath}",
        "--next", "--cacert", "server.pem", "--connect-to", $"::127.0.0.1:{s3Server.Port}", "-u", "AKIAIOSFODNN7EXAMPLE:s3cret",
        "-T", "report.csv", $"s3://reports/{objectName}",
    ];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement curlRun = answer.RootElement;
    string errors = curlRun.GetProperty("standardError").GetProperty("content").GetString()!.Replace("\r", "").Trim();
    string toolError = result.IsError == true ? "yes" : "no";
    string errorSuffix = errors.Length > 0 ? ", " + errors : "";
    Console.WriteLine($"{sourcePath} -> {objectName}: exitCode {curlRun.GetProperty("exitCode")}, tool error {toolError}{errorSuffix}");
}

async Task<string?> ReadStoredTextAsync(string serverId, string path)
{
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = path,
    });
    if (read.IsError == true)
    {
        return null;
    }

    return read.StructuredContent!.Value.GetProperty("text").GetString();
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
