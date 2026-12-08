// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent lists a blob container with surl-mcp and curl-mcp, three servers in one run: one that allows listings,
// one that does not, and one that also allows anonymous callers. Over the official MCP SDK.
// Run: dotnet run program.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. server.pem and
// server.key, a certificate and key for 127.0.0.1, are in it.
string thisFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

string[] bothAccounts = { "--user", "devstoreaccount1:c2VjcmV0", "--user", ":t0ken-abc" };
string[] listingServerArguments = bothAccounts.Append("--list-directories").ToArray();
(string listingServerId, int listingPort) = await StartBlobServerAsync(listingServerArguments);
(_, int portWithoutListings) = await StartBlobServerAsync(bothAccounts);
(_, int anonymousPort) = await StartBlobServerAsync("--user", "devstoreaccount1:c2VjcmV0", "--list-directories", "--allow-anonymous");

string[] bearerToken = { "--oauth2-bearer", "t0ken-abc" };
await FetchAsync("prefix", listingPort, "devstoreaccount1/photos/2026/", bearerToken);
await FetchAsync("top", listingPort, "devstoreaccount1/photos/", bearerToken);
await FetchAsync("empty", listingPort, "devstoreaccount1/photos/2030/", bearerToken);
await FetchAsync("no container", listingPort, "devstoreaccount1/videos/", bearerToken);
await FetchAsync("shared key", listingPort, "devstoreaccount1/photos/2026/", "-u", "devstoreaccount1:c2VjcmV0");
await FetchAsync("no token", listingPort, "devstoreaccount1/photos/2026/");
await FetchAsync("listing off", portWithoutListings, "devstoreaccount1/photos/", bearerToken);
await FetchAsync("listing off, get", portWithoutListings, "devstoreaccount1/photos/readme.txt", bearerToken);
await FetchAsync("anonymous", anonymousPort, "devstoreaccount1/photos/2026/");

// surl-mcp can also list the store itself, which asks no one's permission: the same two names.
await ShowTheStoredFilesAsync(listingServerId, "/photos/2026");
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

// surl-mcp: three servers on the same four blobs, in memory. The container photos is the first folder
// of each path in files.
async Task<(string Id, int Port)> StartBlobServerAsync(params string[] moreArguments)
{
    string[] serverArguments = new[] { "--cert", "server.pem", "--key", "server.key" }
        .Concat(moreArguments)
        .ToArray();
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "az://127.0.0.1:0" },
        ["arguments"] = serverArguments,
        ["files"] = new Dictionary<string, string>
        {
            ["photos/readme.txt"] = "read me\n",
            ["photos/2025/dec.jpg"] = "december\n",
            ["photos/2026/jan.jpg"] = "january\n",
            ["photos/2026/feb.jpg"] = "february\n",
        },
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
// certificate. The program prints the exit code and the lines of standard output, or the Azure error in
// standard error.
async Task FetchAsync(string label, int port, string path, params string[] moreArguments)
{
    string[] curlArguments = new[] { "-sS", "--cacert", "server.pem" }
        .Concat(moreArguments)
        .Append($"az://127.0.0.1:{port}/{path}")
        .ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement outcome = answer.RootElement;
    string standardOutput = outcome.GetProperty("standardOutput").GetProperty("content").GetString()!.Replace("\r", "");
    string standardError = outcome.GetProperty("standardError").GetProperty("content").GetString()!;
    string outputLines = string.Join(", ", standardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries));
    string firstErrorLine = standardError.Split('\n')[0].Replace("\r", "");
    string azureError = firstErrorLine.Replace("curl: (22) ", "");
    Console.WriteLine($"{label}: exit {outcome.GetProperty("exitCode")} [{outputLines}] {azureError}".TrimEnd());
}
