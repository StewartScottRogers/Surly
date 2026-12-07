// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent serves a folder over WebSocket with surl-mcp and reads its listing with curl-mcp, over the
// official MCP SDK.
// Run: dotnet run list-folder.cs [-- <case>]
//   list       the curl tool reads the root's listing, and get_exchanges shows the upgrade (the default)
//   folders    a sub-folder with and without the closing slash, and a file
//   transfer   the transfer tool reads the root
//   off        a server started without --list-directories
//   missing    a path that is not there, and a dot file the server holds
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "list";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement startedServer = await StartServerWithFolderAsync(surl, shouldListDirectories: scenario != "off");
string serverId = startedServer.GetProperty("server_id").GetString()!;
string rootUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

switch (scenario)
{
    case "list":
        await ShowCurlRunAsync(curl, "/", ["-s", rootUrl]);
        await PrintUpgradeAndFramesAsync(surl, serverId);
        break;
    case "folders":
        await ShowCurlRunAsync(curl, "/notes/", ["-s", rootUrl + "notes/"]);
        await ShowCurlRunAsync(curl, "/notes", ["-s", rootUrl + "notes"]);
        await ShowCurlRunAsync(curl, "/hello.txt", ["-s", rootUrl + "hello.txt"]);
        break;
    case "transfer":
        await ShowTransferAsync(curl, rootUrl);
        break;
    case "off":
        await ShowCurlRunAsync(curl, "/", ["-s", rootUrl]);
        await PrintRefusedUpgradeAsync(surl, serverId);
        break;
    case "missing":
        await ShowCurlRunAsync(curl, "/nowhere/", ["-s", rootUrl + "nowhere/"]);
        await ShowCurlRunAsync(curl, "/.secret", ["-s", rootUrl + ".secret"]);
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

// surl-mcp: a WebSocket server on a free port with a folder in memory. Listings are off unless the
// run asks for them, which passes surl's option of that name as surl's own words.
static async Task<JsonElement> StartServerWithFolderAsync(McpClient surl, bool shouldListDirectories)
{
    string[] surlArguments = shouldListDirectories ? ["--list-directories"] : [];
    var filesByPath = new Dictionary<string, string>
    {
        ["hello.txt"] = "hello from surl\n",
        ["notes/today.txt"] = "nothing happened\n",
        [".secret"] = "not for you\n",
    };
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "ws://127.0.0.1:0" },
        ["arguments"] = surlArguments,
        ["files"] = filesByPath,
    });
    return started.StructuredContent!.Value;
}

// One curl-mcp call: curl with these arguments. The answer is text, JSON, and a failed run is still an answer.
static async Task ShowCurlRunAsync(McpClient curl, string label, string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = ReadJsonAnswer(result);
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    Console.WriteLine($"{label} exit: {exitCode}");
    if (exitCode != 0)
    {
        string failureText = answer.GetProperty("failure").GetProperty("text").GetString()!;
        Console.WriteLine(failureText.Replace("\n", " / "));
        return;
    }

    Console.Write(answer.GetProperty("standardOutput").GetProperty("content").GetString());
}

static async Task ShowTransferAsync(McpClient curl, string rootUrl)
{
    CallToolResult transferred = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = rootUrl });
    JsonElement answer = ReadJsonAnswer(transferred);
    bool wasToolError = transferred.IsError == true;
    Console.WriteLine($"statusCode: {answer.GetProperty("statusCode")}");
    Console.WriteLine($"failure: {answer.GetProperty("failure").ValueKind}");
    Console.Write(answer.GetProperty("body").GetProperty("content").GetString());
    Console.WriteLine($"tool error: {(wasToolError ? "yes" : "no")}");
}

// What the server saw: the upgrade it accepted, and the one text message it sent.
static async Task PrintUpgradeAndFramesAsync(McpClient surl, string serverId)
{
    JsonElement recorded = await ReadSettledRecordAsync(surl, serverId, HasAnyExchange);
    JsonElement chunks = recorded.GetProperty("exchanges")[0].GetProperty("chunks");
    foreach (JsonElement chunk in chunks.EnumerateArray())
    {
        Console.WriteLine($"{chunk.GetProperty("direction").GetString()}: {DescribeChunk(chunk)}");
    }
}

// The upgrade is text. A frame is binary, so base64: its first byte says what it is, 0x81 a text
// frame and 0x88 a close, and its second the length of the payload.
static string DescribeChunk(JsonElement chunk)
{
    string data = chunk.GetProperty("data").GetString()!;
    bool isText = chunk.GetProperty("encoding").GetString() == "text";
    if (isText)
    {
        return data.Split('\r')[0];
    }

    byte[] frame = Convert.FromBase64String(data);
    return frame switch
    {
        [0x81, var payloadLength, ..] => $"text frame, {payloadLength} bytes",
        [0x88, ..] => "close frame",
        _ => "other frame",
    };
}

// The server's record says what curl's exit code cannot: it answered the upgrade 404.
static async Task PrintRefusedUpgradeAsync(McpClient surl, string serverId)
{
    JsonElement recorded = await ReadSettledRecordAsync(surl, serverId, EndsWithReply);
    JsonElement chunks = recorded.GetProperty("exchanges")[0].GetProperty("chunks");
    foreach (JsonElement chunk in chunks.EnumerateArray())
    {
        string firstLine = chunk.GetProperty("data").GetString()!.Split('\r')[0];
        Console.WriteLine($"{chunk.GetProperty("direction").GetString()}: {firstLine}");
    }
}

// get_exchanges, asked again until the record is ready and two answers 100 ms apart
// agree: the server's record can trail curl by a moment. At most 10 s, then the last answer.
static async Task<JsonElement> ReadSettledRecordAsync(McpClient surl, string serverId, Func<JsonElement, bool> isReady)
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
        if (isReady(answer) && isSettled)
        {
            return answer;
        }

        previousAnswer = answer;
        await Task.Delay(100);
    }

    return previousAnswer;
}

static bool HasAnyExchange(JsonElement answer) =>
    answer.GetProperty("exchanges").GetArrayLength() > 0;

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

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
