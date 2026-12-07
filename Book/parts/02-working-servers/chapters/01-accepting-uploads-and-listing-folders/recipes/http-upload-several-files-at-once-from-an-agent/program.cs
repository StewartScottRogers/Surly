// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent uploads three files in one curl-mcp call and checks them with surl-mcp's list_files.
// Run: dotnet run program.cs -- <case>
//   upload          -T a.txt, b.txt and c.txt to /reports/, logged in, then list_files /reports (the default)
//   no-login        the same call with no login
//   missing-file    the middle file is not in the folder
//   outside-root    the middle file is outside CURL_MCP_ROOT
//   glob            one -T "{a,b,c}.txt", as on the console
//   glob-outside    one -T "{a,../b}.txt", a glob with a name outside CURL_MCP_ROOT
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string caseName = args.Length > 0 ? args[0] : "upload";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: an account, uploads on, and a report already in /reports, in memory.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--user", "alice:s3cret", "--allow-uploads" },
    ["files"] = new Dictionary<string, string> { ["reports/old.txt"] = "from last week\n" },
});
JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;

// curl-mcp: one call, one curl command line, an -T and a URL for each file. No shell is involved.
List<string> curlArguments = BuildCurlArguments(caseName, serverUrl);
CallToolResult sent = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
bool wasToolError = sent.IsError is true;

using JsonDocument answer = JsonDocument.Parse(sent.Content.OfType<TextContentBlock>().Single().Text);
PrintCurlAnswer(answer.RootElement);
string toolError = wasToolError ? "yes" : "no";
Console.WriteLine($"curl tool error: {toolError}");

// surl-mcp: what the server's store holds in /reports now, read without a request.
CallToolResult listed = await surl.CallToolAsync("list_files", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["path"] = "/reports",
});
IEnumerable<string> entryDescriptions = listed.StructuredContent!.Value
    .GetProperty("entries")
    .EnumerateArray()
    .Select(entry => $"{entry.GetProperty("name").GetString()} ({entry.GetProperty("byte_count")} bytes)");
Console.WriteLine($"/reports: {string.Join(", ", entryDescriptions)}");
return wasToolError ? 1 : 0;

static string[] LocalFilesFor(string caseName) => caseName switch
{
    "missing-file" => ["a.txt", "missing.txt", "c.txt"],
    "outside-root" => ["a.txt", "../b.txt", "c.txt"],
    "glob" => ["{a,b,c}.txt"],
    "glob-outside" => ["{a,../b}.txt"],
    _ => ["a.txt", "b.txt", "c.txt"],
};

static List<string> BuildCurlArguments(string caseName, string serverUrl)
{
    var curlArguments = new List<string> { "-s", "-w", "%{http_code} %{url.path}\n" };
    bool shouldLogIn = caseName != "no-login";
    if (shouldLogIn)
    {
        curlArguments.AddRange(["--digest", "-u", "alice:s3cret"]);
    }

    foreach (string localFile in LocalFilesFor(caseName))
    {
        curlArguments.AddRange(["-T", localFile, serverUrl + "reports/"]);
    }

    return curlArguments;
}

// The curl tool's answer: the exit code, curl's own output if any, and the first line of any failure.
static void PrintCurlAnswer(JsonElement answer)
{
    Console.WriteLine($"exitCode: {answer.GetProperty("exitCode").GetRawText()}");

    JsonElement standardOutput = answer.GetProperty("standardOutput");
    if (standardOutput.ValueKind is JsonValueKind.Object)
    {
        string content = standardOutput.GetProperty("content").GetString()!;
        Console.Write(content.Replace("\r\n", "\n"));
    }

    JsonElement failure = answer.GetProperty("failure");
    if (failure.ValueKind is JsonValueKind.Object)
    {
        string failureText = failure.GetProperty("text").GetString()!;
        string firstLine = failureText.Split('\n')[0].TrimEnd('\r');
        Console.WriteLine($"failure: {firstLine}");
    }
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
