// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent asks an FTP server for a file's size and date with curl -I through curl-mcp, checks in
// surl-mcp's record that nothing was downloaded, and decides whether to fetch, over the official MCP SDK.
// Run: dotnet run check-file.cs [-- copy|missing|refused]
//   (no argument) curl -I report.csv: its size and date, and the commands the server received
//   copy          download the file with -R and read the time of the local copy
//   missing       curl -I on a file that is not there
//   refused       curl -I on a server that accepts no anonymous login
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "ask";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();

CreateServedFolderWithReport();

await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

bool shouldAllowAnonymous = scenario != "refused";
JsonElement startedServer = await StartServerOverFolderAsync(surl, shouldAllowAnonymous);
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

switch (scenario)
{
    case "ask":
        await ReportHeadersAndCommandsAsync(surl, curl, serverId, serverUrl);
        break;
    case "copy":
        await ReportCopyDatesAsync(curl, serverUrl);
        break;
    case "missing":
        await ReportFailedHeadAsync(curl, serverUrl + "missing.csv");
        break;
    case "refused":
        await ReportFailedHeadAsync(curl, serverUrl + "report.csv");
        break;
}

return 0;

// The served folder: one file, dated 2 January 2024, 15:04:05 Coordinated Universal Time (UTC).
static void CreateServedFolderWithReport()
{
    Directory.CreateDirectory("site");
    File.WriteAllText("site/report.csv", "id,total\n1,10\n");
    File.SetLastWriteTimeUtc("site/report.csv", new DateTime(2024, 1, 2, 15, 4, 5, DateTimeKind.Utc));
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

// surl-mcp: an FTP server over the folder; --allow-anonymous is left out for the "refused" run.
static async Task<JsonElement> StartServerOverFolderAsync(McpClient surl, bool shouldAllowAnonymous)
{
    var surlArguments = new List<string> { "--directory", "site" };
    if (shouldAllowAnonymous)
    {
        surlArguments.Add("--allow-anonymous");
    }

    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
        ["arguments"] = surlArguments,
    });
    return started.StructuredContent!.Value;
}

static async Task ReportHeadersAndCommandsAsync(McpClient surl, McpClient curl, string serverId, string serverUrl)
{
    JsonElement headAnswer = await RunCurlAsync(curl, ["-s", "-I", serverUrl + "report.csv"]);
    string headers = ReadStreamText(headAnswer, "standardOutput");
    Console.Write(headers.Replace("\r\n", "\n"));

    // The commands the server received, from its own record.
    JsonElement recorded = await ReadSettledRecordAsync(surl, serverId);
    IEnumerable<string> commandNames = recorded
        .GetProperty("exchanges")[0]
        .GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(chunk => chunk.GetProperty("data").GetString()!.Split(' ', '\r')[0])
        .Where(name => name is "MDTM" or "SIZE" or "RETR" or "EPSV" or "PASV");
    Console.WriteLine($"commands: {string.Join(" ", commandNames)}");
}

static async Task ReportCopyDatesAsync(McpClient curl, string serverUrl)
{
    // -R gives the local copy the server's time; the folder curl-mcp writes in is its root.
    JsonElement copied = await RunCurlAsync(curl, ["-s", "-R", "-o", "copy.csv", serverUrl + "report.csv"]);
    Console.WriteLine($"exit: {copied.GetProperty("exitCode")}");
    Console.WriteLine($"copy dated: {File.GetLastWriteTimeUtc("copy.csv"):yyyy-MM-ddTHH:mm:ssZ}");

    // Without -R the copy is dated when it was written.
    await RunCurlAsync(curl, ["-s", "-o", "plain.csv", serverUrl + "report.csv"]);
    bool isPlainCopyDated2024 = File.GetLastWriteTimeUtc("plain.csv").Year == 2024;
    Console.WriteLine($"copy without -R dated 2024: {isPlainCopyDated2024}");
}

static async Task ReportFailedHeadAsync(McpClient curl, string fileUrl)
{
    JsonElement failed = await RunCurlAsync(curl, ["-s", "-I", fileUrl]);
    int headersLength = ReadStreamText(failed, "standardOutput").Length;
    Console.WriteLine($"exit: {failed.GetProperty("exitCode")}, headers: {headersLength}");
}

// One curl-mcp call: curl with these arguments. The answer is text, JSON.
static async Task<JsonElement> RunCurlAsync(McpClient curl, string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

static string ReadStreamText(JsonElement answer, string streamName) =>
    answer.GetProperty(streamName).GetProperty("content").GetString()!;

// get_exchanges, asked again until the newest exchange ends with a reply and two answers 100 ms apart
// agree: the server's record can trail curl by a moment. At most 10 s, then the last answer.
static async Task<JsonElement> ReadSettledRecordAsync(McpClient surl, string serverId)
{
    JsonElement previousAnswer = default;
    var waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["after_exchange_id"] = 0,
        });
        JsonElement answer = result.StructuredContent!.Value.Clone();
        bool hasPreviousAnswer = previousAnswer.ValueKind is not JsonValueKind.Undefined;
        bool isSettled = hasPreviousAnswer && answer.GetRawText() == previousAnswer.GetRawText();
        if (EndsWithReply(answer) && isSettled)
        {
            return answer;
        }

        previousAnswer = answer;
        await Task.Delay(100);
    }

    return previousAnswer;
}

// True once the newest exchange ends with something the server sent, as every finished exchange here does.
static bool EndsWithReply(JsonElement answer)
{
    JsonElement newestExchange = answer.GetProperty("exchanges").EnumerateArray().LastOrDefault();
    if (newestExchange.ValueKind is not JsonValueKind.Object)
    {
        return false;
    }

    JsonElement finalChunk = newestExchange.GetProperty("chunks").EnumerateArray().LastOrDefault();
    return finalChunk.ValueKind is JsonValueKind.Object
        && finalChunk.GetProperty("direction").GetString() == "sent";
}
