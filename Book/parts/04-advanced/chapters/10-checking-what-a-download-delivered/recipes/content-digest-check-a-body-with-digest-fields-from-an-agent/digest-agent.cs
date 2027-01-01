// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent posts an order through curl-mcp's curl tool with --content-digest, so the order carries
// its digest fields and the API's answer is checked against its own, and downloads reports the same
// way, keeping one only when curl exits 0. The API is digest-server.py on the port given;
// a surl-mcp server serves the reports, each with the digest field its path stands for.
// Run: dotnet run digest-agent.cs -- <case> <port of digest-server.py>
//   post            post order.json with its digest fields and read the API's verdict
//   request-fields  show the digest fields the curl tool sent with the order
//   without-option  post order.json without --content-digest
//   download        download a report whose Content-Digest matches its body
//   changed         keep a good report, then download one whose Content-Digest does not match its body
//   changed-repr    keep a good report, then download one whose Repr-Digest does not match its body
//   to-stdout       download the changed report with no -o, so its bytes come back in standardOutput
//   sha512          download a report whose only digest is a matching sha-512
//   md5             download a report whose only digest is md5, which curl does not check
//   transfer        fetch the changed report with curl-mcp's transfer tool instead
//   none            download a report sent with no digest at all
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];
int apiPort = int.Parse(args[1]);
string apiUrl = $"http://127.0.0.1:{apiPort}";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
string reportsUrl = await StartReportServerAsync(surl);

int exitCode = scenario switch
{
    "post" => await PostTheOrderAsync(curl, apiUrl, ["--content-digest"]),
    "request-fields" => await ShowTheRequestDigestFieldsAsync(curl, apiUrl),
    "without-option" => await PostTheOrderAsync(curl, apiUrl, []),
    "download" => await DownloadIntoPlaceAsync(curl, $"{reportsUrl}/report.json", "report.json"),
    "changed" => await DownloadAgainOverAGoodCopyAsync(curl, reportsUrl, $"{reportsUrl}/report-changed.json"),
    "changed-repr" => await DownloadAgainOverAGoodCopyAsync(curl, reportsUrl, $"{reportsUrl}/report-changed-repr.json"),
    "to-stdout" => await DownloadToStandardOutputAsync(curl, $"{reportsUrl}/report-changed.json"),
    "sha512" => await DownloadIntoPlaceAsync(curl, $"{reportsUrl}/report-sha512.json", "report.json"),
    "md5" => await DownloadIntoPlaceAsync(curl, $"{reportsUrl}/report-md5.json", "report.json"),
    "transfer" => await FetchWithTransferAsync(curl, $"{reportsUrl}/report-changed.json"),
    "none" => await DownloadIntoPlaceAsync(curl, $"{reportsUrl}/report-plain.json", "report.json"),
    _ => throw new ArgumentException($"no such case: {scenario}"),
};

return exitCode;

// The solution: the order goes out with --data-binary, so curl can hash it before sending, and the
// API answers whether the digests it received match the bytes it received.
static async Task<int> PostTheOrderAsync(McpClient curl, string apiUrl, List<string> digestOptions)
{
    List<string> commandLine = ["-fsS", .. digestOptions, "--data-binary", "@order.json", $"{apiUrl}/orders"];
    CurlAnswer answer = await RunCurlAsync(curl, commandLine);
    Console.WriteLine($"posted order.json: exitCode {answer.ExitCode}");
    Console.Write(answer.StandardOutput);
    return answer.ExitCode;
}

// -v writes the request lines, each starting "> ", to standard error.
static async Task<int> ShowTheRequestDigestFieldsAsync(McpClient curl, string apiUrl)
{
    CurlAnswer answer = await RunCurlAsync(curl,
        ["-sS", "-v", "--content-digest", "--data-binary", "@order.json", "-o", "answer.txt", $"{apiUrl}/orders"]);
    IEnumerable<string> sentDigestLines = SplitLines(answer.StandardError)
        .Where(line => line.StartsWith("> ", StringComparison.Ordinal))
        .Where(line => line.Contains("Digest", StringComparison.Ordinal));
    foreach (string sentDigestLine in sentDigestLines)
    {
        Console.WriteLine(sentDigestLine);
    }

    return answer.ExitCode;
}

// Downloads to a .part file that curl checks against the answer's digest fields and deletes when they
// do not match; the agent moves it into place only after exit 0. -w names the digest the answer
// carried, because exit 0 alone does not say whether there was one curl could check.
static async Task<int> DownloadIntoPlaceAsync(McpClient curl, string url, string reportName)
{
    string partFile = reportName + ".part";
    CurlAnswer answer = await RunCurlAsync(curl,
    [
        "-fsS", "--remove-on-error", "--content-digest", "-o", partFile,
        "-w", "%header{content-digest}|%header{repr-digest}", url,
    ]);

    bool isRefused = answer.ExitCode != 0;
    if (isRefused)
    {
        string toolState = answer.IsError ? "tool error" : "no tool error";
        Console.WriteLine($"refused {reportName}: exitCode {answer.ExitCode}, {toolState}, failure {answer.FailureKind}");
        Console.WriteLine(answer.StandardError.TrimEnd());
        Console.WriteLine($"on disk: {partFile} {StateOf(partFile)}, {reportName} {StateOf(reportName)}");
        return answer.ExitCode;
    }

    File.Move(partFile, reportName, overwrite: true);
    long savedBytes = new FileInfo(reportName).Length;
    Console.WriteLine($"kept {reportName}: exitCode 0, {savedBytes} bytes");
    Console.WriteLine($"digest: {DescribeTheCheck(answer.StandardOutput)}");
    return 0;
}

// Keeps a good copy first, so a refusal can be seen to leave it as it was.
static async Task<int> DownloadAgainOverAGoodCopyAsync(McpClient curl, string reportsUrl, string changedUrl)
{
    await DownloadIntoPlaceAsync(curl, $"{reportsUrl}/report.json", "report.json");
    return await DownloadIntoPlaceAsync(curl, changedUrl, "report.json");
}

static async Task<int> DownloadToStandardOutputAsync(McpClient curl, string url)
{
    CurlAnswer answer = await RunCurlAsync(curl, ["-fsS", "--content-digest", url]);
    Console.WriteLine($"exitCode {answer.ExitCode}, standardOutput held: {answer.StandardOutput.TrimEnd()}");
    return answer.ExitCode;
}

// transfer has no field for --content-digest, so it hands back a body whose digest does not match.
static async Task<int> FetchWithTransferAsync(McpClient curl, string url)
{
    IList<McpClientTool> tools = await curl.ListToolsAsync();
    JsonElement transferSchema = tools
        .Single(tool => tool.Name == "transfer")
        .JsonSchema;
    IEnumerable<string> transferFieldNames = transferSchema
        .GetProperty("properties")
        .EnumerateObject()
        .Select(property => property.Name);
    Console.WriteLine($"transfer's fields: {string.Join(", ", transferFieldNames)}");

    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = url });
    using JsonDocument answer = JsonDocument.Parse(ReadAnswerText(result));
    JsonElement root = answer.RootElement;
    string contentDigest = root
        .GetProperty("headers")
        .EnumerateArray()
        .Where(header => header.GetProperty("name").GetString()!.Equals("Content-Digest", StringComparison.OrdinalIgnoreCase))
        .Select(header => header.GetProperty("value").GetString()!)
        .Single();
    bool isError = result.IsError is true;
    Console.WriteLine($"transfer: statusCode {root.GetProperty("statusCode")}, isError {(isError ? "true" : "false")}");
    Console.WriteLine($"Content-Digest header: {contentDigest}");
    Console.WriteLine($"body: {root.GetProperty("body").GetProperty("content").GetString()!.TrimEnd()}");
    return isError ? 1 : 0;
}

// start_server takes surl's own options in arguments. Each --add-header names a path and a field, which
// surl adds to its answer for that path as given: the digests here are right or wrong on purpose.
static async Task<string> StartReportServerAsync(McpClient surl)
{
    string[] digestFields =
    [
        "/report.json=Content-Digest: sha-256=:yspsFetMY9MEhA8xujCnPCS9YIqoseE/bXr6C/olktg=:",
        "/report-sha512.json=Content-Digest: sha-512=:L7s5qrN+G2tWCDP99Ux/L+//M9wrzvW4MntMcWHadPp/qyW2jQM8qikJh+1iVB1alXl7FNW+ZU5h+peixWQ9yA==:",
        "/report-changed.json=Content-Digest: sha-256=:L2zsxNhDAosdZ7oRugXKBLm4RoByiEzErq9DdfbSYic=:",
        "/report-changed-repr.json=Repr-Digest: sha-256=:L2zsxNhDAosdZ7oRugXKBLm4RoByiEzErq9DdfbSYic=:",
        "/report-md5.json=Content-Digest: md5=:3MCXW2Zyi+AxWrrlloN5yw==:",
    ];
    string[] reportNames =
        ["report.json", "report-sha512.json", "report-changed.json", "report-changed-repr.json", "report-md5.json", "report-plain.json"];
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = reportNames.ToDictionary(name => name, _ => "{\"status\": \"green\", \"checked\": 42}\n"),
        ["arguments"] = digestFields.SelectMany(field => new[] { "--add-header", field }).ToArray(),
    });
    JsonElement server = started.StructuredContent!.Value;
    return server.GetProperty("bound_urls")[0].GetString()!.TrimEnd('/');
}

// curl checks sha-256 and sha-512 and ignores any other algorithm, so only those count as checked.
static string DescribeTheCheck(string digestFieldsWritten)
{
    string[] digestFields = digestFieldsWritten.Split('|');
    string contentDigest = digestFields[0];
    string reprDigest = digestFields[1];
    string digestSent = contentDigest.Length > 0 ? $"Content-Digest {contentDigest}" : $"Repr-Digest {reprDigest}";

    bool hasNoDigest = contentDigest.Length == 0 && reprDigest.Length == 0;
    if (hasNoDigest)
    {
        return "none sent, nothing checked";
    }

    bool isAnAlgorithmCurlChecks = digestSent.Contains(" sha-256=") || digestSent.Contains(" sha-512=");
    if (isAnAlgorithmCurlChecks)
    {
        return $"checked, {digestSent}";
    }

    return $"not checked, {digestSent}";
}

static string[] SplitLines(string text) =>
    text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);

static string StateOf(string file) => File.Exists(file) ? "written" : "missing";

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

// curl-mcp's curl tool takes curl's own command line and answers exitCode, standardOutput,
// standardError and, when curl exits nonzero, failure with its kind.
static async Task<CurlAnswer> RunCurlAsync(McpClient curl, List<string> commandLine)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    using JsonDocument answer = JsonDocument.Parse(ReadAnswerText(result));
    JsonElement root = answer.RootElement;
    string failureKind = root.TryGetProperty("failure", out JsonElement failure) && failure.ValueKind == JsonValueKind.Object
        ? failure.GetProperty("kind").GetString()!
        : "none";
    return new CurlAnswer(
        root.GetProperty("exitCode").GetInt32(),
        root.GetProperty("standardOutput").GetProperty("content").GetString()!,
        root.GetProperty("standardError").GetProperty("content").GetString()!,
        failureKind,
        result.IsError is true);
}

static string ReadAnswerText(CallToolResult result) =>
    result.Content.OfType<TextContentBlock>().Single().Text;

record CurlAnswer(int ExitCode, string StandardOutput, string StandardError, string FailureKind, bool IsError);
