// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Before a run, an agent asks curl-mcp's version tool which protocols and features this curl has,
// runs each test whose needs it meets against a surl-mcp server, and skips the rest, saying why.
// Run: dotnet run run-what-it-can.cs [-- all|missing-file|needs=<feature>]
//   all              every test as written (the default)
//   missing-file     the page test's server lacks its file, so that test fails
//   needs=<feature>  the IPv6 test needs this feature instead of IPv6
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "all";
const string NeedsPrefix = "needs=";
string ipv6TestFeature = scenario.StartsWith(NeedsPrefix) ? scenario[NeedsPrefix.Length..] : "IPv6";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// What this curl has: version answers in text, as JSON.
CallToolResult versionResult = await curl.CallToolAsync("version", new Dictionary<string, object?>());
JsonElement version = ReadTextAsJson(versionResult);
HashSet<string> protocols = version.GetProperty("protocols")
    .EnumerateArray()
    .Concat(version.GetProperty("extendedProtocols").EnumerateArray())
    .Select(protocol => protocol.GetString()!)
    .ToHashSet();
HashSet<string> features = version.GetProperty("features")
    .EnumerateArray()
    .Select(feature => feature.GetString()!)
    .ToHashSet();
Console.WriteLine($"curl {version.GetProperty("version")}: {protocols.Count} protocols, {features.Count} features");

// The tests: a name, the scheme it fetches, the feature it needs (if any), where surl listens,
// the file it serves, the path fetched and the text the answer must hold.
(string Name, string Scheme, string? Feature, string Listen, string File, string Fetch, string Expect)[] tests =
[
    ("page", "http", null, "http://127.0.0.1:0", "hello.txt", "hello.txt", "hello"),
    ("page over IPv6", "http", ipv6TestFeature, "http://[::1]:0", "hello.txt", "hello.txt", "hello"),
    ("definition", "dict", null, "dict://127.0.0.1:0", "surl", "d:surl", "a server"),
    ("block", "tftp", null, "tftp://127.0.0.1:0", "hello.txt", "hello.txt", "hello"),
    ("stream", "rtmp", null, "rtmp://127.0.0.1:0", "clip", "clip", ""),
];

int failedCount = 0;
foreach (var test in tests)
{
    string? missingNeed = MissingNeed(test.Scheme, test.Feature);
    if (missingNeed is not null)
    {
        Console.WriteLine($"skip {test.Name}: curl has no {missingNeed}");
        continue;
    }

    bool hasPassed = await RunTestAsync(test.Name, test.Listen, test.File, test.Fetch, test.Expect);
    if (!hasPassed)
    {
        failedCount++;
    }
}

await PrintTheServersSurlStartedAsync();

return failedCount == 0 ? 0 : 1;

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

// What this curl cannot do for a test: its scheme first, then the feature it needs; null if nothing.
string? MissingNeed(string scheme, string? feature)
{
    if (!protocols.Contains(scheme))
    {
        return scheme;
    }

    bool isFeatureMissing = feature is not null && !features.Contains(feature);
    return isFeatureMissing ? feature : null;
}

// Run one test: a server holding the test's file (or, for missing-file, not), then one transfer.
async Task<bool> RunTestAsync(string name, string listenUrl, string fileName, string fetchPath, string expectedText)
{
    string fileContent = fileName == "surl" ? "a server that answers curl\n" : "hello\n";
    bool isFileLeftOut = scenario == "missing-file" && name == "page";
    Dictionary<string, string> files = isFileLeftOut
        ? new Dictionary<string, string>()
        : new Dictionary<string, string> { [fileName] = fileContent };

    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { listenUrl },
        ["files"] = files,
    });
    string boundUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;

    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = boundUrl + fetchPath });
    JsonElement answer = ReadTextAsJson(fetched);
    string body = answer.GetProperty("body").GetProperty("content").GetString() ?? "";

    bool hasPassed = fetched.IsError is not true
        && HasSuccessStatus(answer)
        && body.Contains(expectedText);
    string verdict = hasPassed ? "pass" : "FAIL";
    Console.WriteLine($"{verdict} {name}: status {answer.GetProperty("statusCode")}");
    return hasPassed;
}

// What surl recorded: the servers this host started, one per test that ran, and their exchanges.
async Task PrintTheServersSurlStartedAsync()
{
    CallToolResult listed = await surl.CallToolAsync("list_servers", new Dictionary<string, object?>());
    JsonElement servers = listed.StructuredContent!.Value;
    foreach (JsonElement server in servers.GetProperty("servers").EnumerateArray())
    {
        Console.WriteLine($"server {server.GetProperty("listen_urls")[0]}: {server.GetProperty("exchange_count")} exchange(s)");
    }
}

bool HasSuccessStatus(JsonElement answer)
{
    return answer.GetProperty("statusCode").GetInt32() is 0 or 200;
}

JsonElement ReadTextAsJson(CallToolResult result)
{
    string text = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(text).RootElement;
}
