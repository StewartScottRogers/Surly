// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent serves fifty files from surl-mcp with four connections allowed per address, fetches them
// all at once with curl-mcp's curl tool, and checks every file it saved against what it served.
// Run: dotnet run parallel.cs -- <case>
//   capped    --parallel --parallel-max 4 (the default)
//   uncapped  --parallel alone, up to 50 transfers at once
//   no-fail   --parallel alone and no -f
//   retry     --parallel alone, with --retry 10 --retry-delay 1
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const int FileCount = 50;

string chosenCase = args.Length > 0 ? args[0] : "capped";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: fifty files of 50,000 characters, and surl's own limit of four connections per address.
Dictionary<string, string> servedFiles = MakeTheFiles();
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--max-connections-per-address", "4" },
    ["files"] = servedFiles,
});
string serverUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;

// curl-mcp: one curl command line for all fifty, saved under out/ by the number the glob matched.
string saveFolder = chosenCase == "capped" ? "out" : $"out-{chosenCase}";
List<string> curlArguments = BuildTheCommandLine(chosenCase, saveFolder, serverUrl);
CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
using JsonDocument answer = JsonDocument.Parse(ran.Content.OfType<TextContentBlock>().Single().Text);
JsonElement curlResult = answer.RootElement;

string[] statusCodes = (curlResult.GetProperty("standardOutput").GetProperty("content").GetString() ?? "")
    .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
string toolError = ran.IsError == true ? "yes" : "no";
Console.WriteLine($"curl: exit {curlResult.GetProperty("exitCode")}, tool error: {toolError}");
Console.WriteLine($"200: {statusCodes.Count(code => code == "200")}, 503: {statusCodes.Count(code => code == "503")}");

// The check: every file saved is the file served, byte for byte.
int wholeFiles = servedFiles.Count(served => IsSavedAndWhole(served.Key, served.Value));
Console.WriteLine($"saved and whole: {wholeFiles} of 50");
return wholeFiles == FileCount ? 0 : 1;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}

static Dictionary<string, string> MakeTheFiles()
{
    return Enumerable.Range(1, FileCount)
        .ToDictionary(
            number => $"f{number}.txt",
            number => new string((char)('a' + number % 26), 49_999) + "\n");
}

static List<string> BuildTheCommandLine(string chosenCase, string saveFolder, string serverUrl)
{
    var curlArguments = new List<string> { "-s", "--parallel" };
    if (chosenCase != "no-fail")
    {
        curlArguments.Add("-f");
    }

    if (chosenCase == "capped")
    {
        curlArguments.AddRange(["--parallel-max", "4"]);
    }

    if (chosenCase == "retry")
    {
        curlArguments.AddRange(["--retry", "10", "--retry-delay", "1"]);
    }

    curlArguments.AddRange(["--create-dirs", "-o", $"{saveFolder}/f#1.txt", "-w", "%{http_code}\\n", serverUrl + "f[1-50].txt"]);
    return curlArguments;
}

bool IsSavedAndWhole(string fileName, string servedText)
{
    string savedPath = Path.Combine(workingFolder, saveFolder, fileName);
    return File.Exists(savedPath) && File.ReadAllText(savedPath) == servedText;
}
