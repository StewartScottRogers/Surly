// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent downloads a file over FTP with no login from a server it starts with surl-mcp, first without
// --allow-anonymous and then with it, over the official MCP SDK.
// Run: dotnet run fetch-ftp.cs [-- <case>]
//   refused    a server with no --allow-anonymous: the login is refused (the default)
//   allowed    a server with --allow-anonymous: the file arrives, and the record shows the login
//   any-login  --allow-anonymous and a user name and password nobody configured
//   missing    a file the server does not have
//   dot-file   a file whose name begins with a dot
//   transfer   the transfer tool against the refusing and the allowing server
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "refused";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

bool shouldAllowAnonymous = scenario is not ("refused" or "transfer");
(string serverId, string serverUrl) = await StartFtpServerAsync(surl, shouldAllowAnonymous);

switch (scenario)
{
    case "refused":
        await FetchWithCurlAsync(curl, ["-s", serverUrl + "hello.txt"]);
        break;
    case "allowed":
        await FetchWithCurlAsync(curl, ["-s", serverUrl + "hello.txt"]);
        await ShowWhatTheClientSentAsync(surl, serverId);
        break;
    case "any-login":
        await FetchWithCurlAsync(curl, ["-s", "-u", "nobody:anything", serverUrl + "hello.txt"]);
        break;
    case "missing":
        await FetchWithCurlAsync(curl, ["-s", serverUrl + "missing.txt"]);
        break;
    case "dot-file":
        await FetchWithCurlAsync(curl, ["-s", serverUrl + ".secret"]);
        break;
    case "transfer":
        // transfer describes the request by fields. Against the refusing server it is a failure, against
        // an allowing one a status-less success.
        await FetchWithTransferAsync(curl, "refusing", serverUrl);
        (_, string allowingServerUrl) = await StartFtpServerAsync(surl, shouldAllowAnonymous: true);
        await FetchWithTransferAsync(curl, "allowing", allowingServerUrl);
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

// surl-mcp: an FTP server on a free port with two files in memory. Anonymous logins are refused unless
// the run asks for them, which passes surl's option of that name as surl's own words.
static async Task<(string ServerId, string ServerUrl)> StartFtpServerAsync(McpClient surl, bool shouldAllowAnonymous)
{
    string[] surlArguments = shouldAllowAnonymous ? ["--allow-anonymous"] : [];
    var filesByName = new Dictionary<string, string>
    {
        ["hello.txt"] = "hello from surl\n",
        [".secret"] = "not for you\n",
    };
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
        ["arguments"] = surlArguments,
        ["files"] = filesByName,
    });

    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;
    return (serverId, serverUrl);
}

// One curl-mcp call: curl with these arguments. The answer is text, JSON, and a failed run is still an answer.
static async Task FetchWithCurlAsync(McpClient curl, string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = ReadJsonAnswer(result);
    Console.WriteLine($"exit: {answer.GetProperty("exitCode")}");

    bool hasFailed = answer.GetProperty("exitCode").GetInt32() != 0;
    if (hasFailed)
    {
        string failureText = answer.GetProperty("failure").GetProperty("text").GetString()!;
        Console.WriteLine(failureText.Replace("\n", " / "));
        return;
    }

    Console.Write(answer.GetProperty("standardOutput").GetProperty("content").GetString());
}

static async Task FetchWithTransferAsync(McpClient curl, string label, string serverUrl)
{
    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = serverUrl + "hello.txt" });
    JsonElement answer = ReadJsonAnswer(result);
    bool isToolError = result.IsError == true;
    Console.WriteLine($"{label}: tool error {YesOrNo(isToolError)}");

    JsonElement failure = answer.GetProperty("failure");
    if (failure.ValueKind is not JsonValueKind.Null)
    {
        Console.WriteLine($"{failure.GetProperty("kind")}, exit code {failure.GetProperty("exitCode")}");
        return;
    }

    // The status is the one of the last reply on the control connection, 226 for a finished transfer.
    Console.WriteLine($"statusCode {answer.GetProperty("statusCode")}");
    Console.WriteLine(answer.GetProperty("body").GetProperty("content").GetString()!.TrimEnd());
}

// The record of the one control connection: what the client sent. The conversation is text.
static async Task ShowWhatTheClientSentAsync(McpClient surl, string serverId)
{
    JsonElement recorded = await ReadSettledRecordAsync(surl, serverId);
    JsonElement controlConnection = recorded.GetProperty("exchanges")[0];
    IEnumerable<JsonElement> clientChunks = controlConnection
        .GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received");
    foreach (JsonElement chunk in clientChunks)
    {
        Console.Write($"client sent: {chunk.GetProperty("data").GetString()}");
    }
}

// get_exchanges, asked again until the newest exchange ends with a reply and two answers 100 ms apart
// agree: the server's record can trail curl by a moment. At most 10 s, then the last answer.
static async Task<JsonElement> ReadSettledRecordAsync(McpClient surl, string serverId)
{
    JsonElement previousAnswer = default;
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        JsonElement answer = await ReadExchangesAsync(surl, serverId);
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

static async Task<JsonElement> ReadExchangesAsync(McpClient surl, string serverId)
{
    CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_exchange_id"] = 0,
    });
    return result.StructuredContent!.Value.Clone();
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

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

static string YesOrNo(bool isTrue) => isTrue ? "yes" : "no";
