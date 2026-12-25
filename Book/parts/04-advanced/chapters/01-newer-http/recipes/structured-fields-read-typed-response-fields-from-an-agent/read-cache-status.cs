// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent asks curl-mcp's curl tool for a response's Structured Fields, typed by
// --structured-fields, and decides from Cache-Status whether the response came from a cache.
// The site is a server surl-mcp starts, whose --add-header arguments add the fields to its answers.
// Run: dotnet run read-cache-status.cs -- <case>
//   decide          read Cache-Status of /page.txt, typed, and decide
//   every-field     read every known Structured Field of /page.txt
//   two-caches      read a Cache-Status that two caches wrote, and decide
//   broken          read a response whose Priority does not parse
//   no-field        read a response that has no Cache-Status
//   without-option  ask for Cache-Status without --structured-fields
//   transfer        fetch /page.txt with curl-mcp's transfer tool instead
//   none            read the fields of a page the server sends with none
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement site = await StartSiteAsync(surl);
string serverId = site.GetProperty("server_id").GetString()!;
string siteUrl = site.GetProperty("bound_urls")[0].GetString()!.TrimEnd('/');

bool isError = scenario switch
{
    "decide" => await ReadCacheStatusAndDecideAsync(curl, $"{siteUrl}/page.txt"),
    "every-field" => await ReadEveryFieldAsync(curl, $"{siteUrl}/page.txt"),
    "two-caches" => await ReadCacheStatusAndDecideAsync(curl, $"{siteUrl}/two-caches"),
    "broken" => await ReadEveryFieldAsync(curl, $"{siteUrl}/broken"),
    "no-field" => await ReadCacheStatusAndDecideAsync(curl, $"{siteUrl}/unstructured"),
    "without-option" => await ReadCacheStatusWithoutTheOptionAsync(curl, $"{siteUrl}/page.txt"),
    "transfer" => await FetchWithTransferAsync(curl, $"{siteUrl}/page.txt"),
    "none" => await ReadPageWithNoFieldAsync(surl, curl, serverId, $"{siteUrl}/plain.txt"),
    _ => throw new ArgumentException($"no such case: {scenario}"),
};

return isError ? 1 : 0;

// start_server takes surl's own options in arguments. Each --add-header names a path and a field, which
// surl adds to every answer for that path as written, whether it parses or not.
static async Task<JsonElement> StartSiteAsync(McpClient surl)
{
    string[] addedFields =
    [
        "/page.txt=Cache-Status: ExampleCache; hit; ttl=30",
        "/page.txt=Priority: u=1, i",
        "/two-caches=Cache-Status: ExampleCache; fwd=uri-miss; stored",
        "/two-caches=Cache-Status: OriginShield; hit; ttl=-5",
        "/broken=Priority: u=1.5.5",
        "/broken=Cache-Status: ExampleCache; hit",
        "/unstructured=Cache-Control: max-age=30",
    ];
    string[] pageNames = ["page.txt", "plain.txt", "two-caches", "broken", "unstructured"];
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = pageNames.ToDictionary(name => name, _ => "The page you asked for. Do not ask again.\n"),
        ["arguments"] = addedFields.SelectMany(field => new[] { "--add-header", field }).ToArray(),
    });
    return started.StructuredContent!.Value;
}

// The solution: one field, typed by curl, and the decision taken from its typed value.
static async Task<bool> ReadCacheStatusAndDecideAsync(McpClient curl, string url)
{
    CurlAnswer answer = await RunCurlAsync(curl,
        ["--structured-fields", "-s", "-o", "body.txt", "-w", "%{structured_field.cache-status}", url]);
    PrintAnswer(answer, "Cache-Status");
    Console.WriteLine($"served from a cache: {DecideFromCacheStatus(answer.StandardOutput)}");
    return answer.IsError;
}

static async Task<bool> ReadEveryFieldAsync(McpClient curl, string url)
{
    CurlAnswer answer = await RunCurlAsync(curl,
        ["--structured-fields", "-s", "-o", "body.txt", "-w", "%{structured_fields}", url]);
    Console.WriteLine($"exitCode {answer.ExitCode}");
    foreach (string fieldLine in SplitLines(answer.StandardOutput))
    {
        Console.WriteLine(fieldLine);
    }

    string cacheStatus = SplitLines(answer.StandardOutput)
        .Where(fieldLine => fieldLine.StartsWith("Cache-Status: ", StringComparison.Ordinal))
        .Select(fieldLine => fieldLine["Cache-Status: ".Length..])
        .FirstOrDefault("");
    Console.WriteLine($"served from a cache: {DecideFromCacheStatus(cacheStatus)}");
    return answer.IsError;
}

static async Task<bool> ReadCacheStatusWithoutTheOptionAsync(McpClient curl, string url)
{
    CurlAnswer answer = await RunCurlAsync(curl,
        ["-s", "-o", "body.txt", "-w", "%{structured_field.cache-status}", url]);
    PrintAnswer(answer, "Cache-Status");
    return answer.IsError;
}

// transfer answers the headers as the server wrote them, with no field for --structured-fields.
static async Task<bool> FetchWithTransferAsync(McpClient curl, string url)
{
    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = url });
    using JsonDocument answer = JsonDocument.Parse(ReadAnswerText(result));
    JsonElement root = answer.RootElement;
    string cacheStatus = root
        .GetProperty("headers")
        .EnumerateArray()
        .Where(header => header.GetProperty("name").GetString()!.Equals("Cache-Status", StringComparison.OrdinalIgnoreCase))
        .Select(header => header.GetProperty("value").GetString()!)
        .Single();
    IEnumerable<string> answerFieldNames = root.EnumerateObject().Select(property => property.Name);
    Console.WriteLine($"transfer: statusCode {root.GetProperty("statusCode")}");
    Console.WriteLine($"Cache-Status header: {cacheStatus}");
    Console.WriteLine($"fields of the answer: {string.Join(", ", answerFieldNames)}");
    return result.IsError is true;
}

// No --add-header names this page, so surl sends no Structured Field with it.
static async Task<bool> ReadPageWithNoFieldAsync(McpClient surl, McpClient curl, string serverId, string url)
{
    CurlAnswer answer = await RunCurlAsync(curl,
        ["--structured-fields", "-s", "-o", "body.txt", "-w", "[%{structured_fields}]", url]);
    Console.WriteLine($"from surl: exitCode {answer.ExitCode}, structured fields {answer.StandardOutput}");

    List<string> responseHeads = await ReadResponseHeadsAsync(surl, serverId, expectedCount: 1);
    int headsWithCacheStatus = responseHeads.Count(head => head.Contains("cache-status:", StringComparison.OrdinalIgnoreCase));
    Console.WriteLine($"surl's responses: {responseHeads.Count}, with Cache-Status: {headsWithCacheStatus}");
    Console.WriteLine($"served from a cache: {DecideFromCacheStatus("")}");
    return answer.IsError;
}

// curl has already checked the grammar and typed each value, so the agent reads the typed text:
// a member is a Token naming the cache, its parameters in brackets, and hit=Boolean true means
// that cache answered the request (RFC 9211). An empty value means curl found no valid field.
static string DecideFromCacheStatus(string typedCacheStatus)
{
    if (typedCacheStatus.Length == 0)
    {
        return "cannot tell, no Cache-Status";
    }

    string? cacheThatAnswered = Regex
        .Matches(typedCacheStatus, @"Token (?<cache>[^ ]+) \[(?<parameters>[^\]]*)\]")
        .Where(member => member.Groups["parameters"].Value.Split(", ").Contains("hit=Boolean true"))
        .Select(member => member.Groups["cache"].Value)
        .FirstOrDefault();
    bool wasServedFromACache = cacheThatAnswered is not null;
    return wasServedFromACache ? $"yes, by {cacheThatAnswered}" : "no";
}

static void PrintAnswer(CurlAnswer answer, string fieldName)
{
    Console.WriteLine($"exitCode {answer.ExitCode}");
    string typedValue = answer.StandardOutput.Length == 0 ? "(nothing)" : answer.StandardOutput;
    Console.WriteLine($"{fieldName}: {typedValue}");
    if (answer.StandardError.Length > 0)
    {
        Console.WriteLine($"standardError: {answer.StandardError.TrimEnd()}");
    }
}

static string[] SplitLines(string text) =>
    text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);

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

// curl-mcp's curl tool takes curl's own command line and answers exitCode, standardOutput
// and standardError.
static async Task<CurlAnswer> RunCurlAsync(McpClient curl, List<string> commandLine)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    using JsonDocument answer = JsonDocument.Parse(ReadAnswerText(result));
    JsonElement root = answer.RootElement;
    return new CurlAnswer(
        root.GetProperty("exitCode").GetInt32(),
        root.GetProperty("standardOutput").GetProperty("content").GetString()!,
        root.GetProperty("standardError").GetProperty("content").GetString()!,
        result.IsError is true);
}

// The head of every reply surl sent: get_exchanges, asked again until it holds the replies
// expected, since the server's record can trail curl by a moment. At most 10 s.
static async Task<List<string>> ReadResponseHeadsAsync(McpClient surl, string serverId, int expectedCount)
{
    List<string> responseHeads = [];
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["after_exchange_id"] = 0,
        });
        responseHeads = result.StructuredContent!.Value
            .GetProperty("exchanges")
            .EnumerateArray()
            .Select(exchange => exchange
                .GetProperty("chunks")
                .EnumerateArray()
                .Where(chunk => chunk.GetProperty("direction").GetString() == "sent")
                .Select(chunk => chunk.GetProperty("data").GetString()!)
                .FirstOrDefault())
            .OfType<string>()
            .Select(sentText => sentText.Split("\r\n\r\n")[0])
            .ToList();
        if (responseHeads.Count >= expectedCount)
        {
            return responseHeads;
        }

        await Task.Delay(100);
    }

    return responseHeads;
}

static string ReadAnswerText(CallToolResult result) =>
    result.Content.OfType<TextContentBlock>().Single().Text;

record CurlAnswer(int ExitCode, string StandardOutput, string StandardError, bool IsError);
