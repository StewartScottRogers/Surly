// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent downloads a file with curl-mcp and keeps it only if its SHA-256 is the published one;
// surl-mcp serves the file and, in one scenario, changes it.
// Run: dotnet run fetch-verified.cs -- <case>
//   match         download tool-1.0.bin and check it against the published digest (the default)
//   wrong-digest  check the same download against another digest
//   changed       keep a good copy, change the served file with put_file, and download it again
//   missing       download a file the server does not have
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string PublishedDigest = "0e2fb8e221331b806feda5547ebd3fa59614053f86f9f0d92b8e840976e0e80c";
const string OtherDigest = "3a781f0b1f6c0a682e41bd887f6307082508282ab9c96d8a6bf1dc62f0a237c2";
const int RefusedByContent = 1;
const int RefusedByStatus = 22;

string scenario = args.Length > 0 ? args[0] : "match";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["tool-1.0.bin"] = "installer for tool 1.0\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

return scenario switch
{
    "wrong-digest" => await FetchVerifiedAsync("tool-1.0.bin", OtherDigest, "other.bin"),
    "changed" => await FetchAgainAfterTheServedFileChangesAsync(),
    "missing" => await FetchAFileTheServerDoesNotHaveAsync(),
    _ => await FetchVerifiedAsync("tool-1.0.bin", PublishedDigest, "tool-1.0.bin"),
};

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

async Task<int> FetchAgainAfterTheServedFileChangesAsync()
{
    await FetchVerifiedAsync("tool-1.0.bin", PublishedDigest, "tool-1.0.bin");
    await surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = startedServer.GetProperty("server_id").GetString(),
        ["path"] = "/tool-1.0.bin",
        ["text"] = "installer for tool 1.0, with something added\n",
    });

    int exitCode = await FetchVerifiedAsync("tool-1.0.bin", PublishedDigest, "tool-1.0.bin");
    string keptContent = File.ReadAllText("tool-1.0.bin").TrimEnd();
    Console.WriteLine($"on disk: tool-1.0.bin {keptContent}");
    return exitCode;
}

async Task<int> FetchAFileTheServerDoesNotHaveAsync()
{
    int exitCode = await FetchVerifiedAsync("tool-2.0.bin", PublishedDigest, "tool-2.0.bin");
    string fileState = File.Exists("tool-2.0.bin") ? "written" : "missing";
    Console.WriteLine($"on disk: tool-2.0.bin {fileState}");
    return exitCode;
}

// Downloads path with transfer, hashes the body's bytes, and writes file only if the digest matches.
async Task<int> FetchVerifiedAsync(string path, string expectedDigest, string file)
{
    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = serverUrl + path });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    int statusCode = answer.GetProperty("statusCode").GetInt32();
    JsonElement body = answer.GetProperty("body");

    if (statusCode >= 400)
    {
        Console.WriteLine($"refused {file}: statusCode {statusCode}");
        return RefusedByStatus;
    }

    // A body cut short would hash wrong: check it all came back before trusting the digest.
    bool isTruncated = body.GetProperty("isTruncated").GetBoolean();
    if (isTruncated)
    {
        Console.WriteLine($"refused {file}: body truncated at {body.GetProperty("returnedBytes")} of {body.GetProperty("totalBytes")} bytes");
        return RefusedByContent;
    }

    byte[] bytes = BytesOf(body);
    string actualDigest = Convert.ToHexStringLower(SHA256.HashData(bytes));
    if (actualDigest != expectedDigest)
    {
        Console.WriteLine($"refused {file}: SHA-256 is {actualDigest}, not {expectedDigest}");
        return RefusedByContent;
    }

    File.WriteAllBytes(file, bytes);
    Console.WriteLine($"kept {file}: SHA-256 {actualDigest}, {bytes.Length} bytes");
    return 0;
}

// transfer returns text as it is and anything that is not valid UTF-8 as base64.
static byte[] BytesOf(JsonElement body)
{
    string content = body.GetProperty("content").GetString()!;
    bool isBase64 = body.GetProperty("isBase64").GetBoolean();
    if (isBase64)
    {
        return Convert.FromBase64String(content);
    }

    return Encoding.UTF8.GetBytes(content);
}
