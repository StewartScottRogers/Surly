// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent saves files from a server surl-mcp started into folders inside CURL_MCP_ROOT,
// through curl-mcp's curl tool, over the official MCP SDK.
// Run: dotnet run save.cs -- <case>
//   save          --create-dirs --output-dir downloads, -o one name, -O the other (the default)
//   outside-dir   --output-dir ..
//   outside-o     -o ../guide.txt
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "save";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

string serverUrl = await StartServerAsync(surl);

string[] curlArguments = CurlArgumentsFor(scenario, serverUrl);
CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });

JsonElement answer = ReadJsonAnswer(result);
ReportAnswer(answer);

if (scenario == "save")
{
    ShowSavedFiles();
}

bool isToolError = result.IsError == true;
Console.WriteLine($"tool error: {(isToolError ? "yes" : "no")}");
return isToolError ? 1 : 0;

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

// A server on a free port with two files in memory.
static async Task<string> StartServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string>
        {
            ["docs/guide.txt"] = "the guide\n",
            ["reports/2026/summary.txt"] = "the summary\n",
        },
    });
    return started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
}

// curl's arguments, one item each; -w names each file written.
static string[] CurlArgumentsFor(string scenario, string serverUrl)
{
    string guideUrl = serverUrl + "docs/guide.txt";
    string summaryUrl = serverUrl + "reports/2026/summary.txt";
    return scenario switch
    {
        "outside-dir" => ["-s", "--output-dir", "..", "-O", guideUrl],
        "outside-o" => ["-s", "-o", "../guide.txt", guideUrl],
        _ => ["-s", "--create-dirs", "--output-dir", "downloads", "-w", "%{filename_effective}\n",
              "-o", "handbook.txt", guideUrl, "-O", summaryUrl],
    };
}

// curl-mcp answers in text, as JSON.
static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

// The streams are null when curl never ran.
static void ReportAnswer(JsonElement answer)
{
    Console.WriteLine($"exitCode: {answer.GetProperty("exitCode").GetRawText()}");

    JsonElement standardOutput = answer.GetProperty("standardOutput");
    bool didCurlRun = standardOutput.ValueKind != JsonValueKind.Null;
    Console.Write(didCurlRun ? standardOutput.GetProperty("content").GetString() : "standardOutput: null\n");

    JsonElement failure = answer.GetProperty("failure");
    if (failure.ValueKind == JsonValueKind.Null)
    {
        return;
    }

    Console.WriteLine($"failure: {failure.GetProperty("kind")}");
    Console.WriteLine(failure.GetProperty("text"));
}

// What the save landed on disk, read back from the root.
static void ShowSavedFiles()
{
    foreach (string file in new[] { "downloads/handbook.txt", "downloads/summary.txt" })
    {
        Console.Write($"{file} holds: {File.ReadAllText(file)}");
    }
}
