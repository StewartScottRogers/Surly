// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a server with a 1 KiB request-head limit through surl-mcp and fetches from it
// through curl-mcp with a long cookie. Run: dotnet run refuse-big-heads.cs -- <case>
//   big        a 1,200-byte cookie against the 1 KiB limit (run when no case is named)
//   small      a 600-byte cookie under the same limit
//   default    the 1,200-byte cookie, with surl's own limit left in place
//   recorded   the 1,200-byte cookie, then what the server says it sent back
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "big";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

bool shouldKeepDefaultLimit = scenario == "default";
(string serverId, string serverUrl) = await StartServerAsync(surl, shouldKeepDefaultLimit);

int cookieLength = scenario == "small" ? 600 : 1200;
CallToolResult result = await FetchWithCookieAsync(curl, serverUrl + "hello.txt", cookieLength);
PrintAnswer(ReadJsonAnswer(result));

if (scenario == "recorded")
{
    string sentByServer = await ReadWhatTheServerSentAsync(surl, serverId);
    Console.WriteLine($"get_exchanges: sent {sentByServer.Split("\r\n")[0]}");
}

bool isToolError = result.IsError == true;
Console.WriteLine($"tool error: {(isToolError ? "yes" : "no")}");
return isToolError ? 1 : 0;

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

// start_server takes surl's options in arguments, as surl's own words.
static async Task<(string ServerId, string ServerUrl)> StartServerAsync(McpClient surl, bool shouldKeepDefaultLimit)
{
    string[] surlArguments = shouldKeepDefaultLimit ? [] : ["--max-request-head", "1k"];
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
        ["arguments"] = surlArguments,
    });
    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;
    return (serverId, serverUrl);
}

// transfer takes extra headers as name and value pairs; it answers in text, as JSON.
static async Task<CallToolResult> FetchWithCookieAsync(McpClient curl, string fileUrl, int cookieLength)
{
    var cookieHeader = new JsonObject
    {
        ["name"] = "Cookie",
        ["value"] = "session=" + new string('x', cookieLength),
    };
    return await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = fileUrl,
        ["headers"] = new JsonArray { cookieHeader },
    });
}

static void PrintAnswer(JsonElement answer)
{
    JsonElement status = answer.GetProperty("statusCode");
    JsonElement body = answer.GetProperty("body");
    Console.WriteLine($"statusCode: {status}");
    Console.WriteLine($"failure: {answer.GetProperty("failure").GetRawText()}");
    if (status.GetInt32() == 200)
    {
        Console.Write(body.GetProperty("content").GetString());
        return;
    }

    string connection = FindHeader(answer, "Connection") ?? "(none)";
    Console.WriteLine($"body: {body.GetProperty("totalBytes")} bytes, Connection: {connection}");
}

static string? FindHeader(JsonElement answer, string headerName)
{
    return answer.GetProperty("headers")
        .EnumerateArray()
        .Where(header => header.GetProperty("name").GetString() == headerName)
        .Select(header => header.GetProperty("value").GetString())
        .FirstOrDefault();
}

// get_exchanges shows what the server received and sent, byte for byte; the last exchange is the fetch.
// The record can trail curl's answer by a moment: ask again until the answer is in it, for at most 10 s.
static async Task<string> ReadWhatTheServerSentAsync(McpClient surl, string serverId)
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    while (true)
    {
        string sentByServer = await ReadSentBytesOfLastExchangeAsync(surl, serverId);
        bool hasWholeStatusLine = sentByServer.Contains("\r\n");
        bool isPastDeadline = DateTime.UtcNow >= deadline;
        if (hasWholeStatusLine || isPastDeadline)
        {
            return sentByServer;
        }

        await Task.Delay(100);
    }
}

static async Task<string> ReadSentBytesOfLastExchangeAsync(McpClient surl, string serverId)
{
    var exchangeArguments = new Dictionary<string, object?> { ["server_id"] = serverId };
    CallToolResult result = await surl.CallToolAsync("get_exchanges", exchangeArguments);
    JsonElement[] exchanges = [.. result.StructuredContent!.Value.GetProperty("exchanges").EnumerateArray()];
    if (exchanges.Length == 0)
    {
        return "";
    }

    IEnumerable<string?> sentChunks = exchanges[^1].GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "sent")
        .Select(chunk => chunk.GetProperty("data").GetString());
    return string.Concat(sentChunks);
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answerDocument = JsonDocument.Parse(answerText);
    return answerDocument.RootElement.Clone();
}
