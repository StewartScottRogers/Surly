// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent lists and makes SFTP folders on servers it starts with surl-mcp, using curl-mcp, over the
// official MCP SDK. Run: dotnet run program.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// Three servers: listings and folders on, listings only, and neither.
StartedServer main = await StartServerAsync(surl, "--list-directories", "--allow-uploads");
StartedServer listingOnly = await StartServerAsync(surl, "--list-directories");
StartedServer closed = await StartServerAsync(surl);

await RunCurlAsync(curl, "list", main.Url, "-l");
await RunCurlAsync(curl, "mkdir /reports", main.Url, "-l", "-Q", "mkdir /reports");
await RunCurlAsync(curl, "list again", main.Url, "-l");
await RunCurlAsync(curl, "mkdir /reports", main.Url, "-l", "-Q", "mkdir /reports");
await RunCurlAsync(curl, "-mkdir /archive", main.Url, "-l", "-Q", "-mkdir /archive");
await RunCurlAsync(curl, "list last", main.Url, "-l");
await RunCurlAsync(curl, "listing-only mkdir", listingOnly.Url, "-l", "-Q", "mkdir /reports");
await RunCurlAsync(curl, "closed list", closed.Url, "-l");

await ShowStoredFilesAsync(surl, main.Id);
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

// surl-mcp: an SFTP server on a free port with a throwaway host key, one account, one file in memory.
static async Task<StartedServer> StartServerAsync(McpClient surl, params string[] extraOptions)
{
    string[] surlArguments = new[] { "--throwaway-hostkey", "--user", "alice:s3cret" }
        .Concat(extraOptions)
        .ToArray();
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "sftp://127.0.0.1:0" },
        ["arguments"] = surlArguments,
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;
    return new StartedServer(serverId, serverUrl);
}

// curl-mcp's curl tool runs curl's own arguments and answers in text, as JSON. -k skips the host key check.
static async Task RunCurlAsync(McpClient curl, string label, string url, params string[] curlOptions)
{
    string[] curlArguments = new[] { "-s", "-S", "-k", "-u", "alice:s3cret" }
        .Concat(curlOptions)
        .Append(url)
        .ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments,
    });

    using JsonDocument answer = ReadJsonAnswer(result);
    string listedNames = ReadOutput(answer, "standardOutput")
        .Replace("\r", "")
        .Replace('\n', ' ')
        .TrimEnd();
    string errorMessage = ReadOutput(answer, "standardError").Trim();
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    Console.WriteLine($"{label}: [{listedNames}] exit {exitCode} {errorMessage}".TrimEnd());
}

// surl-mcp can read the server's store back: the folders are in what the server holds.
static async Task ShowStoredFilesAsync(McpClient surl, string serverId)
{
    CallToolResult stored = await surl.CallToolAsync("list_files", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/",
    });
    string storedFiles = stored.Content.OfType<TextContentBlock>().Single().Text;
    Console.WriteLine($"list_files: {storedFiles}");
}

static string ReadOutput(JsonDocument answer, string outputName) =>
    answer.RootElement.GetProperty(outputName).GetProperty("content").GetString()!;

static JsonDocument ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText);
}

record StartedServer(string Id, string Url);
