// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent layers a base set of surl options, a set for one test and a last set of overrides, and starts a surl-mcp
// server from them. surl-mcp takes no config file, so each layer is a list of arguments, as a file's lines would be.
// Run: dotnet run split.cs [-- SCENARIO]
//   both (the default), second-account, login-needed, later-layer-wins, under-the-limit, ftp-limit, ftp-same-store,
//   order-matters, override-after-wins, override-before-loses, no-allow-after, config-refused, typo
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "both";

string workingFolder = Directory.GetCurrentDirectory();
File.WriteAllText("up.txt", "0123456789abcdefghij\n");
File.WriteAllText("mid.txt", "1234567\n");

// Both hosts start at once: each takes seconds to come up on a loaded machine.
Task<McpClient> surlStarting = StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
Task<McpClient> curlStarting = StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);
await using McpClient surl = await surlStarting;
await using McpClient curl = await curlStarting;

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0", "ftp://127.0.0.1:0" },
    ["arguments"] = LayerArguments(scenario),
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "from the store\n" },
});

// A refused layer is a tool error with surl's own words; nothing listens.
if (started.IsError == true)
{
    string message = started.Content.OfType<TextContentBlock>().First().Text;
    Console.WriteLine("tool error: " + FindRefusedOptionLine(message));
    return 0;
}

JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string httpUrl = server.GetProperty("bound_urls")[0].GetString()!;
string ftpUrl = server.GetProperty("bound_urls")[1].GetString()!;
string uploadName = scenario + ".txt";

switch (scenario)
{
    case "both":
        Console.WriteLine($"tester: {await RunCurlAsync("-s", "-S", "-u", "tester:secret", httpUrl + "hello.txt")}");
        break;
    case "second-account":
        Console.WriteLine($"second: {await RunCurlAsync("-s", "-S", "-u", "second:pw", httpUrl + "hello.txt")}");
        break;
    case "login-needed":
        Console.WriteLine($"no login: {await RunCurlAsync("-s", "-o", "copy.txt", "-w", "%{http_code}", httpUrl + "hello.txt")}");
        break;
    case "later-layer-wins" or "order-matters":
        Console.WriteLine($"21 bytes: {await UploadOverHttpAsync("up.txt")}");
        break;
    case "under-the-limit" or "override-after-wins" or "override-before-loses" or "no-allow-after":
        Console.WriteLine($"8 bytes: {await UploadOverHttpAsync("mid.txt")}");
        break;
    case "ftp-limit":
        Console.WriteLine($"ftp: {await UploadOverFtpAsync("up.txt")}");
        break;
    case "ftp-same-store":
        Console.WriteLine($"ftp: {await UploadOverFtpAsync("mid.txt")}");
        Console.Write($"the store holds: {await ReadFromStoreAsync("/" + uploadName)}");
        break;
}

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

// The layers: what every test shares, what this test changes, and what the agent decides last.
static string[] LayerArguments(string scenario)
{
    string[] baseLayer = ["--user", "tester:secret", "--allow-plaintext-auth", "--allow-uploads", "--max-filesize", "100"];
    string[] testLayer = ["--max-filesize", "10", "--user", "second:pw"];
    string[] lastLayer = scenario switch
    {
        "override-after-wins" or "override-before-loses" => ["--max-filesize", "5"],
        "no-allow-after" => ["--no-allow-uploads"],
        "config-refused" => ["-K", "base.conf"],
        "typo" => ["--max-filesise", "20"],
        _ => [],
    };
    return scenario switch
    {
        "order-matters" => [.. testLayer, .. baseLayer],
        "override-before-loses" => [.. lastLayer, .. baseLayer, .. testLayer],
        _ => [.. baseLayer, .. testLayer, .. lastLayer],
    };
}

// The line of surl's message that names the option it refused.
static string FindRefusedOptionLine(string message)
{
    string refusedLine = message
        .Split('\n')
        .First(line => line.Contains("-K") || line.Contains("--max-filesise"));
    return refusedLine.Trim();
}

// An HTTP PUT as tester: the status the server answered.
async Task<string> UploadOverHttpAsync(string file) =>
    await RunCurlAsync("-s", "-S", "-u", "tester:secret", "-T", file, "-o", "copy.txt", "-w", "%{http_code}", httpUrl + uploadName);

// An FTP upload as tester: empty when it worked, else the exit code.
async Task<string> UploadOverFtpAsync(string file) =>
    await RunCurlAsync("-s", "-S", "-u", "tester:secret", "-T", file, ftpUrl + uploadName);

// surl-mcp's read_file: the text of a file in the server's store.
async Task<string> ReadFromStoreAsync(string path)
{
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = path,
    });
    return read.StructuredContent!.Value.GetProperty("text").GetString()!;
}

// curl-mcp's curl tool: the file's text or the status code when it succeeded, else the exit code.
async Task<string> RunCurlAsync(params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    if (exitCode != 0)
    {
        return $"exit code {exitCode}";
    }

    return answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!.TrimEnd();
}
