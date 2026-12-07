// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches a numbered series with one globbed command through curl-mcp's curl tool,
// from a server surl-mcp started, and reports the numbers that were missing.
// Run: dotnet run fetch-series.cs -- <case>
//   series      report-[1-12].csv into reports/, naming each missing one (the default)
//   fail-early  the same with --fail-early, which stops at the first missing one
//   hash        -o "reports/report-#1.csv" in place of -O and --output-dir
//   outside     -o "../report-#1.csv", a name that leaves the folder
//   transfer    the globbed URL given to transfer instead
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "series";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

string serverUrl = await StartSeriesServerAsync(surl);
string seriesUrl = serverUrl + "report-[1-12].csv";

// Start from an empty reports/, so that what is in it afterwards is this run's.
if (Directory.Exists("reports"))
{
    Directory.Delete("reports", recursive: true);
}

CallToolResult result;
JsonElement answer;
if (scenario == "transfer")
{
    result = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = seriesUrl });
    answer = ReadJsonAnswer(result);
    Console.WriteLine($"statusCode: {answer.GetProperty("statusCode").GetRawText()}");
}
else
{
    List<string> curlArguments = CurlArgumentsFor(scenario, seriesUrl);
    result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    answer = ReadJsonAnswer(result);
    Console.WriteLine($"exitCode: {answer.GetProperty("exitCode").GetRawText()}");

    bool didCurlRun = answer.GetProperty("standardOutput").ValueKind != JsonValueKind.Null;
    if (!didCurlRun)
    {
        Console.WriteLine(answer.GetProperty("failure").GetProperty("text").GetString());
        Console.WriteLine($"tool error: {YesOrNo(result.IsError == true)}");
        return 1;
    }

    ReportMissingAndSaved(answer);
}

JsonElement failure = answer.GetProperty("failure");
string failureKind = failure.ValueKind == JsonValueKind.Null ? "null" : failure.GetProperty("kind").GetString()!;
Console.WriteLine($"failure: {failureKind}");

bool isToolError = result.IsError == true;
Console.WriteLine($"tool error: {YesOrNo(isToolError)}");
return isToolError ? 1 : 0;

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

// The series on a free port, with two gaps: 4 and 9.
static async Task<string> StartSeriesServerAsync(McpClient surl)
{
    Dictionary<string, string> reportsByName = Enumerable.Range(1, 12)
        .Except([4, 9])
        .ToDictionary(number => $"report-{number}.csv", number => $"month,total\n{number},{number * 100}\n");
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = reportsByName,
    });
    return started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
}

// The default is curl -sf --create-dirs --output-dir reports -O -w "%{onerror}missing %{url.path}\n" URL.
static List<string> CurlArgumentsFor(string scenario, string seriesUrl)
{
    const string ReportEachMissing = "%{onerror}missing %{url.path}\n";
    List<string> curlArguments = scenario switch
    {
        "hash" => ["-sf", "--create-dirs", "-o", "reports/report-#1.csv", "-w", ReportEachMissing, seriesUrl],
        "outside" => ["-sf", "-o", "../report-#1.csv", seriesUrl],
        _ => ["-sf", "--create-dirs", "--output-dir", "reports", "-O", "-w", ReportEachMissing, seriesUrl],
    };

    if (scenario == "fail-early")
    {
        curlArguments.Insert(0, "--fail-early");
    }

    return curlArguments;
}

// The agent's report: one "missing" line per number that was not there.
static void ReportMissingAndSaved(JsonElement answer)
{
    string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString() ?? "";
    IEnumerable<string> missing = standardOutput
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.Trim()["missing ".Length..]);
    Console.WriteLine($"missing: {string.Join(", ", missing)}");

    int savedCount = Directory.Exists("reports") ? Directory.GetFiles("reports").Length : 0;
    Console.WriteLine($"saved: {savedCount}");
}

// curl-mcp answers in text, as JSON.
static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

static string YesOrNo(bool isTrue) => isTrue ? "yes" : "no";
