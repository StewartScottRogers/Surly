// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a surl-mcp TFTP server and uploads to it with curl-mcp's curl tool, over the official MCP SDK.
// Run: dotnet run upload.cs [-- SCENARIO]
//   stored (the default), read-back, overwrite, several-blocks, several-blocks-read-back, no-subfolders,
//   no-dot-files, uploads-off, uploads-off-error-two, uploads-off-nothing-kept, over-the-limit, over-the-limit-kept-nothing
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "stored";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. The local files to send lie in it.
string workingFolder = Directory.GetCurrentDirectory();
File.WriteAllText("r1.cfg", "hostname r1\n");
File.WriteAllText("r2.cfg", "hostname r2\n");
File.WriteAllText("big.bin", new string('a', 1300));
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// A TFTP server on a free UDP port. Its arguments are surl's own: uploads on, except for the uploads-off
// scenarios, and a size limit for the over-the-limit ones.
string[] serverArguments = scenario switch
{
    _ when scenario.StartsWith("uploads-off") => [],
    _ when scenario.StartsWith("over-the-limit") => ["--allow-uploads", "--max-filesize", "1000"],
    _ => ["--allow-uploads"],
};
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "tftp://127.0.0.1:0" },
    ["arguments"] = serverArguments,
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;

Task scenarioRun = scenario switch
{
    "stored" => UploadAndShowStoredAsync(),
    "read-back" => UploadAndReadBackAsync(),
    "overwrite" => OverwriteAndShowStoredAsync(),
    "several-blocks" => UploadSeveralBlocksAsync(),
    "several-blocks-read-back" => UploadSeveralBlocksAndReadBackAsync(),
    "no-subfolders" => ShowUploadAsync("r1.cfg", "configs/r1.cfg"),
    "no-dot-files" => ShowUploadAsync("r1.cfg", ".hidden"),
    "uploads-off" => ShowUploadAsync("r1.cfg", "router.cfg"),
    "uploads-off-error-two" => ShowErrorPacketAsync(),
    "uploads-off-nothing-kept" => UploadAndShowNothingKeptAsync("r1.cfg", "router.cfg"),
    "over-the-limit" => ShowUploadAsync("big.bin", "big.bin"),
    "over-the-limit-kept-nothing" => UploadAndShowNothingKeptAsync("big.bin", "big.bin"),
    _ => Task.CompletedTask,
};
await scenarioRun;
return 0;

async Task UploadAndShowStoredAsync()
{
    Console.WriteLine(await UploadAsync("r1.cfg", "router.cfg"));
    Console.Write($"stored: {await ReadStoredAsync("router.cfg")}");
}

async Task UploadAndReadBackAsync()
{
    await UploadAsync("r1.cfg", "router.cfg");

    // transfer reads a URL; a TFTP answer has no HTTP status, so statusCode is 0.
    CallToolResult read = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = serverUrl + "router.cfg" });
    string answerText = read.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement transferAnswer = JsonDocument.Parse(answerText).RootElement;
    string readBack = transferAnswer.GetProperty("body").GetProperty("content").GetString()!;
    Console.Write($"read: {readBack}");
}

async Task OverwriteAndShowStoredAsync()
{
    await UploadAsync("r1.cfg", "router.cfg");
    await UploadAsync("r2.cfg", "router.cfg");
    Console.Write($"stored: {await ReadStoredAsync("router.cfg")}");
}

async Task UploadSeveralBlocksAsync()
{
    Console.WriteLine(await UploadAsync("big.bin", "big.bin"));
    string storedText = await ReadStoredAsync("big.bin");
    Console.WriteLine($"stored: {storedText.Length} bytes");
}

async Task UploadSeveralBlocksAndReadBackAsync()
{
    await UploadAsync("big.bin", "big.bin");
    await RunCurlAsync(["-s", "-S", "-o", "copy.bin", serverUrl + "big.bin"]);
    Console.WriteLine($"read: {new FileInfo("copy.bin").Length} bytes");
}

async Task ShowUploadAsync(string localFile, string remoteName)
{
    Console.WriteLine(await UploadAsync(localFile, remoteName));
}

async Task UploadAndShowNothingKeptAsync(string localFile, string remoteName)
{
    await UploadAsync(localFile, remoteName);
    Console.WriteLine($"stored: {await ReadStoredAsync(remoteName)}");
}

async Task ShowErrorPacketAsync()
{
    await UploadAsync("r1.cfg", "router.cfg");
    byte[] errorPacket = await WaitForErrorPacketAsync();
    int errorCode = errorPacket[2] * 256 + errorPacket[3];
    Console.WriteLine($"server sent: opcode {errorPacket[1]}, error {errorCode}");
}

// curl -T: the answer is the exit code, then curl's message when it failed.
async Task<string> UploadAsync(string localFile, string remoteName)
{
    JsonElement answer = await RunCurlAsync(["-s", "-S", "-T", localFile, serverUrl + remoteName]);
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    if (exitCode == 0)
    {
        return "exit code 0";
    }

    string message = answer.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    return $"exit code {exitCode}, {message}";
}

// What the server holds under a name, read from its store with surl-mcp's read_file.
async Task<string> ReadStoredAsync(string remoteName)
{
    CallToolResult read = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/" + remoteName,
    });
    if (read.IsError is true)
    {
        return "(nothing)";
    }

    return read.StructuredContent!.Value.GetProperty("text").GetString()!;
}

// The record can trail curl by a moment, so ask again until the error packet is there, for up to 10 s.
async Task<byte[]> WaitForErrorPacketAsync()
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    byte[][] packets = await ReadSentPacketsAsync();
    while (!packets.Any(IsErrorPacket) && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        packets = await ReadSentPacketsAsync();
    }

    return packets.Single(IsErrorPacket);
}

// The datagrams the server sent in its first exchange, as get_exchanges holds them so far.
// get_exchanges gives each chunk as one datagram, in base64.
async Task<byte[][]> ReadSentPacketsAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    JsonElement exchanges = recorded.StructuredContent!.Value.GetProperty("exchanges");
    if (exchanges.GetArrayLength() == 0)
    {
        return [];
    }

    return exchanges[0]
        .GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "sent")
        .Select(chunk => Convert.FromBase64String(chunk.GetProperty("data").GetString()!))
        .ToArray();
}

// curl-mcp's curl tool: its answer is JSON with exitCode, standardOutput and standardError.
async Task<JsonElement> RunCurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

// A TFTP error packet is opcode 5, in its second byte, then a two-byte error code.
static bool IsErrorPacket(byte[] packet) => packet[1] == 5;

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
