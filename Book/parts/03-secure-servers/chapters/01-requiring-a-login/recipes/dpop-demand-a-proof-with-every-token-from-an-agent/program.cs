// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs a surl server that takes a token only with proof of its key (DPoP), checks a client
// against it and asks the server why it refused. server.pem, server.key, client.pem and thief.pem
// are in the folder.
// Run: dotnet run program.cs [-- <case>]
//   (none)    a token asked for and used with one key
//   refusals  a client without a proof, and a copied token with another key
//   record    what the server decided about each of those requests
//   nonce     a server that demands a nonce of its own in every proof
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string testCase = args.Length > 0 ? args[0] : "fetch";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

string[] dpopServer = ["--cert", "server.pem", "--key", "server.key", "--dpop-required"];
// The account makes surl ask for a login, and --auth leaves a token as the only one.
string[] tokenIssuer = [.. dpopServer, "--oauth2-client", "app:s3cret", "--user", "admin:s3cret", "--auth", "bearer"];

switch (testCase)
{
    case "fetch":
        (_, string issuerUrl) = await StartServerAsync("https://127.0.0.1:0", tokenIssuer);
        Console.WriteLine(await GetATokenAndFetchAsync(issuerUrl, "--dpop", "client.pem"));
        break;
    case "refusals":
        await TryWhatMustFailAsync();
        break;
    case "record":
        string testedServer = await TryWhatMustFailAsync();
        await PrintWhatTheServerDecidedAsync(testedServer);
        break;
    case "nonce":
        (string nonceServer, string nonceUrl) = await StartServerAsync(
            "https://127.0.0.1:0", [.. dpopServer, "--dpop-nonce", "--user", ":t0ken"]);
        Console.WriteLine(await RunCurlAsync(
            "-sS", "--cacert", "server.pem", "--dpop", "client.pem", "--oauth2-bearer", "t0ken", $"{nonceUrl}hello.txt"));
        await PrintWhatTheServerDecidedAsync(nonceServer);
        break;
}

return 0;

// A client with no proof, then the client's own token in the hands of somebody with another key.
async Task<string> TryWhatMustFailAsync()
{
    (string serverId, string url) = await StartServerAsync("https://127.0.0.1:0", tokenIssuer);
    Console.WriteLine($"no proof: {await GetATokenAndFetchAsync(url)}");

    CurlAnswer tokenAnswer = await RunCurlAsync(
        "-sS", "--cacert", "server.pem", "--dpop", "client.pem",
        "-d", "grant_type=client_credentials&client_id=app&client_secret=s3cret", $"{url}oauth2/token");
    using JsonDocument issued = JsonDocument.Parse(tokenAnswer.StandardOutput);
    string copiedToken = issued.RootElement.GetProperty("access_token").GetString()!;
    CurlAnswer theft = await RunCurlAsync(
        "-sS", "-f", "--cacert", "server.pem", "--dpop", "thief.pem", "--oauth2-bearer", copiedToken, $"{url}hello.txt");
    Console.WriteLine($"copied token, another key: {theft}");
    return serverId;
}

// The client under test. An empty token cache name makes it ask for a token on every call.
async Task<CurlAnswer> GetATokenAndFetchAsync(string url, params string[] proofArguments) =>
    await RunCurlAsync(
    [
        "-sS", "-f", "--cacert", "server.pem", .. proofArguments,
        "--oauth2-client-credentials", $"{url}oauth2/token",
        "--oauth2-client-id", "app",
        "--oauth2-client-secret", "s3cret",
        "--oauth2-token-cache", "",
        $"{url}hello.txt",
    ]);

async Task PrintWhatTheServerDecidedAsync(string serverId)
{
    foreach (JsonElement decision in await GetEventsAsync(serverId, "dpop"))
    {
        string path = decision.GetProperty("path").GetString()!;
        string action = decision.GetProperty("action").GetString()!;
        string reason = decision.GetProperty("reason").GetString()!;
        Console.WriteLine($"server, {path}: {action} {reason}".TrimEnd());
    }
}

// surl-mcp's start_server takes surl's own options in arguments and the files in memory.
async Task<(string Id, string Url)> StartServerAsync(string listenUrl, string[] surlArguments)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { listenUrl },
        ["arguments"] = surlArguments,
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from the API\n" },
    });
    JsonElement server = started.StructuredContent!.Value;
    return (server.GetProperty("server_id").GetString()!, server.GetProperty("bound_urls")[0].GetString()!);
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
