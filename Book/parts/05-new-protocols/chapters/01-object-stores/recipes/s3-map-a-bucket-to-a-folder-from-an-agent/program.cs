// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent maps a bucket onto a folder with surl-mcp, and reads, lists and writes it with curl-mcp, over the
// official MCP SDK. Run: dotnet run program.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. server.pem and
// server.key (a certificate and key for 127.0.0.1 and every bucket host name), up.txt and a folder spare
// holding spare/gallery/sunset.txt are in it.
string thisFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: one server, an s3 and an https listener on one store held in memory. The folder gallery is the
// bucket pics, and other is a folder nobody mapped.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "s3://127.0.0.1:0", "https://127.0.0.1:0" },
    ["arguments"] = new[]
    {
        "--cert", "server.pem", "--key", "server.key", "--user", "AKIAIOSFODNN7EXAMPLE:s3cret",
        "--bucket", "pics=/gallery", "--allow-uploads", "--list-directories",
    },
    ["files"] = new Dictionary<string, string>
    {
        ["gallery/sunset.txt"] = "sunset\n",
        ["gallery/2026/jan.txt"] = "january\n",
        ["other/o.txt"] = "other\n",
    },
});
JsonElement answer = started.StructuredContent!.Value;
string serverId = answer.GetProperty("server_id").GetString()!;
var s3Url = new Uri(answer.GetProperty("bound_urls")[0].GetString()!);
string httpsUrl = answer.GetProperty("bound_urls")[1].GetString()!;

const string Login = "AKIAIOSFODNN7EXAMPLE:s3cret";
string toTheS3Listener = $"::127.0.0.1:{s3Url.Port}";
await FetchAsync("pics get", "--connect-to", toTheS3Listener, "-u", Login, "s3://pics/sunset.txt");
await FetchAsync("pics list", "--connect-to", toTheS3Listener, "-u", Login, "s3://pics/");
await FetchAsync("gallery get", "--connect-to", toTheS3Listener, "-u", Login, "s3://gallery/sunset.txt");
await FetchAsync("other get", "--connect-to", toTheS3Listener, "-u", Login, "s3://other/o.txt");
await FetchAsync("no bucket", "--connect-to", toTheS3Listener, "-u", Login, "s3://videos/sunset.txt");
await FetchAsync("https gallery", "-u", Login, httpsUrl + "gallery/sunset.txt");
await FetchAsync("https pics", "-f", "-u", Login, httpsUrl + "pics/sunset.txt");
await FetchAsync("put", "--connect-to", toTheS3Listener, "-u", Login, "-T", "up.txt", "s3://pics/up.txt");

// surl-mcp reads the store back by the folder's path, and the put is in gallery, not in a folder pics.
await ShowTheStoredFileAsync("/gallery/up.txt");
await ShowTheTopFoldersAsync();

await ShowThatAMissingFolderStopsTheStartAsync();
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

async Task ShowTheStoredFileAsync(string path)
{
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = path,
    });
    string storedText = read.StructuredContent!.Value.GetProperty("text").GetString()!.TrimEnd();
    Console.WriteLine($"read_file {path}: {storedText}");
}

async Task ShowTheTopFoldersAsync()
{
    CallToolResult root = await surl.CallToolAsync("list_files", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/",
    });
    IEnumerable<string?> names = root.StructuredContent!.Value
        .GetProperty("entries")
        .EnumerateArray()
        .Select(entry => entry.GetProperty("name").GetString());
    Console.WriteLine($"list_files /: {string.Join(", ", names)}");
}

// A bucket mapped onto a folder that is not on disk stops the start: a tool error with surl's exit code.
async Task ShowThatAMissingFolderStopsTheStartAsync()
{
    CallToolResult refused = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "s3://127.0.0.1:0" },
        ["arguments"] = new[] { "--directory", "spare", "--bucket", "pics=/nowhere", "--cert", "server.pem", "--key", "server.key", "--user", Login },
    });
    bool isToolError = refused.IsError == true;
    JsonElement? exitCode = refused.StructuredContent?.GetProperty("exit_code");
    Console.WriteLine($"missing folder: tool error {isToolError}, exit_code {exitCode}");
    string firstLineOfError = refused.Content.OfType<TextContentBlock>().Single().Text.Split('\n')[0];
    Console.WriteLine(firstLineOfError);
}

// curl-mcp's curl tool runs curl's own arguments and answers in text, as JSON. --connect-to sends the
// connection to the server whatever bucket host the URL names; --cacert trusts its certificate. The program
// prints the exit code and the lines of standard output, or the first line of standard error.
async Task FetchAsync(string label, params string[] moreArguments)
{
    string[] curlArguments = new[] { "-sS", "--cacert", "server.pem" }
        .Concat(moreArguments)
        .ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    using JsonDocument reply = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    JsonElement outcome = reply.RootElement;
    string standardOutput = outcome.GetProperty("standardOutput").GetProperty("content").GetString()!.Replace("\r", "");
    string standardError = outcome.GetProperty("standardError").GetProperty("content").GetString()!.Replace("\r", "");
    string firstErrorLine = standardError.Split('\n')[0];
    string outputLines = string.Join(", ", standardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries));
    string curlError = firstErrorLine.Replace("curl: (22) ", "");
    Console.WriteLine($"{label}: exit {outcome.GetProperty("exitCode")} [{outputLines}] {curlError}".TrimEnd());
}
