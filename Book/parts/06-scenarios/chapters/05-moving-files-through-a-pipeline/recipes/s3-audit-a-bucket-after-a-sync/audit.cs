// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent audits an S3 bucket after a sync. The sync is one curl-mcp call that puts every file of out/ into
// the bucket; the audit lists the bucket's store with surl-mcp's list_files, page by page and folder by folder,
// reads what it needs with read_file and reports the objects that are missing, extra or changed against the
// manifest, which is the files in the out/ folder, read as bytes.
// server.pem and server.key are in the folder.
// Run: dotnet run audit.cs [-- drift|clean|partial|client-view|no-listing|resized|paged|nested|read-only]
//   (no argument) sync, then audit
//   drift         sync, then change one object, delete another and add a third, then audit
//   clean         sync, remove the stale object left from the last run, then audit
//   partial       a sync that names a file out/ does not have
//   client-view   compare the store's listing with the listing a client gets over S3
//   no-listing    a server started without --list-directories
//   resized       sync, then replace one object with a longer one and another with bytes that are not text
//   paged         list the store two entries at a time
//   nested        sync, then add an object whose key has a folder in it, then audit
//   read-only     a server started without --allow-uploads
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string which = args.Length > 0 ? args[0] : "sync";

// The source of the sync: three files in out/. The manifest is what that folder holds, name to bytes.
Directory.CreateDirectory("out");
File.WriteAllText("out/a.csv", "region,total\nnorth,1200\n");
File.WriteAllText("out/b.csv", "region,total\nsouth,950\n");
File.WriteAllText("out/c.csv", "region,total\neast,700\n");
SortedDictionary<string, byte[]> manifest = new(StringComparer.Ordinal);
foreach (string file in Directory.EnumerateFiles("out", "*", SearchOption.AllDirectories))
    manifest[Path.GetRelativePath("out", file).Replace('\\', '/')] = File.ReadAllBytes(file);

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string here = Directory.GetCurrentDirectory();
await using McpClient surl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "surl-mcp", Command = "surl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["SURL_MCP_ROOT"] = here },
}));
await using McpClient curl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "curl-mcp", Command = "curl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["CURL_MCP_ROOT"] = here },
}));

// surl-mcp: an S3 server in memory, with the bucket reports holding an object a past run left behind.
var surlArguments = new List<string>
{
    "--cert", "server.pem", "--key", "server.key", "--user", "AKIAIOSFODNN7EXAMPLE:s3cret",
};
if (which != "read-only") surlArguments.Add("--allow-uploads");
if (which != "no-listing") surlArguments.Add("--list-directories");
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "s3://127.0.0.1:0" },
    ["arguments"] = surlArguments,
    ["files"] = new Dictionary<string, string> { ["reports/old.csv"] = "region,total\nwest,1\n" },
});
string serverId = started.StructuredContent!.Value.GetProperty("server_id").GetString()!;
int port = new Uri(started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!).Port;

// The sync: one curl call, a put for each file it is given.
string[] names = which == "partial" ? ["a.csv", "gone.csv", "b.csv", "c.csv"] : ["a.csv", "b.csv", "c.csv"];
List<string> sync = ["-sS", .. S3Options()];
foreach (string name in names) sync.AddRange(["-T", $"out/{name}", $"s3://reports/{name}"]);
var (exit, error, said) = await Curl(sync);
// Of curl's complaints, the last line, which carries the error code.
if (said.Contains("curl: (")) said = said[said.LastIndexOf("curl: (")..];
Console.WriteLine($"sync: exit {exit}, tool error: {(error ? "yes" : "no")}{(said.Length > 0 ? ", " + said : "")}");

switch (which)
{
    case "drift":
        // Someone changes an object to text of the same length, deletes another and leaves a third.
        await Tool("put_file", new() { ["server_id"] = serverId, ["path"] = "/reports/a.csv", ["text"] = "region,total\nnorth,9999\n" });
        await Tool("delete_file", new() { ["server_id"] = serverId, ["path"] = "/reports/b.csv" });
        await Tool("put_file", new() { ["server_id"] = serverId, ["path"] = "/reports/z.csv", ["text"] = "extra\n" });
        break;
    case "resized":
        await Tool("put_file", new() { ["server_id"] = serverId, ["path"] = "/reports/a.csv", ["text"] = "region,total\nnorth,12000\n" });
        // The same 23 bytes as b.csv, but for a zero byte at the end.
        await Tool("put_file", new() { ["server_id"] = serverId, ["path"] = "/reports/b.csv", ["base64"] = Convert.ToBase64String("region,total\nsouth,950\0"u8) });
        break;
    case "clean":
        await Tool("delete_file", new() { ["server_id"] = serverId, ["path"] = "/reports/old.csv" });
        break;
    case "nested":
        await Tool("put_file", new() { ["server_id"] = serverId, ["path"] = "/reports/2026/n.csv", ["text"] = "extra\n" });
        break;
    case "client-view":
        var (_, _, listing) = await Curl(["-s", .. S3Options(), "s3://reports/"]);
        Console.WriteLine($"client listing: {listing}");
        break;
    case "no-listing":
        var (denied, deniedError, deniedText) = await Curl(["-sS", .. S3Options(), "s3://reports/"]);
        Console.WriteLine($"client listing: exit {denied}, tool error: {(deniedError ? "yes" : "no")}, {deniedText}");
        break;
}

// The audit: every object in the store, key to size, against the manifest. 1000 is the most list_files gives.
int pageSize = which == "paged" ? 2 : 1000;
int pages = 0;
SortedDictionary<string, long> stored = new(StringComparer.Ordinal);
await List("/reports", "");
if (which == "paged") Console.WriteLine($"list_files calls: {pages}, at most {pageSize} entries each");
Console.WriteLine($"store: {string.Join(" ", stored.Select(p => $"{p.Key}({p.Value})"))}");

List<string> findings = [];
foreach ((string name, byte[] expected) in manifest)
{
    if (!stored.TryGetValue(name, out long size)) findings.Add($"missing {name}");
    else if (size != expected.Length) findings.Add($"changed {name}: {size} bytes, expected {expected.Length}");
    else if (!(await Read($"/reports/{name}")).SequenceEqual(expected)) findings.Add($"changed {name}: same size, different bytes");
}

foreach (string name in stored.Keys.Where(n => !manifest.ContainsKey(n))) findings.Add($"extra {name}");
Console.WriteLine(findings.Count == 0 ? $"audit: bucket matches the manifest, {manifest.Count} objects" : $"audit: {string.Join("; ", findings)}");
return 0;

// The options every S3 request from curl needs: the certificate, the signing login, and a route to the server.
string[] S3Options() => ["--cacert", "server.pem", "--connect-to", $"::127.0.0.1:{port}", "-u", "AKIAIOSFODNN7EXAMPLE:s3cret"];

// One curl-mcp call: the exit code, whether the tool called it an error, and standard output and error together.
async Task<(int Exit, bool IsError, string Text)> Curl(List<string> argv)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = argv });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    string Stream(string name) => (answer.RootElement.GetProperty(name).GetProperty("content").GetString() ?? "").Replace("\r", "").Trim();
    return (answer.RootElement.GetProperty("exitCode").GetInt32(), result.IsError == true,
        string.Join(" | ", new[] { Stream("standardOutput"), Stream("standardError") }.Where(s => s.Length > 0)).Replace("\n", " "));
}

// One folder of the store, page after page until has_more is false, and every folder under it.
async Task List(string path, string prefix)
{
    string? after = null;
    bool more;
    do
    {
        Dictionary<string, object?> arguments = new() { ["server_id"] = serverId, ["path"] = path, ["limit"] = pageSize };
        if (after is not null) arguments["after_name"] = after;
        JsonElement page = await Tool("list_files", arguments);
        pages++;
        foreach (JsonElement entry in page.GetProperty("entries").EnumerateArray())
        {
            after = entry.GetProperty("name").GetString()!;
            if (entry.GetProperty("kind").GetString() == "folder") await List($"{path}/{after}", $"{prefix}{after}/");
            else stored[prefix + after] = entry.GetProperty("byte_count").GetInt64();
        }
        more = page.GetProperty("has_more").GetBoolean();
    }
    while (more);
}

// The bytes of a stored file: read_file answers text when they are plain UTF-8, base64 when not.
async Task<byte[]> Read(string path)
{
    JsonElement file = await Tool("read_file", new() { ["server_id"] = serverId, ["path"] = path });
    return file.TryGetProperty("text", out JsonElement text)
        ? System.Text.Encoding.UTF8.GetBytes(text.GetString()!)
        : file.GetProperty("base64").GetBytesFromBase64();
}

// One surl-mcp call, answered as its structured content.
async Task<JsonElement> Tool(string tool, Dictionary<string, object?> arguments)
{
    CallToolResult result = await surl.CallToolAsync(tool, arguments);
    return result.StructuredContent!.Value;
}
