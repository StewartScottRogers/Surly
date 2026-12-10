// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent writes a file to an Azure Data Lake file system over plain abfs with surl-mcp and lists the folder
// through curl-mcp, three servers in one run: one that takes uploads and lists, one that is read only, and one
// that checks a Bearer token sent in clear. Over the official MCP SDK.
// Run: dotnet run program.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. note.txt is in it.
string thisFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

string[] lakeAccount = { "--user", "lake:c2VjcmV0" };
string[] tokenAccount = { "--user", ":t0ken-abc" };
(string writableServerId, int writablePort) = await StartLakeServerAsync(
    lakeAccount.Concat(tokenAccount).Append("--allow-uploads").Append("--list-directories").ToArray());
(_, int readOnlyPort) = await StartLakeServerAsync(lakeAccount);
(_, int tokenInClearPort) = await StartLakeServerAsync(tokenAccount.Append("--allow-plaintext-auth").ToArray());

string[] sharedKey = { "-u", "lake:c2VjcmV0" };

// One command writes note.txt and, with the folder's URL after it and no -T of its own, lists the folder.
string noteUrl = LakeUrl("data", writablePort, "reports/note.txt");
string reportsUrl = LakeUrl("data", writablePort, "reports/");
await FetchAsync("put and list", sharedKey.Concat(new[] { "-T", "note.txt", noteUrl, reportsUrl }).ToArray());
await ShowTheStoredFilesAsync(writableServerId, "/data/reports");
await FetchAsync("read back", sharedKey.Append(noteUrl).ToArray());
await FetchAsync("seeded", sharedKey.Append(LakeUrl("data", writablePort, "hello.txt")).ToArray());
await ShowTheRequestAsync("in clear", sharedKey.Append(reportsUrl).ToArray());

await FetchAsync("listing off", sharedKey.Append(LakeUrl("data", readOnlyPort, "")).ToArray());
await FetchAsync("uploads off", sharedKey.Concat(new[] { "-T", "note.txt", LakeUrl("data", readOnlyPort, "note.txt") }).ToArray());

await FetchAsync("wrong key", "-u", "lake:d3Jvbmc=", reportsUrl);
await FetchAsync("no credentials", reportsUrl);
await FetchAsync("token in clear", "--oauth2-bearer", "t0ken-abc", reportsUrl);
await FetchAsync("token in clear, allowed", "--oauth2-bearer", "t0ken-abc", LakeUrl("data", tokenInClearPort, "hello.txt"));
await FetchAsync("missing file system", sharedKey.Concat(new[] { "-T", "note.txt", LakeUrl("nowhere", writablePort, "note.txt") }).ToArray());
await FetchAsync("no file system", sharedKey.Append($"abfs://127.0.0.1:{writablePort}/reports/").ToArray());
return 0;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = thisFolder },
    });
    return await McpClient.CreateAsync(transport);
}

// The file system goes before the @, and the path in the Data Lake after the host.
static string LakeUrl(string fileSystem, int port, string path) => $"abfs://{fileSystem}@127.0.0.1:{port}/{path}";

// surl-mcp: a server on one file, in memory. The file system data is the first folder of each path in files.
async Task<(string Id, int Port)> StartLakeServerAsync(string[] serverArguments)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "abfs://127.0.0.1:0" },
        ["arguments"] = serverArguments,
        ["files"] = new Dictionary<string, string> { ["data/hello.txt"] = "hello from surl\n" },
    });
    JsonElement answer = started.StructuredContent!.Value;
    string serverId = answer.GetProperty("server_id").GetString()!;
    var boundUrl = new Uri(answer.GetProperty("bound_urls")[0].GetString()!);
    return (serverId, boundUrl.Port);
}

async Task ShowTheStoredFilesAsync(string serverId, string folder)
{
    CallToolResult files = await surl.CallToolAsync("list_files", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = folder,
    });
    IEnumerable<string?> fileNames = files.StructuredContent!.Value
        .GetProperty("entries")
        .EnumerateArray()
        .Select(entry => entry.GetProperty("name").GetString());
    Console.WriteLine($"list_files: [{string.Join(", ", fileNames)}]");
}

// curl-mcp's curl tool runs curl's own arguments and answers in text, as JSON.
async Task<(JsonElement ExitCode, string StandardOutput, string StandardError)> RunCurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement outcome = answer.RootElement;
    string standardOutput = outcome.GetProperty("standardOutput").GetProperty("content").GetString()!.Replace("\r", "");
    string standardError = outcome.GetProperty("standardError").GetProperty("content").GetString()!.Replace("\r", "");
    return (outcome.GetProperty("exitCode").Clone(), standardOutput, standardError);
}

// Prints the exit code and the lines of standard output, or the first line of standard error.
async Task FetchAsync(string label, params string[] moreArguments)
{
    (JsonElement exitCode, string standardOutput, string standardError) = await RunCurlAsync(new[] { "-sS" }.Concat(moreArguments).ToArray());
    string outputLines = string.Join(", ", standardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries));
    string errorMessage = Regex.Replace(standardError.Split('\n')[0], @"^curl: \(\d+\) ", "");
    Console.WriteLine($"{label}: exit {exitCode} [{outputLines}] {errorMessage}".TrimEnd());
}

// With -v, curl writes each line it sends on standard error after "> ". The program prints the request line
// and the Authorization header up to the end of the account name, where the signature starts.
async Task ShowTheRequestAsync(string label, params string[] moreArguments)
{
    (JsonElement exitCode, _, string standardError) = await RunCurlAsync(new[] { "-sS", "-v" }.Concat(moreArguments).ToArray());
    string[] sentLines = standardError.Split('\n').Where(line => line.StartsWith("> ")).ToArray();
    string requestLine = sentLines.First();
    string authorization = Regex.Match(string.Join("\n", sentLines), @"> Authorization: \S+ [^:]*:").Value;
    Console.WriteLine($"{label}: exit {exitCode} [{requestLine}] [{authorization}]");
}
