// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent writes to an Azure Data Lake file system over abfss with surl-mcp and curl-mcp, three servers in one run:
// one that takes uploads and lists, one that is read only, and one that takes uploads but does not list.
// Over the official MCP SDK.
// Run: dotnet run program.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. server.pem and
// server.key, a certificate and key for 127.0.0.1, are in it, and so are note.txt and newer.txt.
string thisFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

string[] bothAccounts = { "--user", "lake:c2VjcmV0", "--user", ":t0ken-abc" };
(string writableServerId, int writablePort) = await StartLakeServerAsync(bothAccounts.Append("--allow-uploads").Append("--list-directories").ToArray());
(_, int readOnlyPort) = await StartLakeServerAsync(bothAccounts);
(_, int noListingPort) = await StartLakeServerAsync(bothAccounts.Append("--allow-uploads").ToArray());

string[] bearerToken = { "--oauth2-bearer", "t0ken-abc" };

// One command writes note.txt and, with the URL given a second time and no -T of its own, reads it back.
string reportsUrl = LakeUrl("data", writablePort, "reports/note.txt");
await FetchAsync("put and get", bearerToken.Concat(new[] { "-T", "note.txt", reportsUrl, reportsUrl }).ToArray());
await ShowTheStoredFilesAsync(writableServerId, "/data/reports");

string replacedUrl = LakeUrl("data", writablePort, "replace/f.txt");
await FetchAsync("replaced", bearerToken.Concat(new[] { "-T", "newer.txt", replacedUrl, replacedUrl }).ToArray());
await FetchAsync("seeded", bearerToken.Append(LakeUrl("data", writablePort, "hello.txt")).ToArray());

string listedUrl = LakeUrl("data", writablePort, "listed/note.txt");
await FetchAsync("listing", bearerToken.Concat(new[] { "-T", "note.txt", listedUrl, LakeUrl("data", writablePort, "listed/") }).ToArray());
await FetchAsync("listing off", bearerToken.Append(LakeUrl("data", noListingPort, "")).ToArray());

await FetchAsync("shared key", new[] { "-u", "lake:c2VjcmV0", LakeUrl("data", writablePort, "hello.txt") });
await FetchAsync("no token", LakeUrl("data", writablePort, "hello.txt"));
await FetchAsync("wrong token", "--oauth2-bearer", "t0ken-xyz", LakeUrl("data", writablePort, "hello.txt"));
await FetchAsync("missing path", bearerToken.Append(LakeUrl("data", writablePort, "missing.txt")).ToArray());
await FetchAsync("missing file system", bearerToken.Concat(new[] { "-T", "note.txt", LakeUrl("nowhere", writablePort, "note.txt") }).ToArray());
await FetchAsync("no file system", bearerToken.Append($"abfss://127.0.0.1:{writablePort}/hello.txt").ToArray());
await FetchAsync("uploads off", bearerToken.Concat(new[] { "-T", "note.txt", LakeUrl("data", readOnlyPort, "note.txt") }).ToArray());
await FetchAsync("uploads off, read", bearerToken.Append(LakeUrl("data", readOnlyPort, "hello.txt")).ToArray());
await FetchAsync("no delete", bearerToken.Concat(new[] { "-X", "DELETE", LakeUrl("data", writablePort, "hello.txt") }).ToArray());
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
static string LakeUrl(string fileSystem, int port, string path) => $"abfss://{fileSystem}@127.0.0.1:{port}/{path}";

// surl-mcp: a server on one file, in memory. The file system data is the first folder of each path in files.
async Task<(string Id, int Port)> StartLakeServerAsync(string[] moreArguments)
{
    string[] serverArguments = new[] { "--cert", "server.pem", "--key", "server.key" }
        .Concat(moreArguments)
        .ToArray();
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "abfss://127.0.0.1:0" },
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

// curl-mcp's curl tool runs curl's own arguments and answers in text, as JSON. --cacert trusts the server's
// certificate and no other. The program prints the exit code and the lines of standard output, or the first
// line of standard error.
async Task FetchAsync(string label, params string[] moreArguments)
{
    string[] curlArguments = new[] { "-sS", "--cacert", "server.pem" }
        .Concat(moreArguments)
        .ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement outcome = answer.RootElement;
    string standardOutput = outcome.GetProperty("standardOutput").GetProperty("content").GetString()!.Replace("\r", "");
    string standardError = outcome.GetProperty("standardError").GetProperty("content").GetString()!;
    string outputLines = string.Join(", ", standardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries));
    string firstErrorLine = standardError.Split('\n')[0].Replace("\r", "");
    string errorMessage = System.Text.RegularExpressions.Regex.Replace(firstErrorLine, @"^curl: \(\d+\) ", "");
    Console.WriteLine($"{label}: exit {outcome.GetProperty("exitCode")} [{outputLines}] {errorMessage}".TrimEnd());
}
