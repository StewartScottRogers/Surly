// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent diagnoses a failed fetch with surl-mcp and curl-mcp, over the official MCP SDK.
// Run: dotnet run diagnose.cs -- <case>
//   missing      fetch a path the server does not have, with transfer and with curl -f (the default)
//   up           fetch a path it has
//   stopped      stop the server with stop_server, then fetch from it
//   unresolved   fetch from a host name that does not resolve
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "missing";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: a server on a free port, holding one file in memory.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

if (scenario == "stopped")
{
    await StopServerAsync(surl, serverId);
}

string fileUrl = scenario switch
{
    "missing" => serverUrl + "missing.txt",
    "unresolved" => "http://no-such-host.invalid/hello.txt",
    _ => serverUrl + "hello.txt",
};

// curl-mcp: the same URL two ways.
await FetchWithTransferToolAsync(curl, fileUrl);
CallToolResult curlRun = await FetchWithCurlToolAsync(curl, fileUrl);

// The exit code says whether the last call was a tool error.
return curlRun.IsError == true ? 1 : 0;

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

static async Task StopServerAsync(McpClient surl, string serverId)
{
    var stopArguments = new Dictionary<string, object?> { ["server_id"] = serverId };
    CallToolResult stopped = await surl.CallToolAsync("stop_server", stopArguments);
    Console.WriteLine($"stop_server: tool error {YesOrNo(stopped.IsError == true)}");
}

// transfer answers in text, as JSON, with a failure that is null when it worked.
static async Task FetchWithTransferToolAsync(McpClient curl, string fileUrl)
{
    var transferArguments = new Dictionary<string, object?> { ["url"] = fileUrl };
    CallToolResult transfer = await curl.CallToolAsync("transfer", transferArguments);
    JsonElement answer = ReadJsonAnswer(transfer);

    JsonElement failure = answer.GetProperty("failure");
    bool hasFailed = failure.ValueKind is not JsonValueKind.Null;
    string failureKind = hasFailed ? failure.GetProperty("kind").GetString()! : "null";
    string statusCode = answer.GetProperty("statusCode").GetRawText();
    Console.WriteLine($"transfer: statusCode {statusCode}, failure {failureKind}, tool error {YesOrNo(transfer.IsError == true)}");
}

// The curl tool runs a command line. -f makes an error status a failure, -w prints what curl knew.
static async Task<CallToolResult> FetchWithCurlToolAsync(McpClient curl, string fileUrl)
{
    CallToolResult curlRun = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-f", "-w", "%{http_code} %{exitcode}", fileUrl },
    });
    JsonElement answer = ReadJsonAnswer(curlRun);

    string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string writeOutLine = standardOutput
        .Trim()
        .Split('\n')
        .Last()
        .Trim();
    Console.WriteLine($"curl -f: exitCode {answer.GetProperty("exitCode")}, -w [{writeOutLine}], tool error {YesOrNo(curlRun.IsError == true)}");

    JsonElement failure = answer.GetProperty("failure");
    if (failure.ValueKind is JsonValueKind.Null)
    {
        return curlRun;
    }

    string failureText = failure.GetProperty("text").GetString()!.Replace("\r", "");
    Console.WriteLine($"failure: {failureText}");
    return curlRun;
}

static string YesOrNo(bool answer) => answer ? "yes" : "no";

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
