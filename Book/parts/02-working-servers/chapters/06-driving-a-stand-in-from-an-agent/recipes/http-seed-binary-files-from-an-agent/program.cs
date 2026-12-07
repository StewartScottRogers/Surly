// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent seeds binary files, an image and an archive, into a surl server with base64, through
// surl-mcp, and fetches them with curl through curl-mcp, checking them byte for byte by SHA-256.
// Run: dotnet run program.cs -- <case>
//   solution          start_server with files_base64; transfer each file and compare it with the seed
//   put-file          put_file with base64 on a running server
//   read-file         read_file on a binary file answers base64, on a text file text
//   to-disk           the curl tool writes the archive to disk; the file is the seed
//   content-types     the Content-Type of five names
//   split-seed        six 512 KiB files, one put_file call each, fetched to disk
//   transfer-limit    a 2 MiB file: transfer answers part of it, curl -o all of it
//   bad-base64        put_file and start_server given text that is not base64
//   both-given        put_file with text and base64, start_server with one path twice
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The files: bytes that are not text. A PNG signature and an archive's local-header signature, then
// pseudo-random bytes from a fixed seed, so every run holds the same ones.
byte[] logo = MakeBytes(1, 3000, 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A);
byte[] pack = MakeBytes(2, 5000, 0x50, 0x4B, 0x03, 0x04);

// surl-mcp: a server on a free port. files_base64 maps a path to base64; files maps it to text.
var base64ByPath = new Dictionary<string, string>
{
    ["logo.png"] = Convert.ToBase64String(logo),
    ["pack.zip"] = Convert.ToBase64String(pack),
};
if (scenario == "content-types")
{
    foreach (string name in new[] { "a.jpg", "b.pdf", "c.bin" })
    {
        base64ByPath[name] = Convert.ToBase64String(logo);
    }
}

(string serverId, string serverUrl) = await StartSeededServerAsync(surl, base64ByPath);

switch (scenario)
{
    case "solution":
        await CheckSeededFilesAsync(curl, serverUrl, logo, pack);
        break;
    case "put-file":
        await PutAndCheckIconAsync(surl, curl, serverId, serverUrl);
        break;
    case "read-file":
        await ReadFilesBackAsync(surl, serverId, logo);
        break;
    case "to-disk":
        await FetchArchiveToDiskAsync(curl, serverUrl, pack);
        break;
    case "content-types":
        await ShowContentTypesAsync(curl, serverUrl);
        break;
    case "split-seed":
        await SeedInPartsAsync(surl, curl, serverId, serverUrl);
        break;
    case "transfer-limit":
        await CompareTransferWithDiskAsync(surl, curl, serverId, serverUrl);
        break;
    case "bad-base64":
        await TryBadBase64Async(surl, serverId);
        break;
    case "both-given":
        await TryTextAndBase64Async(surl, serverId);
        break;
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

static byte[] MakeBytes(int seed, int length, params byte[] signature)
{
    var bytes = new byte[length];
    new Random(seed).NextBytes(bytes);
    signature.CopyTo(bytes, 0);
    return bytes;
}

static async Task<(string ServerId, string ServerUrl)> StartSeededServerAsync(McpClient surl, Dictionary<string, string> base64ByPath)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files_base64"] = base64ByPath,
        ["files"] = new Dictionary<string, string> { ["notes.txt"] = "plain text\n" },
    });
    JsonElement answer = started.StructuredContent!.Value;
    string serverId = answer.GetProperty("server_id").GetString()!;
    string serverUrl = answer.GetProperty("bound_urls")[0].GetString()!;
    return (serverId, serverUrl);
}

static async Task CheckSeededFilesAsync(McpClient curl, string serverUrl, byte[] logo, byte[] pack)
{
    await CheckFileAsync(curl, serverUrl, "logo.png", logo);
    await CheckFileAsync(curl, serverUrl, "pack.zip", pack);
}

static async Task PutAndCheckIconAsync(McpClient surl, McpClient curl, string serverId, string serverUrl)
{
    byte[] icon = MakeBytes(3, 1200, 0x89, 0x50, 0x4E, 0x47);
    CallToolResult put = await surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/images/icon.png",
        ["base64"] = Convert.ToBase64String(icon),
    });
    Console.WriteLine("put_file: " + DescribeToolResult(put));
    await CheckFileAsync(curl, serverUrl, "images/icon.png", icon);
}

static async Task ReadFilesBackAsync(McpClient surl, string serverId, byte[] logo)
{
    foreach (string path in new[] { "/logo.png", "/notes.txt" })
    {
        CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["path"] = path,
        });
        JsonElement file = read.StructuredContent!.Value;
        string contentType = file.GetProperty("content_type").GetString()!;
        int byteCount = file.GetProperty("byte_count").GetInt32();
        string content = DescribeFileContent(file, logo);
        Console.WriteLine($"{path}: {contentType}, {byteCount} bytes, " + content);
    }
}

// read_file answers base64 for bytes that are not text, and text for those that are.
static string DescribeFileContent(JsonElement file, byte[] logo)
{
    bool isBinary = file.TryGetProperty("base64", out JsonElement base64);
    if (isBinary)
    {
        byte[] bytes = Convert.FromBase64String(base64.GetString()!);
        return $"base64, identical: {AreIdentical(bytes, logo)}";
    }

    return $"text {file.GetProperty("text").GetString()!.Trim()}";
}

static async Task FetchArchiveToDiskAsync(McpClient curl, string serverUrl, byte[] pack)
{
    await DownloadToDiskAsync(curl, serverUrl, "pack.zip", "got/pack.zip");
    byte[] downloaded = File.ReadAllBytes("got/pack.zip");
    Console.WriteLine($"got/pack.zip: {downloaded.Length} bytes, identical: {AreIdentical(downloaded, pack)}");
}

static async Task ShowContentTypesAsync(McpClient curl, string serverUrl)
{
    foreach (string name in new[] { "logo.png", "pack.zip", "a.jpg", "b.pdf", "c.bin" })
    {
        using JsonDocument answer = await TransferAsync(curl, serverUrl, name);
        Console.WriteLine($"{name}: {ReadContentType(answer)}");
    }
}

static async Task SeedInPartsAsync(McpClient surl, McpClient curl, string serverId, string serverUrl)
{
    // One file a call: each message stays far below surl-mcp's 4 MiB limit.
    List<byte[]> parts = Enumerable.Range(1, 6)
        .Select(partNumber => MakeBytes(10 + partNumber, 512 * 1024))
        .ToList();
    for (int index = 0; index < parts.Count; index++)
    {
        int partNumber = index + 1;
        await surl.CallToolAsync("put_file", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["path"] = $"/part{partNumber}.bin",
            ["base64"] = Convert.ToBase64String(parts[index]),
        });
        await DownloadToDiskAsync(curl, serverUrl, $"part{partNumber}.bin", $"got/part{partNumber}.bin");
    }

    int identicalCount = Enumerable.Range(0, 6)
        .Count(index => AreIdentical(File.ReadAllBytes($"got/part{index + 1}.bin"), parts[index]));
    Console.WriteLine($"identical: {identicalCount} of 6");
}

static async Task CompareTransferWithDiskAsync(McpClient surl, McpClient curl, string serverId, string serverUrl)
{
    byte[] big = MakeBytes(20, 2 * 1024 * 1024);
    await surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/big.bin",
        ["base64"] = Convert.ToBase64String(big),
    });
    using (JsonDocument answer = await TransferAsync(curl, serverUrl, "big.bin"))
    {
        JsonElement body = answer.RootElement.GetProperty("body");
        int returnedBytes = body.GetProperty("returnedBytes").GetInt32();
        int totalBytes = body.GetProperty("totalBytes").GetInt32();
        bool isTruncated = body.GetProperty("isTruncated").GetBoolean();
        Console.WriteLine($"transfer: {returnedBytes} of {totalBytes} bytes, truncated: {isTruncated}");
    }

    await DownloadToDiskAsync(curl, serverUrl, "big.bin", "got/big.bin");
    byte[] downloaded = File.ReadAllBytes("got/big.bin");
    Console.WriteLine($"curl -o: {downloaded.Length} bytes, identical: {AreIdentical(downloaded, big)}");
}

static async Task TryBadBase64Async(McpClient surl, string serverId)
{
    CallToolResult put = await surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/bad.bin",
        ["base64"] = "not base64!",
    });
    Console.WriteLine("put_file: " + DescribeToolResult(put));

    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files_base64"] = new Dictionary<string, string> { ["bad.bin"] = "not base64!" },
    });
    Console.WriteLine("start_server: " + DescribeToolResult(started));
}

static async Task TryTextAndBase64Async(McpClient surl, string serverId)
{
    CallToolResult put = await surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/both.bin",
        ["base64"] = "AAEC",
        ["text"] = "x",
    });
    Console.WriteLine("put_file: " + DescribeToolResult(put));

    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files_base64"] = new Dictionary<string, string> { ["same.bin"] = "AAEC" },
        ["files"] = new Dictionary<string, string> { ["same.bin"] = "x" },
    });
    Console.WriteLine("start_server: " + DescribeToolResult(started));
}

// curl-mcp's transfer answers JSON text; a binary body comes back as base64 with isBase64 true.
static async Task<JsonDocument> TransferAsync(McpClient curl, string serverUrl, string path)
{
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = serverUrl + path });
    string answerText = fetched.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText);
}

static string ReadContentType(JsonDocument answer)
{
    JsonElement contentTypeHeader = answer.RootElement
        .GetProperty("headers")
        .EnumerateArray()
        .First(header => header.GetProperty("name").GetString() == "Content-Type");
    return contentTypeHeader.GetProperty("value").GetString()!;
}

static async Task CheckFileAsync(McpClient curl, string serverUrl, string path, byte[] expected)
{
    using JsonDocument answer = await TransferAsync(curl, serverUrl, path);
    JsonElement body = answer.RootElement.GetProperty("body");
    bool isBase64 = body.GetProperty("isBase64").GetBoolean();
    byte[] received = isBase64 ? Convert.FromBase64String(body.GetProperty("content").GetString()!) : [];
    int statusCode = answer.RootElement.GetProperty("statusCode").GetInt32();
    Console.WriteLine($"{path}: {statusCode} {ReadContentType(answer)} {received.Length} bytes, identical: {AreIdentical(received, expected)}");
}

// The curl tool takes a command line's arguments; -o with --create-dirs writes under CURL_MCP_ROOT.
static async Task DownloadToDiskAsync(McpClient curl, string serverUrl, string path, string file)
{
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-f", "--create-dirs", "-o", file, serverUrl + path },
    });
    if (ran.IsError == true)
    {
        Console.WriteLine("curl failed: " + DescribeToolResult(ran));
    }
}

static bool AreIdentical(byte[] first, byte[] second)
{
    return SHA256.HashData(first).SequenceEqual(SHA256.HashData(second));
}

// A tool error is text that says why; a success is structured content.
static string DescribeToolResult(CallToolResult result)
{
    if (result.IsError == true)
    {
        IEnumerable<string> errorTexts = result.Content
            .OfType<TextContentBlock>()
            .Select(block => block.Text);
        return "error " + string.Join(" ", errorTexts);
    }

    return result.StructuredContent?.ToString() ?? "";
}
