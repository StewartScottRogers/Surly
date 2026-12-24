// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs a surl server that wants a Privacy Pass token for /private/ and issues the tokens
// too, checks a client against it, and asks the server for a token of its own.
// Run: dotnet run program.cs [-- <case>]
//   (none)         a client that answers the challenge
//   no-token       a client that does not, and a path that is not guarded
//   minted         a token surl-mcp makes with no request, sent twice
//   record         what the server did for one fetch, step by step
//   closed-issuer  an issuer that wants a login for its token requests
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string testCase = args.Length > 0 ? args[0] : "fetch";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

string[] guarded = ["--privacy-pass-issuer", "--require-private-token", "/private/"];
// Asking for a token is a POST with no login, which surl takes only with --allow-anonymous.
bool isIssuerOpen = testCase != "closed-issuer";
string[] surlArguments = isIssuerOpen ? [.. guarded, "--allow-anonymous"] : guarded;
(string serverId, string url) = await StartServerAsync("http://127.0.0.1:0", surlArguments);
string guardedFile = $"{url}private/report.txt";

switch (testCase)
{
    case "fetch":
    case "closed-issuer":
        Console.WriteLine(await RunCurlAsync("-sS", "-f", "--privacy-pass", url, guardedFile));
        break;
    case "no-token":
        Console.WriteLine($"guarded: {await RunCurlAsync("-sS", "-f", guardedFile)}");
        Console.WriteLine($"not guarded: {await RunCurlAsync("-sS", "-f", $"{url}hello.txt")}");
        break;
    case "minted":
        await SendAMintedTokenTwiceAsync();
        break;
    case "record":
        await RunCurlAsync("-sS", "-f", "--privacy-pass", url, guardedFile);
        await PrintWhatTheServerDidAsync();
        break;
}

return 0;

// The privacy_pass store signs a token for one path and one host, so a client that cannot ask an
// issuer can still be tested.
async Task SendAMintedTokenTwiceAsync()
{
    JsonElement minted = await RunStoreOperationAsync(serverId, "privacy_pass", "mint_token", new Dictionary<string, object?>
    {
        ["path"] = "/private/report.txt",
        ["host"] = new Uri(url).Authority,
    });
    string authorization = $"Authorization: {minted.GetProperty("authorization").GetString()}";
    Console.WriteLine($"first time: {await RunCurlAsync("-sS", "-f", "-H", authorization, guardedFile)}");
    Console.WriteLine($"second time: {await RunCurlAsync("-sS", "-f", "-H", authorization, guardedFile)}");
}

async Task PrintWhatTheServerDidAsync()
{
    foreach (JsonElement step in await GetEventsAsync(serverId, "privacy_pass"))
    {
        string path = step.GetProperty("path").GetString()!;
        string action = step.GetProperty("action").GetString()!;
        Console.WriteLine($"{path}: {action}");
    }
}

// surl-mcp's start_server takes surl's own options in arguments and the files in memory.
async Task<(string Id, string Url)> StartServerAsync(string listenUrl, string[] surlArguments)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { listenUrl },
        ["arguments"] = surlArguments,
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n", ["private/report.txt"] = "the report\n" },
    });
    JsonElement server = started.StructuredContent!.Value;
    return (server.GetProperty("server_id").GetString()!, server.GetProperty("bound_urls")[0].GetString()!);
}

async Task<JsonElement> RunStoreOperationAsync(string serverId, string store, string operation, Dictionary<string, object?>? operationArguments = null)
{
    CallToolResult answer = await surl.CallToolAsync("run_store_operation", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["store"] = store,
        ["operation"] = operation,
        ["arguments"] = operationArguments ?? [],
    });
    return answer.StructuredContent!.Value.GetProperty("result");
}

async Task<JsonElement[]> GetEventsAsync(string serverId, string kind)
{
    CallToolResult answer = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { kind },
    });
    return [.. answer.StructuredContent!.Value.GetProperty("events").EnumerateArray()];
}

// curl-mcp's curl tool takes curl's own command line; a nonzero exit code is a tool error.
async Task<CurlAnswer> RunCurlAsync(params string[] commandLine)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    return new CurlAnswer(
        answer.RootElement.GetProperty("exitCode").GetInt32(),
        ReadStreamText(answer.RootElement, "standardOutput"),
        ReadStreamText(answer.RootElement, "standardError"));
}

static string ReadStreamText(JsonElement answer, string streamName) =>
    answer.TryGetProperty(streamName, out JsonElement stream) && stream.ValueKind == JsonValueKind.Object
        ? stream.GetProperty("content").GetString() ?? ""
        : "";

async Task<McpClient> StartHostAsync(string command, string rootVariable) =>
    await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    }));

record CurlAnswer(int ExitCode, string StandardOutput, string StandardError)
{
    // One line for the agent: the exit code, then what curl wrote or the first line of what it said was wrong.
    public override string ToString() =>
        $"exit {ExitCode}, {(ExitCode == 0 ? StandardOutput : StandardError).Split('\n')[0].TrimEnd()}";
}
