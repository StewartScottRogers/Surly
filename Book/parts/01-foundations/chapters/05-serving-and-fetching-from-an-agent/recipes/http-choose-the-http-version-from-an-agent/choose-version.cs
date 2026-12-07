// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches one file from a surl-mcp server in HTTP/1.0, 1.1 and 2 with prior knowledge,
// through curl-mcp's curl tool, and reports the version that answered and the request line the
// server received.
// Run: dotnet run choose-version.cs [-- transfer]
//   (no argument) the curl tool with --http1.0, --http1.1 and --http2-prior-knowledge
//   transfer      the transfer tool, which has no version field
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement server = await StartServerAsync(surl);
string serverId = server.GetProperty("server_id").GetString()!;
string fileUrl = server.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

if (args is ["transfer"])
{
    await FetchWithTransferAsync(curl, fileUrl);
    await ReportRequestLineAsync(surl, serverId);
    return 0;
}

string[] versionOptions = ["--http1.0", "--http1.1", "--http2-prior-knowledge"];
foreach (string versionOption in versionOptions)
{
    await FetchInVersionAsync(curl, versionOption, fileUrl);
    await ReportRequestLineAsync(surl, serverId);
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

// surl-mcp: one listener, which speaks HTTP/1.x and HTTP/2 alike.
static async Task<JsonElement> StartServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    return started.StructuredContent!.Value;
}

static async Task FetchWithTransferAsync(McpClient curl, string fileUrl)
{
    CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = fileUrl });
    JsonElement answer = ReadJsonAnswer(fetched);
    Console.WriteLine($"transfer: answered in {answer.GetProperty("info").GetProperty("httpVersion")}");
}

// curl-mcp's curl tool: the same arguments as the command line; -w prints the version that answered.
static async Task FetchInVersionAsync(McpClient curl, string versionOption, string fileUrl)
{
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-o", "body.txt", "-w", "%{http_version}", versionOption, fileUrl },
    });
    JsonElement answer = ReadJsonAnswer(ran);
    string answeredVersion = answer.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
    Console.WriteLine($"{versionOption}: exit {answer.GetProperty("exitCode")}, answered in {answeredVersion}");
}

static async Task ReportRequestLineAsync(McpClient surl, string serverId)
{
    string requestLine = await ReadLastRequestLineAsync(surl, serverId);
    Console.WriteLine($"  server received: {requestLine}");
}

// surl-mcp's get_exchanges: the first chunk the server received in the newest exchange holds the
// request; text for HTTP/1.x, base64 for HTTP/2's binary frames.
static async Task<string> ReadLastRequestLineAsync(McpClient surl, string serverId)
{
    JsonElement recorded = await ReadSettledRecordAsync(surl, serverId);
    JsonElement newestExchange = recorded
        .GetProperty("exchanges")
        .EnumerateArray()
        .Last();
    JsonElement requestChunk = newestExchange
        .GetProperty("chunks")
        .EnumerateArray()
        .First(chunk => chunk.GetProperty("direction").GetString() == "received");
    string requestText = DecodeChunk(requestChunk);
    return requestText[..requestText.IndexOf('\r')];
}

static string DecodeChunk(JsonElement chunk)
{
    string data = chunk.GetProperty("data").GetString()!;
    bool isBase64 = chunk.GetProperty("encoding").GetString() == "base64";
    if (!isBase64)
    {
        return data;
    }

    return Encoding.ASCII.GetString(Convert.FromBase64String(data));
}

// get_exchanges, asked again until the record holds an exchange and two answers 100 ms apart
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
        if (HasAnyExchange(answer) && isSettled)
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

static bool HasAnyExchange(JsonElement answer) => answer.GetProperty("exchanges").GetArrayLength() > 0;

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
