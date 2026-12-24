// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests a client that resumes broken uploads: it starts a surl-mcp server that takes them,
// adds a fault that breaks the first append, runs the client, here curl through curl-mcp, and reads
// back the file and the offsets the client appended from.
// Run: dotnet run take-uploads.cs -- <scenario>
//   broken    break the first append after 40 bytes
//   expired   break it, and keep the client waiting until the upload has expired
//   off       the same break on a server without --resumable-uploads
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

string[] takingUploads = ["--allow-uploads", "--allow-anonymous"];
string[] serverArguments = scenario switch
{
    "off" => takingUploads,
    "expired" => [.. takingUploads, "--resumable-uploads", "--resumable-upload-lifetime", "12"],
    _ => [.. takingUploads, "--resumable-uploads"],
};
(string serverId, string serverUrl) = await StartServerAsync(serverArguments);

string uploadMethod = scenario == "off" ? "PUT" : "PATCH";
await AddFaultAsync($"drop;after-received-bytes=40;command={uploadMethod};times=1");
if (scenario == "expired")
{
    await AddFaultAsync("delay;stage=command;command=HEAD;ms=20000;times=1");
}

await UploadAsync("report.txt");
await ReportStoredFileAsync("report.txt");
await ReportOffsetsAsync();
return 0;

async Task<(string Id, string Url)> StartServerAsync(string[] surlArguments)
{
    CallToolResult started = await CallSurlAsync("start_server", new()
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = surlArguments,
    });
    JsonElement server = started.StructuredContent!.Value;
    return (server.GetProperty("server_id").GetString()!, server.GetProperty("bound_urls")[0].GetString()!);
}

async Task AddFaultAsync(string fault)
{
    CallToolResult added = await CallSurlAsync("add_fault", new() { ["server_id"] = serverId, ["fault"] = fault });
    Console.WriteLine($"add_fault {fault}: tool error: {(added.IsError == true ? "yes" : "no")}");
}

// The client the agent tests. When it fails, its message is in standardError.
async Task UploadAsync(string fileName)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-sS", "--resumable-upload", "-T", fileName, serverUrl },
    });
    JsonElement answer = JsonDocument.Parse(TextOf(result)).RootElement;
    Console.WriteLine($"curl: exitCode {answer.GetProperty("exitCode")}");
    Console.Write(answer.GetProperty("standardError").GetProperty("content").GetString()!.ReplaceLineEndings("\n"));
}

async Task ReportStoredFileAsync(string fileName)
{
    CallToolResult result = await CallSurlAsync("read_file", new() { ["server_id"] = serverId, ["path"] = $"/{fileName}" });
    if (result.IsError == true)
    {
        Console.WriteLine($"read_file: tool error: {TextOf(result)}");
        return;
    }

    JsonElement file = result.StructuredContent!.Value;
    Console.WriteLine($"read_file: {file.GetProperty("byte_count")} bytes of {new FileInfo(fileName).Length}");
}

// The Upload-Offset of each append the server was sent, from its record of what crossed the connection.
async Task ReportOffsetsAsync()
{
    CallToolResult result = await CallSurlAsync("get_exchanges", new() { ["server_id"] = serverId });
    string record = result.StructuredContent!.Value.GetRawText();
    IEnumerable<string> offsets = Regex.Matches(record, @"PATCH /\.surl-uploads/.*?Upload-Offset: (\d+)")
        .Select(append => append.Groups[1].Value);
    Console.WriteLine($"appended from: {string.Join(", ", offsets.DefaultIfEmpty("nothing"))}");
}

async Task<CallToolResult> CallSurlAsync(string tool, Dictionary<string, object?> toolArguments) =>
    await surl.CallToolAsync(tool, toolArguments);

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
static async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = Directory.GetCurrentDirectory() },
    });
    return await McpClient.CreateAsync(transport);
}
