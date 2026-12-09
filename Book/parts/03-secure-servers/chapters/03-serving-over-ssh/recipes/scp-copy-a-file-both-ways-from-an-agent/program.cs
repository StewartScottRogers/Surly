// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent copies a file over SCP to a server it starts with surl-mcp, and back, using curl-mcp, over
// the official MCP SDK. It pins the host key first. Run: dotnet run program.cs
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

string pin = PinFromPublicKeyFile("host_key.pub");
string wrongPin = "AAAABAzsMLXmAESKRY/jCK1EsFDDrPxgp5uKStD2LC8";

StartedServer main = await StartServerAsync(surl, shouldAllowUploads: true);
await RunCurlAsync(curl, "upload", pin, "s3cret", "-T", "deploy.txt", $"{main.Url}deploy.txt");
await ShowStoredFilesAsync(surl, main.Id);
await RunCurlAsync(curl, "download", pin, "s3cret", $"{main.Url}deploy.txt");
await RunCurlAsync(curl, "wrong pin", wrongPin, "s3cret", $"{main.Url}deploy.txt");
await RunCurlAsync(curl, "wrong password", pin, "wrong", $"{main.Url}deploy.txt");

StartedServer readOnly = await StartServerAsync(surl, shouldAllowUploads: false);
await RunCurlAsync(curl, "uploads off", pin, "s3cret", "-T", "deploy.txt", $"{readOnly.Url}deploy.txt");
await RunCurlAsync(curl, "uploads off, download", pin, "s3cret", $"{readOnly.Url}hello.txt");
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

// The pin, made from host_key.pub: the SHA-256 of the key's blob, in base64 without padding, as
// ssh-keygen -l writes it (curl --hostpubsha256).
static string PinFromPublicKeyFile(string publicKeyFile)
{
    string encodedKeyBlob = File.ReadAllText(publicKeyFile).Split(' ')[1];
    byte[] fingerprint = SHA256.HashData(Convert.FromBase64String(encodedKeyBlob));
    return Convert.ToBase64String(fingerprint).TrimEnd('=');
}

// surl-mcp: an scp:// server on a free port with the host key from host_key, one account, one file in memory.
static async Task<StartedServer> StartServerAsync(McpClient surl, bool shouldAllowUploads)
{
    string[] surlArguments = shouldAllowUploads
        ? ["--hostkey", "host_key", "--user", "alice:s3cret", "--allow-uploads"]
        : ["--hostkey", "host_key", "--user", "alice:s3cret"];
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "scp://127.0.0.1:0" },
        ["arguments"] = surlArguments,
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;
    return new StartedServer(serverId, serverUrl);
}

// curl-mcp's curl tool runs curl's own arguments and answers in text, as JSON. The pin checks the host key.
static async Task RunCurlAsync(
    McpClient curl, string label, string hostKeyPin, string password, params string[] transferArguments)
{
    string[] curlArguments = new[] { "-s", "-S", "-u", $"alice:{password}", "--hostpubsha256", hostKeyPin }
        .Concat(transferArguments)
        .ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments,
    });

    using JsonDocument answer = ReadJsonAnswer(result);
    string output = ReadOutput(answer, "standardOutput").Replace("\r", "").Replace('\n', ' ').TrimEnd();
    string errorMessage = ReadOutput(answer, "standardError").Trim();
    int exitCode = answer.RootElement.GetProperty("exitCode").GetInt32();
    Console.WriteLine($"{label}: [{output}] exit {exitCode} {errorMessage}".TrimEnd());
}

// surl-mcp can read the server's store back, bypassing the protocol.
static async Task ShowStoredFilesAsync(McpClient surl, string serverId)
{
    CallToolResult stored = await surl.CallToolAsync("list_files", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/",
    });
    string storedFiles = stored.Content.OfType<TextContentBlock>().Single().Text;
    Console.WriteLine($"server holds: {storedFiles}");
}

static string ReadOutput(JsonDocument answer, string outputName) =>
    answer.RootElement.GetProperty(outputName).GetProperty("content").GetString()!;

static JsonDocument ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText);
}

record StartedServer(string Id, string Url);
