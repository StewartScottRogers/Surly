// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent serves a file with surl-mcp and fetches it with curl-mcp, over the official MCP SDK.
// Run: dotnet run serve-and-fetch.cs -- <case>
//   fetch         start a server on port 0 and fetch hello.txt from the URL it bound (the default)
//   headers       the same fetch, showing one of the response headers
//   missing       fetch a path the server does not have
//   port-in-use   start a second server on the URL the first one bound
//   not-loopback  start a server on 0.0.0.0
//   file-url      ask transfer for a file: URL
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement server = await StartHelloServerAsync(surl);
string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;

CallToolResult lastResult = scenario switch
{
    "port-in-use" => await StartSecondServerAsync(surl, serverUrl),
    "not-loopback" => await StartSecondServerAsync(surl, "http://0.0.0.0:0"),
    _ => await FetchAndReportAsync(curl, scenario, server, serverUrl),
};

// The exit code says whether the last call was a tool error.
bool wasToolError = lastResult.IsError == true;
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

// surl-mcp: a server on a free port, holding one file in memory. It answers in structured content.
static async Task<JsonElement> StartHelloServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    return started.StructuredContent!.Value;
}

// A refused start carries surl's own exit code in structured content, and surl's message in text.
static async Task<CallToolResult> StartSecondServerAsync(McpClient surl, string listenUrl)
{
    CallToolResult result = await surl.CallToolAsync("start_server", new Dictionary<string, object?> { ["listen_urls"] = new[] { listenUrl } });
    if (result.StructuredContent is JsonElement refusal && refusal.TryGetProperty("exit_code", out JsonElement exitCode))
    {
        Console.WriteLine($"exit_code: {exitCode} ({refusal.GetProperty("exit_code_name")})");
    }

    Console.WriteLine(result.Content.OfType<TextContentBlock>().Single().Text);
    return result;
}

// curl-mcp: one request. It answers in text, as JSON.
static async Task<CallToolResult> FetchAndReportAsync(McpClient curl, string scenario, JsonElement server, string serverUrl)
{
    string targetUrl = TargetUrlFor(scenario, serverUrl);
    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = targetUrl });
    JsonElement answer = ReadJsonAnswer(result);
    JsonElement failure = answer.GetProperty("failure");
    if (scenario == "fetch")
    {
        Console.WriteLine($"listen_urls: {server.GetProperty("listen_urls")[0]}");
        Console.WriteLine($"bound_urls: {serverUrl}");
    }

    Console.WriteLine($"statusCode: {answer.GetProperty("statusCode").GetRawText()}");
    PrintOutcome(scenario, answer, failure);
    return result;
}

static string TargetUrlFor(string scenario, string serverUrl) => scenario switch
{
    "missing" => serverUrl + "missing.txt",
    "file-url" => "file:///etc/hosts",
    _ => serverUrl + "hello.txt",
};

static void PrintOutcome(string scenario, JsonElement answer, JsonElement failure)
{
    if (scenario == "headers")
    {
        PrintContentTypeHeader(answer);
        return;
    }

    if (failure.ValueKind is JsonValueKind.Null)
    {
        PrintBody(answer);
        return;
    }

    Console.WriteLine($"failure: {failure.GetProperty("kind")}");
    Console.WriteLine(failure.GetProperty("text"));
}

static void PrintContentTypeHeader(JsonElement answer)
{
    JsonElement header = answer.GetProperty("headers")
        .EnumerateArray()
        .First(candidate => candidate.GetProperty("name").GetString() == "Content-Type");
    Console.WriteLine($"{header.GetProperty("name")}: {header.GetProperty("value")}");
}

static void PrintBody(JsonElement answer)
{
    Console.WriteLine("failure: null");
    JsonElement body = answer.GetProperty("body");
    Console.WriteLine($"isBase64: {body.GetProperty("isBase64").GetRawText()}");
    Console.Write(body.GetProperty("content").GetString());
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
