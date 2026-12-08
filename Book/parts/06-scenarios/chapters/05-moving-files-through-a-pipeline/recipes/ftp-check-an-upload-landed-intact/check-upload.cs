// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent uploads a file over FTP with curl-mcp and proves every byte arrived: it reads the stored copy
// back from surl-mcp, downloads it again, compares SHA-256 hashes, and reads what the server received.
// Run: dotnet run check-upload.cs [-- <case>]
//   check      upload with --allow-uploads on, then compare the stored copy and a download with the original (the default)
//   damaged    the same, after the stored copy is replaced with one that differs by one byte
//   refused    upload to a server that was not told to accept uploads
//   too-big    upload to a server whose --max-filesize is smaller than the file
//   no-login   upload to a server that was not told to accept anonymous logins
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "check";

// The file to send: every byte value once, then two CR LF pairs, which a text-mode transfer would rewrite.
byte[] originalBytes = [.. Enumerable.Range(0, 256).Select(value => (byte)value), 13, 10, 13, 10];
File.WriteAllBytes("blob.bin", originalBytes);

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
    ["arguments"] = ChooseServerArguments(),
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string fileUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "blob.bin";

// Step 1: upload. curl -T sends the local file; the answer carries curl's exit code.
JsonElement upload = await CurlAsync(["-s", "-T", "blob.bin", fileUrl]);
Console.WriteLine($"upload exit: {upload.GetProperty("exitCode")}");

// Step 2: what the server holds. read_file answers base64, so every byte is readable; an error answer is "no file".
if (scenario == "damaged")
{
    await ReplaceStoredCopyWithADamagedOneAsync();
}

byte[]? storedBytes = await ReadStoredCopyAsync();
if (storedBytes is null)
{
    Console.WriteLine("stored: no file");
    return 0;
}

bool isStoredCopyIntact = Hash(storedBytes) == Hash(originalBytes);
Console.WriteLine($"stored: {storedBytes.Length} bytes, same as the original: {isStoredCopyIntact}");

// Step 3: download it again, the way a consumer would, and compare that too.
JsonElement download = await CurlAsync(["-s", "-o", "back.bin", fileUrl]);
Console.WriteLine($"download exit: {download.GetProperty("exitCode")}");
bool isDownloadIntact = Hash(File.ReadAllBytes("back.bin")) == Hash(originalBytes);
Console.WriteLine($"download same as the original: {isDownloadIntact}");

// Step 4: the server's own record of the upload, the commands only: a binary transfer and the store.
List<string> uploadCommands = await WaitForTheStoreCommandAsync();
Console.WriteLine("server received: " + string.Join(", ", uploadCommands));
return 0;

// surl-mcp: an FTP server with no files. Uploads are --allow-uploads, and --allow-anonymous lets curl log in;
// both loosen surl, so each run names exactly what it needs, as surl's own words.
List<string> ChooseServerArguments()
{
    var serverArguments = new List<string>();
    if (scenario != "no-login")
    {
        serverArguments.Add("--allow-anonymous");
    }

    if (scenario != "refused")
    {
        serverArguments.Add("--allow-uploads");
    }

    if (scenario == "too-big")
    {
        serverArguments.AddRange(["--max-filesize", "100"]);
    }

    return serverArguments;
}

async Task ReplaceStoredCopyWithADamagedOneAsync()
{
    byte[] damagedBytes = (byte[])originalBytes.Clone();
    damagedBytes[100] ^= 1;
    await surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/blob.bin",
        ["base64"] = Convert.ToBase64String(damagedBytes),
    });
}

async Task<byte[]?> ReadStoredCopyAsync()
{
    CallToolResult stored = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/blob.bin",
    });
    if (stored.IsError == true)
    {
        return null;
    }

    string base64 = stored.StructuredContent!.Value.GetProperty("base64").GetString()!;
    return Convert.FromBase64String(base64);
}

// The record can trail the clients by a moment, so ask again until the STOR is in it, for up to 10 s.
async Task<List<string>> WaitForTheStoreCommandAsync()
{
    List<string> commands = [];
    Stopwatch waited = Stopwatch.StartNew();
    while (true)
    {
        bool hasStoreCommand = commands.Any(command => command.StartsWith("STOR", StringComparison.Ordinal));
        bool hasWaitedLongEnough = waited.Elapsed.TotalSeconds >= 10;
        if (hasStoreCommand || hasWaitedLongEnough)
        {
            return commands;
        }

        commands = await ReadTransferCommandsAsync();
        await Task.Delay(100);
    }
}

async Task<List<string>> ReadTransferCommandsAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
    });
    JsonElement chunks = recorded.StructuredContent!.Value.GetProperty("exchanges")[0].GetProperty("chunks");
    return chunks.EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(chunk => chunk.GetProperty("data").GetString()!.TrimEnd('\r', '\n'))
        .Where(line => line.StartsWith("TYPE", StringComparison.Ordinal) || line.StartsWith("STOR", StringComparison.Ordinal))
        .ToList();
}

// One curl-mcp call: curl with these arguments. The answer is text, JSON, and a failed run is still an answer.
async Task<JsonElement> CurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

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

static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
