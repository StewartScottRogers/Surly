// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent serves a file over TFTP with surl-mcp and fetches it with curl-mcp, over the official MCP SDK.
// Run: dotnet run fetch-tftp.cs [-- <case>]
//   fetch         the curl tool downloads hello.txt, and surl-mcp's record shows the read request (the default)
//   transfer      the transfer tool downloads the same file
//   save          the curl tool saves the file with -o into the folder it is confined to
//   missing       a file the server does not have
//   dot-file      a file whose name begins with a dot, which the server holds but does not serve
//   upload        curl -T to a server that was not told to accept uploads
//   upload-on     curl -T to a server started with --allow-uploads, then read the file back from its store
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
File.WriteAllText("upload.txt", "sent by the agent\n");
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: a TFTP server on a free UDP port, with two files in memory. Uploads are off unless the
// run is "upload-on", which passes surl's option of that name as surl's own words.
bool shouldAllowUploads = scenario == "upload-on";
string[] surlOptions = shouldAllowUploads ? new[] { "--allow-uploads" } : Array.Empty<string>();
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "tftp://127.0.0.1:0" },
    ["arguments"] = surlOptions,
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n", [".secret"] = "not for you\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverRootUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

switch (scenario)
{
    case "fetch":
        await FetchAndShowReadRequestAsync(surl, curl, serverId, serverRootUrl);
        break;
    case "transfer":
        await FetchWithTransferAsync(curl, serverRootUrl);
        break;
    case "save":
        await SaveToFileAsync(curl, serverRootUrl);
        break;
    case "missing" or "dot-file":
        string refusedFileName = scenario == "missing" ? "missing.txt" : ".secret";
        await FetchRefusedFileAsync(curl, serverRootUrl, refusedFileName);
        break;
    case "upload" or "upload-on":
        await UploadAsync(surl, curl, serverId, serverRootUrl, shouldAllowUploads);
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

static async Task FetchAndShowReadRequestAsync(McpClient surl, McpClient curl, string serverId, string serverRootUrl)
{
    JsonElement fetched = await RunCurlAsync(curl, ["-s", serverRootUrl + "hello.txt"]);
    Console.WriteLine($"exit: {fetched.GetProperty("exitCode")}");
    Console.Write(fetched.GetProperty("standardOutput").GetProperty("content").GetString());

    // The first packet the server received, a TFTP read request: opcode 1, the file name, the mode.
    JsonElement record = await ReadSettledExchangesAsync(surl, serverId, HasAnyExchange);
    JsonElement firstChunk = record.GetProperty("exchanges")[0].GetProperty("chunks")[0];
    byte[] packet = Convert.FromBase64String(firstChunk.GetProperty("data").GetString()!);
    string[] fields = Encoding.ASCII.GetString(packet[2..]).Split('\0');
    Console.WriteLine($"server received: opcode {packet[1]}, {fields[0]}, {fields[1]}");
}

// transfer describes the request by fields; a TFTP answer has no HTTP status, so statusCode is 0.
static async Task FetchWithTransferAsync(McpClient curl, string serverRootUrl)
{
    var transferArguments = new Dictionary<string, object?> { ["url"] = serverRootUrl + "hello.txt" };
    CallToolResult transferred = await curl.CallToolAsync("transfer", transferArguments);
    JsonElement answer = ReadJsonAnswer(transferred);
    Console.WriteLine($"statusCode: {answer.GetProperty("statusCode")}");
    Console.Write(answer.GetProperty("body").GetProperty("content").GetString());
}

static async Task SaveToFileAsync(McpClient curl, string serverRootUrl)
{
    JsonElement saved = await RunCurlAsync(curl, ["-s", "-o", "copy.txt", serverRootUrl + "hello.txt"]);
    Console.WriteLine($"exit: {saved.GetProperty("exitCode")}");
    Console.Write(File.ReadAllText("copy.txt"));
}

static async Task FetchRefusedFileAsync(McpClient curl, string serverRootUrl, string fileName)
{
    JsonElement refused = await RunCurlAsync(curl, ["-s", serverRootUrl + fileName]);
    Console.WriteLine($"exit: {refused.GetProperty("exitCode")}, {refused.GetProperty("failure").GetProperty("text")}");
}

static async Task UploadAsync(McpClient surl, McpClient curl, string serverId, string serverRootUrl, bool areUploadsAllowed)
{
    JsonElement uploaded = await RunCurlAsync(curl, ["-s", "-T", "upload.txt", serverRootUrl + "upload.txt"]);
    Console.WriteLine($"exit: {uploaded.GetProperty("exitCode")}");
    if (!areUploadsAllowed)
    {
        Console.WriteLine(uploaded.GetProperty("failure").GetProperty("text"));
        return;
    }

    // The file the server now holds, read through surl-mcp's own tool. The store can trail curl by
    // a moment, so ask again until the file is there, for up to 10 s.
    CallToolResult stored = await ReadStoredUploadAsync(surl, serverId);
    Stopwatch waited = Stopwatch.StartNew();
    while (stored.IsError == true && waited.Elapsed.TotalSeconds < 10)
    {
        await Task.Delay(100);
        stored = await ReadStoredUploadAsync(surl, serverId);
    }

    Console.Write(stored.StructuredContent!.Value.GetProperty("text").GetString());
}

static async Task<CallToolResult> ReadStoredUploadAsync(McpClient surl, string serverId)
{
    var readArguments = new Dictionary<string, object?> { ["server_id"] = serverId, ["path"] = "/upload.txt" };
    return await surl.CallToolAsync("read_file", readArguments);
}

// One curl-mcp call: curl with these arguments. The answer is text, JSON, and a failed run is still an answer.
static async Task<JsonElement> RunCurlAsync(McpClient curl, string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    return ReadJsonAnswer(result);
}

static bool HasAnyExchange(JsonElement record)
{
    return record.GetProperty("exchanges").GetArrayLength() > 0;
}

// get_exchanges, asked again until the record holds what isReady looks for and two answers 100 ms apart
// agree: the server's record can trail curl by a moment. At most 10 s, then the last answer.
static async Task<JsonElement> ReadSettledExchangesAsync(McpClient surl, string serverId, Func<JsonElement, bool> isReady)
{
    var exchangeArguments = new Dictionary<string, object?> { ["server_id"] = serverId, ["after_exchange_id"] = 0 };
    JsonElement lastRecord = default;
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        CallToolResult result = await surl.CallToolAsync("get_exchanges", exchangeArguments);
        JsonElement record = result.StructuredContent!.Value.Clone();
        bool hasLastRecord = lastRecord.ValueKind != JsonValueKind.Undefined;
        if (isReady(record) && hasLastRecord && record.GetRawText() == lastRecord.GetRawText())
        {
            return record;
        }

        lastRecord = record;
        await Task.Delay(100);
    }

    return lastRecord;
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
