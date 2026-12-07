// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent waits for a file an app uploaded to one surl-mcp server and hands it to a second one,
// so the next stage of a test can fetch it. Run: dotnet run program.cs -- <case>
//   solution   a text report: upload, wait, read_file, put_file, then fetch over HTTP and FTP
//   binary     a 300-byte file that is not text, handed over as base64
//   events     the second server's record of the hand-over
//   missing    nothing was uploaded: the wait times out and read_file is a tool error
//   wait-first the wait is sent before the upload
//   put-twice  a second put_file over the same path
//   put-both   put_file given both text and base64
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The app's file: a text report, or bytes that are not text.
bool isBinary = scenario == "binary";
string fileName = isBinary ? "blob.bin" : "report.txt";
if (isBinary)
{
    WriteBytesThatAreNotText(Path.Combine(workingFolder, fileName));
}

ServerOne serverOne = await StartServerOneAsync(surl);
ServerTwo serverTwo = await StartServerTwoAsync(surl);

// In wait-first the wait is sent before the upload and answers when the upload happens.
Task<JsonElement>? earlyWait = scenario == "wait-first" ? WaitForUploadAsync(surl, serverOne, 5000) : null;
if (scenario != "missing")
{
    await UploadAsTheAppAsync(curl, serverOne, fileName);
}

// The agent waits for the file to arrive, with a bound, instead of reading the store and hoping.
int timeoutMs = scenario == "missing" ? 300 : 5000;
Task<JsonElement> waiting = earlyWait ?? WaitForUploadAsync(surl, serverOne, timeoutMs);
JsonElement waited = await waiting;
if (!waited.TryGetProperty("event", out JsonElement arrived))
{
    await ReportNothingArrivedAsync(surl, serverOne, fileName, waited);
    return 0;
}

PrintArrival(arrived);
await HandOverAsync(surl, curl, serverOne, serverTwo, fileName);
await FetchAsTheNextStageAsync(curl, serverTwo, Path.Combine(workingFolder, fileName), fileName);

switch (scenario)
{
    case "events":
        await ShowStoreChangesAsync(surl, serverOne, serverTwo);
        break;
    case "put-twice":
        await PutASecondVersionAsync(surl, curl, serverTwo, fileName);
        break;
    case "put-both":
        await PutBothTextAndBase64Async(surl, serverTwo);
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

static void WriteBytesThatAreNotText(string filePath)
{
    byte[] bytes = Enumerable
        .Range(0, 300)
        .Select(i => (byte)(i * 7 + 200))
        .ToArray();
    File.WriteAllBytes(filePath, bytes);
}

// Server one takes the app's upload. It has an in folder to write into.
static async Task<ServerOne> StartServerOneAsync(McpClient surl)
{
    var storedFiles = new Dictionary<string, string> { ["in/README.txt"] = "Uploads go here.\n" };
    JsonElement started = await StartServerAsync(surl, ["http://127.0.0.1:0"], storedFiles, "--allow-anonymous", "--allow-uploads");
    string serverId = started.GetProperty("server_id").GetString()!;
    string url = started.GetProperty("bound_urls")[0].GetString()!;
    return new ServerOne(serverId, url);
}

// Server two is where the next stage looks, over HTTP and FTP.
static async Task<ServerTwo> StartServerTwoAsync(McpClient surl)
{
    JsonElement started = await StartServerAsync(surl, ["http://127.0.0.1:0", "ftp://127.0.0.1:0"], [], "--allow-anonymous");
    string serverId = started.GetProperty("server_id").GetString()!;
    JsonElement boundUrls = started.GetProperty("bound_urls");
    string httpUrl = boundUrls[0].GetString()!;
    string ftpUrl = boundUrls[1].GetString()!;
    return new ServerTwo(serverId, httpUrl, ftpUrl);
}

// The app: curl uploads the file to server one.
static async Task UploadAsTheAppAsync(McpClient curl, ServerOne serverOne, string fileName)
{
    string uploadUrl = serverOne.Url + "in/" + fileName;
    JsonElement ran = await CallAsync(curl, "curl", new()
    {
        ["args"] = new[] { "-s", "-T", fileName, "-o", "reply.txt", "-w", "%{http_code}", uploadUrl },
    });
    string? statusCode = ran.GetProperty("standardOutput").GetProperty("content").GetString();
    Console.WriteLine($"app upload: {statusCode}");
}

static void PrintArrival(JsonElement arrived)
{
    string? change = arrived.GetProperty("change").GetString();
    string? name = arrived.GetProperty("name").GetString();
    Console.WriteLine($"wait_for_event: {change} {name} {arrived.GetProperty("byte_count")} bytes");
}

static async Task ReportNothingArrivedAsync(McpClient surl, ServerOne serverOne, string fileName, JsonElement waited)
{
    Console.WriteLine($"wait_for_event: timed_out {waited.GetProperty("timed_out")}");
    CallToolResult missing = await surl.CallToolAsync("read_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverOne.ServerId,
        ["path"] = "/in/" + fileName,
    });
    string toolError = missing.IsError == true ? "yes" : "no";
    string reason = missing.Content.OfType<TextContentBlock>().Single().Text;
    Console.WriteLine($"read_file: tool error {toolError}, {reason}");
}

// Read it from server one, and put it into server two exactly as read: text as text, anything else as base64.
static async Task HandOverAsync(McpClient surl, McpClient curl, ServerOne serverOne, ServerTwo serverTwo, string fileName)
{
    JsonElement file = await CallAsync(surl, "read_file", new()
    {
        ["server_id"] = serverOne.ServerId,
        ["path"] = "/in/" + fileName,
    });
    bool isText = file.TryGetProperty("text", out _);
    string contentKey = isText ? "text" : "base64";
    Console.WriteLine($"read_file: {contentKey}, {file.GetProperty("byte_count")} bytes");

    (int statusBefore, _) = await FetchAsync(curl, serverTwo.HttpUrl + "handed/" + fileName);
    Console.WriteLine($"before put_file, server two: {statusBefore}");

    var putArguments = new Dictionary<string, object?>
    {
        ["server_id"] = serverTwo.ServerId,
        ["path"] = "/handed/" + fileName,
    };
    putArguments[contentKey] = file.GetProperty(contentKey).GetString();
    await CallAsync(surl, "put_file", putArguments);
}

// The next stage fetches it from server two.
static async Task FetchAsTheNextStageAsync(McpClient curl, ServerTwo serverTwo, string uploadedFilePath, string fileName)
{
    (int httpStatus, byte[] httpBytes) = await FetchAsync(curl, serverTwo.HttpUrl + "handed/" + fileName);
    byte[] uploadedHash = SHA256.HashData(File.ReadAllBytes(uploadedFilePath));
    bool isSameAsUpload = SHA256.HashData(httpBytes).SequenceEqual(uploadedHash);
    Console.WriteLine($"fetch over http: {httpStatus}, {httpBytes.Length} bytes, same as the upload: {isSameAsUpload}");

    (int ftpStatus, byte[] ftpBytes) = await FetchAsync(curl, serverTwo.FtpUrl + "handed/" + fileName);
    bool isFtpSameAsUpload = ftpBytes.SequenceEqual(httpBytes);
    Console.WriteLine($"fetch over ftp: {ftpStatus}, {ftpBytes.Length} bytes, same as the upload: {isFtpSameAsUpload}");
}

static async Task ShowStoreChangesAsync(McpClient surl, ServerOne serverOne, ServerTwo serverTwo)
{
    JsonElement twoEvents = await StoreChangesAsync(surl, serverTwo.ServerId);
    foreach (JsonElement storeChange in twoEvents.GetProperty("events").EnumerateArray())
    {
        string? change = storeChange.GetProperty("change").GetString();
        string? name = storeChange.GetProperty("name").GetString();
        Console.WriteLine($"server two store_changed: {change} {name}");
    }

    JsonElement oneEvents = await StoreChangesAsync(surl, serverOne.ServerId);
    Console.WriteLine($"server one store_changed: {oneEvents.GetProperty("events").GetArrayLength()}");
}

static async Task<JsonElement> StoreChangesAsync(McpClient surl, string serverId) => await CallAsync(surl, "get_events", new()
{
    ["server_id"] = serverId,
    ["kinds"] = new[] { "store_changed" },
});

// put_file over a path that is there replaces it.
static async Task PutASecondVersionAsync(McpClient surl, McpClient curl, ServerTwo serverTwo, string fileName)
{
    await CallAsync(surl, "put_file", new()
    {
        ["server_id"] = serverTwo.ServerId,
        ["path"] = "/handed/" + fileName,
        ["text"] = "second version\n",
    });
    (int status, byte[] secondVersion) = await FetchAsync(curl, serverTwo.HttpUrl + "handed/" + fileName);
    string secondText = Encoding.UTF8.GetString(secondVersion).TrimEnd();
    Console.WriteLine($"fetch after a second put_file: {status}, {secondText}");
}

// put_file takes text or base64, not both.
static async Task PutBothTextAndBase64Async(McpClient surl, ServerTwo serverTwo)
{
    CallToolResult both = await surl.CallToolAsync("put_file", new Dictionary<string, object?>
    {
        ["server_id"] = serverTwo.ServerId,
        ["path"] = "/handed/both.txt",
        ["text"] = "a",
        ["base64"] = "YQ==",
    });
    string toolError = both.IsError == true ? "yes" : "no";
    string reason = both.Content.OfType<TextContentBlock>().Single().Text;
    Console.WriteLine($"put_file with both: tool error {toolError}, {reason}");
}

// The wait for the upload: the first change under /in, or timed_out true after timeout_ms.
static async Task<JsonElement> WaitForUploadAsync(McpClient surl, ServerOne serverOne, int timeoutMs) => await CallAsync(surl, "wait_for_event", new()
{
    ["server_id"] = serverOne.ServerId,
    ["store"] = "content",
    ["name"] = "/in",
    ["timeout_ms"] = timeoutMs,
});

// start_server answers its structured content: server_id and bound_urls.
static async Task<JsonElement> StartServerAsync(McpClient surl, string[] listenUrls, Dictionary<string, string> files, params string[] options) =>
    await CallAsync(surl, "start_server", new() { ["listen_urls"] = listenUrls, ["arguments"] = options, ["files"] = files });

// A tool call answered as structured content, or as text JSON for curl-mcp.
static async Task<JsonElement> CallAsync(McpClient client, string tool, Dictionary<string, object?> arguments)
{
    CallToolResult result = await client.CallToolAsync(tool, arguments);
    if (result.StructuredContent is JsonElement structuredContent)
    {
        return structuredContent;
    }

    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}

// transfer answers the status and the body as text or, for bytes that are not text, base64.
static async Task<(int Status, byte[] Body)> FetchAsync(McpClient curl, string url)
{
    JsonElement answer = await CallAsync(curl, "transfer", new() { ["url"] = url, ["timeoutSeconds"] = 20 });
    JsonElement body = answer.GetProperty("body");
    int status = answer.GetProperty("statusCode").GetInt32();
    if (body.ValueKind != JsonValueKind.Object)
    {
        return (status, []);
    }

    string content = body.GetProperty("content").GetString()!;
    bool isBase64 = body.GetProperty("isBase64").GetBoolean();
    byte[] bytes = isBase64 ? Convert.FromBase64String(content) : Encoding.UTF8.GetBytes(content);
    return (status, bytes);
}

record ServerOne(string ServerId, string Url);

record ServerTwo(string ServerId, string HttpUrl, string FtpUrl);
