// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches only from a server whose certificate a Certificate Transparency log signed:
// surl-mcp serves two chains, one whose leaf carries an SCT and one whose leaf does not, and
// curl-mcp's curl tool fetches with --require-sct naming the log list.
// Run: dotnet run program.cs -- <scenario>
//   logged               --require-sct log-list.json, the server whose leaf carries the SCT
//   unlogged             the same, the server whose leaf carries none
//   without-require-sct  no --require-sct, the server whose leaf carries none
//   other-log            --require-sct other-log-list.json, the server whose leaf carries the SCT
//   insecure             -k and --require-sct, the server whose leaf carries none
//   list-missing         --require-sct naming a list that is not there
//   list-not-json        --require-sct naming a file that is not a log list
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];

// Both hosts are confined to this folder, which holds the chains, the keys and the log lists.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

bool shouldUseLoggedServer = scenario is "logged" or "other-log" or "list-missing" or "list-not-json";
string chainFile = shouldUseLoggedServer ? "logged.pem" : "unlogged.pem";
int port = await StartHttpsServerAsync(surl, chainFile);

List<string> curlArguments = CurlArgumentsFor(scenario, $"https://127.0.0.1:{port}/hello.txt");
CallToolResult fetched = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
JsonElement answer = JsonDocument.Parse(TextOf(fetched)).RootElement;

int exitCode = answer.GetProperty("exitCode").GetInt32();
string standardOutput = ContentOf(answer, "standardOutput");
Console.WriteLine($"exit code: {exitCode}");
if (exitCode == 0)
{
    Console.Write(standardOutput);
}
else
{
    // The first line of curl's message says why; the lines after it are general advice.
    string reason = ContentOf(answer, "standardError").Split('\n')[0].TrimEnd();
    Console.WriteLine(reason);
    Console.WriteLine(standardOutput.Length == 0 ? "standard output: empty" : "standard output: not empty");
}
Console.WriteLine(fetched.IsError == true ? "tool error: yes" : "tool error: no");
return 0;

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

// An HTTPS server on a free port that sends the chain in chainFile, the leaf first, and serves
// hello.txt from memory. The certificate options go in arguments, in surl's own words.
static async Task<int> StartHttpsServerAsync(McpClient surl, string chainFile)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "https://127.0.0.1:0" },
        ["arguments"] = new[] { "--cert", chainFile, "--key", "leaf.key" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    string boundUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
    return new Uri(boundUrl).Port;
}

// --ssl-no-revoke is for Windows, whose TLS library wants a revocation check once there is a chain.
static List<string> CurlArgumentsFor(string scenario, string url)
{
    List<string> trustTheRoot = ["-sS", "--ssl-no-revoke", "--cacert", "root.pem"];
    return scenario switch
    {
        "without-require-sct" => [.. trustTheRoot, url],
        "other-log" => [.. trustTheRoot, "--require-sct", "other-log-list.json", url],
        "insecure" => ["-sS", "-k", "--require-sct", "log-list.json", url],
        "list-missing" => [.. trustTheRoot, "--require-sct", "no-such-list.json", url],
        "list-not-json" => [.. trustTheRoot, "--require-sct", "not-a-list.json", url],
        _ => [.. trustTheRoot, "--require-sct", "log-list.json", url],
    };
}

static string ContentOf(JsonElement curlRun, string stream) =>
    curlRun.GetProperty(stream).GetProperty("content").GetString()!;

static string TextOf(CallToolResult result) =>
    result.Content.OfType<TextContentBlock>().Single().Text;
