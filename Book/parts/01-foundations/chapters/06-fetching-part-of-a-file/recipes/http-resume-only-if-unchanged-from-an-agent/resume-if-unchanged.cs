// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent downloads a file in two halves with curl-mcp, replaces it with surl-mcp's put_file in
// between, and resumes with If-Range, so a changed file comes back whole instead of being spliced.
// Run: dotnet run resume-if-unchanged.cs [-- <case>]
//   (none)       the file is replaced between the halves; the resume sends the ETag
//   unchanged    the file is left alone; the resume sends the ETag
//   no-if-range  the file is replaced; the resume sends Range alone
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "changed";
string version1 = MakeVersion(1);
string version2 = MakeVersion(2);

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

(string serverId, string serverUrl) = await StartRecordsServerAsync(surl, version1);
string fileUrl = serverUrl + "records.txt";

// The first half: bytes 0 to 99, standing in for a download that was interrupted. Keep the ETag.
TransferAnswer firstHalf = await TransferAsync(curl, fileUrl, ("Range", "bytes=0-99"));
Console.WriteLine($"first half: {firstHalf.Status}, {firstHalf.Body.Length} bytes, ETag {(firstHalf.ETag is null ? "missing" : "kept")}");
string localCopy = firstHalf.Body;

// The agent replaces the file between the halves.
if (scenario != "unchanged")
{
    CallToolResult put = await surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["path"] = "/records.txt",
        ["text"] = version2,
    });
    Console.WriteLine($"put_file: {put.StructuredContent!.Value.GetProperty("byte_count")} bytes");
}

// The second half: the rest, but only if the file is still the version the first half came from.
(string Name, string Value) range = ("Range", $"bytes={localCopy.Length}-");
(string Name, string Value) ifRange = ("If-Range", firstHalf.ETag!);
(string Name, string Value)[] resumeHeaders = scenario == "no-if-range" ? [range] : [range, ifRange];
TransferAnswer secondHalf = await TransferAsync(curl, fileUrl, resumeHeaders);
localCopy = secondHalf.Status switch
{
    206 => localCopy + secondHalf.Body,   // the same version: append
    200 => secondHalf.Body,               // a different version: the whole of it replaces the first half
    _ => throw new InvalidOperationException($"unexpected {secondHalf.Status}"),
};
Console.WriteLine($"second half: {secondHalf.Status}, {secondHalf.Body.Length} bytes");
Console.WriteLine($"result: {NameVersion(localCopy, version1, version2)}, {localCopy.Length} bytes");

// get_exchanges: each transfer is its own exchange; the last one's request head is the resume.
string resumeHead = await FindLastRequestHeadAsync(surl, serverId);
IEnumerable<string> conditionLines = resumeHead
    .Split("\r\n")
    .Where(line => line.StartsWith("Range:") || line.StartsWith("If-Range:"));
foreach (string line in conditionLines)
{
    bool carriesTheKeptETag = line == $"If-Range: {firstHalf.ETag}";
    string shownLine = carriesTheKeptETag ? "If-Range: <the ETag of the first half>" : line;
    Console.WriteLine($"server saw: {shownLine}");
}

return 0;

static string MakeVersion(int version)
{
    IEnumerable<string> lines = Enumerable
        .Range(0, 10)
        .Select(i => $"version {version} line {i:00}\n");
    return string.Concat(lines);
}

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

// The server holds version 1 of records.txt: 180 bytes, ten lines of eighteen.
static async Task<(string ServerId, string ServerUrl)> StartRecordsServerAsync(McpClient surl, string version1)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["records.txt"] = version1 },
    });
    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;
    return (serverId, serverUrl);
}

// curl-mcp transfer with extra headers; its answer is text, as JSON.
static async Task<TransferAnswer> TransferAsync(McpClient curl, string fileUrl, params (string Name, string Value)[] headers)
{
    JsonNode[] headerObjects = headers
        .Select(header => (JsonNode)new JsonObject { ["name"] = header.Name, ["value"] = header.Value })
        .ToArray();
    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = fileUrl,
        ["headers"] = new JsonArray(headerObjects),
        ["timeoutSeconds"] = 30,
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    string? etag = answer
        .GetProperty("headers")
        .EnumerateArray()
        .Where(header => header.GetProperty("name").GetString()!.Equals("ETag", StringComparison.OrdinalIgnoreCase))
        .Select(header => header.GetProperty("value").GetString())
        .FirstOrDefault();
    return new TransferAnswer(
        answer.GetProperty("statusCode").GetInt32(),
        answer.GetProperty("body").GetProperty("content").GetString()!,
        etag);
}

static string NameVersion(string localCopy, string version1, string version2)
{
    if (localCopy == version1)
    {
        return "version 1";
    }

    if (localCopy == version2)
    {
        return "version 2";
    }

    return "neither version";
}

static async Task<string> FindLastRequestHeadAsync(McpClient surl, string serverId)
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    JsonElement lastExchange = recorded.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .Last();
    return lastExchange
        .GetProperty("chunks")
        .EnumerateArray()
        .First(chunk => chunk.GetProperty("direction").GetString() == "received")
        .GetProperty("data")
        .GetString()!;
}

record TransferAnswer(int Status, string Body, string? ETag);
