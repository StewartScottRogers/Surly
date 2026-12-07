// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs curl through curl-mcp's curl tool against a server surl-mcp started, and prints the answer.
// Run: dotnet run run-curl.cs -- <case>
//   fetch          curl -s URL/hello.txt (the default)
//   status         curl -s -w "%{http_code}" URL/missing.txt
//   fail           curl -f -s URL/missing.txt
//   show-error     curl -f -sS URL/missing.txt
//   write          curl -s -o hello.txt -w "%{http_code}" URL/hello.txt
//   outside-root   curl -s -o ../hello.txt URL/hello.txt
//   unknown        curl --no-such-option URL/hello.txt
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

string serverUrl = await StartHelloServerAsync(surl);

string[] curlArguments = CurlArgumentsFor(scenario, serverUrl);
CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });

// curl-mcp answers in text, as JSON. Each stream is null when curl never ran.
JsonElement answer = ReadJsonAnswer(result);
Console.WriteLine($"exitCode: {answer.GetProperty("exitCode").GetRawText()}");
PrintStream(answer, "standardOutput");
PrintStream(answer, "standardError");
PrintFailure(answer.GetProperty("failure"));

if (scenario == "write")
{
    Console.Write($"hello.txt holds: {File.ReadAllText("hello.txt")}");
}

// The exit code says whether the call was a tool error.
bool wasToolError = result.IsError == true;
Console.WriteLine($"tool error: {(wasToolError ? "yes" : "no")}");
return wasToolError ? 1 : 0;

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

// Something for curl to talk to: a server on a free port with one file in memory.
static async Task<string> StartHelloServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    return started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
}

// curl's arguments, one list item each, without the program name: no shell, no quoting.
static string[] CurlArgumentsFor(string scenario, string serverUrl) => scenario switch
{
    "status" => ["-s", "-w", "%{http_code}", serverUrl + "missing.txt"],
    "fail" => ["-f", "-s", serverUrl + "missing.txt"],
    "show-error" => ["-f", "-sS", serverUrl + "missing.txt"],
    "write" => ["-s", "-o", "hello.txt", "-w", "%{http_code}", serverUrl + "hello.txt"],
    "outside-root" => ["-s", "-o", "../hello.txt", serverUrl + "hello.txt"],
    "unknown" => ["--no-such-option", serverUrl + "hello.txt"],
    _ => ["-s", serverUrl + "hello.txt"],
};

static void PrintStream(JsonElement answer, string streamName)
{
    JsonElement stream = answer.GetProperty(streamName);
    bool didCurlRun = stream.ValueKind is not JsonValueKind.Null;
    string shownContent = didCurlRun ? stream.GetProperty("content").GetRawText() : "null";
    Console.WriteLine($"{streamName}: {shownContent}");
}

static void PrintFailure(JsonElement failure)
{
    if (failure.ValueKind is JsonValueKind.Null)
    {
        Console.WriteLine("failure: null");
        return;
    }

    Console.WriteLine($"failure: {failure.GetProperty("kind")}, exitCode {failure.GetProperty("exitCode").GetRawText()}");
    Console.WriteLine(failure.GetProperty("text"));
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
