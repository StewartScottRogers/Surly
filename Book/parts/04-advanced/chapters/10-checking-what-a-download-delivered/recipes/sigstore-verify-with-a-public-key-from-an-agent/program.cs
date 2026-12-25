// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent downloads a release through curl-mcp's curl tool with --sigstore-key, the publisher's public key, and keeps
// it only when curl exits 0; surl-mcp serves the release. Run: dotnet run program.cs -- <case>
//   signed       the key that signed the release (the default)
//   other-key    another publisher's key
//   changed      the right key, after put_file changes the served file
//   by-identity  no key, an identity instead
//   not-a-key    a file that is not a public key
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string ReleaseName = "tool-2.4.1.bin";
string caseName = args.Length > 0 ? args[0] : "signed";

// Both hosts are confined to this folder, which holds the keys, the bundle and the trusted root.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { [ReleaseName] = "tool 2.4.1, as released\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string releaseUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + ReleaseName;

if (caseName == "changed")
{
    await ChangeTheServedReleaseAsync();
}

return await DownloadSignedReleaseAsync();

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

async Task ChangeTheServedReleaseAsync()
{
    await surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/" + ReleaseName,
        ["text"] = "tool 2.4.1, as released, and something added\n",
    });
}

string[] SignerCheck()
{
    return caseName switch
    {
        "other-key" => ["--sigstore-key", "other.pub"],
        "by-identity" => ["--sigstore-identity", "release@example.org"],
        "not-a-key" => ["--sigstore-key", "trusted-root.json"],
        _ => ["--sigstore-key", "release.pub"],
    };
}

// curl writes the file only after every check passes, so a refusal leaves nothing under the name -o gives.
async Task<int> DownloadSignedReleaseAsync()
{
    string savedFile = $"{caseName}-{ReleaseName}";
    string[] curlArguments =
    [
        "-fsS", "--sigstore-bundle", ReleaseName + ".sigstore.json", "--sigstore-trusted-root", "trusted-root.json",
        .. SignerCheck(), "-o", savedFile, releaseUrl,
    ];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });

    // The answer is text, as JSON. A refusal has the same shape, with a nonzero exitCode.
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    Console.WriteLine($"exitCode {exitCode}");
    if (exitCode != 0)
    {
        Console.WriteLine(FirstErrorLine(answer));
    }

    string savedText = File.Exists(savedFile) ? File.ReadAllText(savedFile).TrimEnd() : "nothing";
    Console.WriteLine($"on disk: {savedText}");
    return exitCode;
}

static string FirstErrorLine(JsonElement answer)
{
    string errorText = answer.GetProperty("standardError").GetProperty("content").GetString()!;
    return errorText.Split('\n')[0].TrimEnd();
}
