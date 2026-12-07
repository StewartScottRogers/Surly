// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent serves two folders as shares with surl-mcp, /docs readonly and /data writable, reads and uploads with
// curl-mcp, and starts a second server on the same folders. Run: dotnet run two-shares.cs -- MODE
//   serve            read a file from each share
//   readonly         upload into the readonly share, then look for the file
//   writable         upload into the other share, then read the folder on disk
//   second-readonly  a second server on the readonly folder, read from it
//   second-writable  a second server on the writable folder
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args.Length > 0 ? args[0] : "serve";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. The shares are folders in it.
string workingFolder = Directory.GetCurrentDirectory();
Directory.CreateDirectory("docs");
Directory.CreateDirectory("data");
File.WriteAllText("docs/guide.txt", "Read me first.\n");
File.WriteAllText("data/a.txt", "first\n");
File.WriteAllText("up.txt", "uploaded\n");
File.Delete("docs/up.txt");
File.Delete("data/up.txt");

await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: --share is surl's own option, in surl's own words; the ";readonly" flag is part of its value.
string[] bothShares = ["--allow-anonymous", "--allow-uploads", "--share", "docs=docs;readonly", "--share", "data=data"];
(string serverUrl, _) = await StartServerAsync(bothShares);

switch (mode)
{
    case "serve":
        Console.WriteLine($"docs: {await RunCurlAsync("-s", serverUrl + "docs/guide.txt")}");
        Console.WriteLine($"data: {await RunCurlAsync("-s", serverUrl + "data/a.txt")}");
        break;
    case "readonly":
        Console.WriteLine($"upload: {await UploadAsync(serverUrl + "docs/up.txt")}");
        Console.WriteLine($"on disk: {File.Exists("docs/up.txt")}");
        break;
    case "writable":
        Console.WriteLine($"upload: {await UploadAsync(serverUrl + "data/up.txt")}");
        Console.WriteLine($"on disk: {File.ReadAllText("data/up.txt").TrimEnd()}");
        break;
    case "second-readonly":
        await StartSecondServerOnReadonlyFolderAsync();
        break;
    case "second-writable":
        await StartSecondServerOnWritableFolderAsync();
        break;
    default:
        Console.Error.WriteLine($"unknown mode {mode}");
        return 2;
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

async Task StartSecondServerOnReadonlyFolderAsync()
{
    (string secondUrl, string refusal) = await StartServerAsync(["--share", "docs=docs;readonly"]);
    bool wasRefused = secondUrl == "";
    if (wasRefused)
    {
        Console.WriteLine($"second refused: {refusal}");
        return;
    }

    Console.WriteLine($"second docs: {await RunCurlAsync("-s", secondUrl + "docs/guide.txt")}");
}

async Task StartSecondServerOnWritableFolderAsync()
{
    (string secondUrl, string refusal) = await StartServerAsync(["--share", "data=data"]);
    bool wasRefused = secondUrl == "";
    if (wasRefused)
    {
        Console.WriteLine($"second refused: {refusal}");
        return;
    }

    Console.WriteLine("second: started");
}

// start_server: the first bound URL, or an empty URL and the first line of the refusal when the tool
// answers an error.
async Task<(string BoundUrl, string Refusal)> StartServerAsync(string[] serverArguments)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = serverArguments,
    });
    if (started.IsError == true)
    {
        string firstLine = started.Content.OfType<TextContentBlock>().Single().Text.Split('\n')[0];
        return ("", firstLine);
    }

    string boundUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
    return (boundUrl, "");
}

// A PUT of up.txt: the status the server answered.
async Task<string> UploadAsync(string url) =>
    await RunCurlAsync("-s", "-o", "up.out", "-w", "%{http_code}", "-T", "up.txt", url);

// The curl tool runs curl's own arguments, as the console would; its answer is JSON with the output.
async Task<string> RunCurlAsync(params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    return answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!.TrimEnd();
}
