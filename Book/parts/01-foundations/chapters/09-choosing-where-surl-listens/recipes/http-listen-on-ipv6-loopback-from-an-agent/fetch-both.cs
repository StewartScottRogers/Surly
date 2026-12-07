// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent serves a file on IPv4 and IPv6 loopback with surl-mcp and fetches it from each with curl-mcp.
// Run: dotnet run fetch-both.cs -- <case>
//   both         listen on 127.0.0.1 and [::1], fetch from each (the default)
//   v6-only      listen on [::1] only, then fetch from 127.0.0.1 at the same port
//   no-brackets  ask for a listen URL with the IPv6 address bare
//   any-address  ask for a listen URL on [::], every address
//   bare-client  fetch from an IPv6 URL written without brackets
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "both";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: the server, one listen URL for each address, holding one file in memory.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = ListenUrlsFor(scenario),
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
bool wasRefused = started.IsError == true;
if (wasRefused)
{
    PrintRefusal(started);
    Console.WriteLine("tool error: yes");
    return 1;
}

string[] boundUrls = started.StructuredContent!.Value
    .GetProperty("bound_urls")
    .EnumerateArray()
    .Select(boundUrl => boundUrl.GetString()!)
    .ToArray();
foreach (string boundUrl in boundUrls)
{
    Console.WriteLine($"bound {boundUrl}");
}

int failedFetches = 0;
foreach (string fileUrl in FileUrlsFor(scenario, boundUrls))
{
    bool wasFetched = await TryFetchAsync(curl, fileUrl);
    if (!wasFetched)
    {
        failedFetches++;
    }
}

return failedFetches == 0 ? 0 : 1;

static string[] ListenUrlsFor(string scenario) => scenario switch
{
    "v6-only" => ["http://[::1]:0"],
    "no-brackets" => ["http://::1:0"],
    "any-address" => ["http://[::]:0"],
    _ => ["http://127.0.0.1:0", "http://[::1]:0"],
};

static string[] FileUrlsFor(string scenario, string[] boundUrls)
{
    int firstPort = new Uri(boundUrls[0]).Port;
    return scenario switch
    {
        "v6-only" => [$"http://127.0.0.1:{firstPort}/hello.txt"],
        "bare-client" => [$"http://::1:{firstPort}/hello.txt"],
        _ => boundUrls.Select(boundUrl => boundUrl + "hello.txt").ToArray(),
    };
}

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

// A refusal: structured content with surl's exit code, or a text that says why.
static void PrintRefusal(CallToolResult started)
{
    if (started.StructuredContent is not JsonElement refusal)
    {
        return;
    }

    if (refusal.TryGetProperty("exit_code", out JsonElement exitCode))
    {
        Console.WriteLine($"exit_code: {exitCode} ({refusal.GetProperty("exit_code_name")})");
    }

    if (refusal.TryGetProperty("refused", out JsonElement reason))
    {
        Console.WriteLine($"refused: {reason}");
    }
}

// curl-mcp: one request. It answers in text, as JSON, with the address in info.primaryIp.
static async Task<bool> TryFetchAsync(McpClient curl, string fileUrl)
{
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = fileUrl });
    JsonElement answer = ReadJsonAnswer(fetched);
    JsonElement failure = answer.GetProperty("failure");
    if (failure.ValueKind is JsonValueKind.Null)
    {
        PrintFetchedFile(answer);
        return true;
    }

    Console.WriteLine(DescribeFailure(failure));
    Console.WriteLine($"tool error: {(fetched.IsError == true ? "yes" : "no")}");
    return false;
}

static void PrintFetchedFile(JsonElement answer)
{
    string body = answer.GetProperty("body").GetProperty("content").GetString()!.TrimEnd();
    string primaryIp = answer.GetProperty("info").GetProperty("primaryIp").GetString()!;
    Console.WriteLine($"{answer.GetProperty("statusCode")} {body} from {primaryIp}");
}

static string DescribeFailure(JsonElement failure)
{
    string kind = failure.GetProperty("kind").GetString()!;
    JsonElement exitCode = failure.GetProperty("exitCode");
    if (exitCode.ValueKind is JsonValueKind.Null)
    {
        return $"failure: {kind}: {failure.GetProperty("text").GetString()}";
    }

    return $"failure: {kind} {exitCode}";
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
