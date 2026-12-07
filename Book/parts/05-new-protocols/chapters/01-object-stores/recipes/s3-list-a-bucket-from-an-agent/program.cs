// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent lists a bucket with surl-mcp and curl-mcp, three servers in one run: one that allows listings,
// one that does not, and one that also allows anonymous callers. Over the official MCP SDK.
// Run: dotnet run program.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. server.pem and
// server.key, a certificate and key for 127.0.0.1 and every bucket host name, are in it.
string thisFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHost("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHost("curl-mcp", "CURL_MCP_ROOT");

const string Login = "AKIAIOSFODNN7EXAMPLE:s3cret";
(string listingServerId, int listingPort) = await StartBucketServer("--user", Login, "--list-directories");
(_, int portWithoutListings) = await StartBucketServer("--user", Login);
(_, int anonymousPort) = await StartBucketServer("--list-directories", "--allow-anonymous");

await Fetch("prefix", listingPort, "s3://photos/2026/", "-u", Login);
await Fetch("top", listingPort, "s3://photos/", "-u", Login);
await Fetch("empty", listingPort, "s3://photos/2030/", "-u", Login);
await Fetch("no bucket", listingPort, "s3://videos/", "-u", Login);
await Fetch("unsigned", listingPort, "s3://photos/2026/");
await Fetch("listing off", portWithoutListings, "s3://photos/", "-u", Login);
await Fetch("listing off, get", portWithoutListings, "s3://photos/readme.txt", "-u", Login);
await Fetch("anonymous", anonymousPort, "s3://photos/2026/");

// surl-mcp can also list the store itself, which asks no one's permission: the same two names.
await ShowTheStoredFiles(listingServerId, "/photos/2026");
return 0;

async Task<McpClient> StartHost(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = thisFolder },
    });
    return await McpClient.CreateAsync(transport);
}

// surl-mcp: three servers on the same four objects, in memory. The bucket photos is the first folder of
// each path in files.
async Task<(string Id, int Port)> StartBucketServer(params string[] moreArguments)
{
    string[] serverArguments = new[] { "--cert", "server.pem", "--key", "server.key" }
        .Concat(moreArguments)
        .ToArray();
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "s3://127.0.0.1:0" },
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

async Task ShowTheStoredFiles(string serverId, string folder)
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

// curl-mcp's curl tool runs curl's own arguments and answers in text, as JSON. --connect-to sends the
// connection to the server whatever bucket host the URL names; --cacert trusts its certificate. The program
// prints the exit code and the lines of standard output, or the S3 error in standard error.
async Task Fetch(string label, int port, string url, params string[] moreArguments)
{
    string[] curlArguments = new[] { "-sS", "--cacert", "server.pem", "--connect-to", $"::127.0.0.1:{port}" }
        .Concat(moreArguments)
        .Append(url)
        .ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement outcome = answer.RootElement;
    string standardOutput = outcome.GetProperty("standardOutput").GetProperty("content").GetString()!.Replace("\r", "");
    string standardError = outcome.GetProperty("standardError").GetProperty("content").GetString()!;
    string outputLines = string.Join(", ", standardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries));
    string firstErrorLine = standardError.Split('\n')[0].Replace("\r", "");
    string s3Error = firstErrorLine.Replace("curl: (22) ", "");
    Console.WriteLine($"{label}: exit {outcome.GetProperty("exitCode")} [{outputLines}] {s3Error}".TrimEnd());
}
