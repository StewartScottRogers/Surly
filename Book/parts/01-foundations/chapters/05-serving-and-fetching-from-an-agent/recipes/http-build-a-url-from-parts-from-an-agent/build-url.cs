// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent assembles a URL from its parts with curl-mcp's build_url, then fetches it with transfer
// from a server it started with surl-mcp, and reads back the request line the server received.
// Run: dotnet run build-url.cs -- <case>
//   encode     path and query encoded: UrlEncode and AppendQuery (the default)
//   raw        the same parts with no flags, then fetched as built
//   equals     UrlEncode without AppendQuery: the query's '=' is encoded too
//   bad-port   a port that is not a number
//   no-scheme  the parts without a scheme
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "encode";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement server = await StartServerWithSpacedFileNameAsync(surl);
string serverId = server.GetProperty("server_id").GetString()!;
var boundUrl = new Uri(server.GetProperty("bound_urls")[0].GetString()!);

// curl-mcp answers in text, as JSON: the URL, or a failure naming the part the parser refused.
Dictionary<string, object?> urlParts = DescribeUrlParts(scenario, boundUrl);
CallToolResult built = await curl.CallToolAsync("build_url", urlParts);
JsonElement buildAnswer = ReadJsonAnswer(built);
if (built.IsError == true)
{
    JsonElement failure = buildAnswer.GetProperty("failure");
    Console.WriteLine($"build_url failed: {failure.GetProperty("kind")}: {failure.GetProperty("text")}");
    Console.WriteLine("tool error: yes");
    return 1;
}

string builtUrl = buildAnswer.GetProperty("url").GetString()!;
Console.WriteLine($"url: {builtUrl.Replace(boundUrl.Port.ToString(), "PORT")}");
if (scenario == "equals")
{
    return 0;
}

// Fetch what was built, then ask the server what request line it received.
CallToolResult fetched = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = builtUrl });
JsonElement fetchAnswer = ReadJsonAnswer(fetched);
bool isFetchError = fetched.IsError == true;
ReportFetch(fetchAnswer, isFetchError);

JsonElement recorded = await ReadSettledRecordAsync(surl, serverId, answer => isFetchError || EndsWithReply(answer));
JsonElement exchanges = recorded.GetProperty("exchanges");
Console.WriteLine($"requests the server received: {exchanges.GetArrayLength()}");
foreach (JsonElement exchange in exchanges.EnumerateArray())
{
    Console.WriteLine($"  {ReadRequestLine(exchange)}");
}

Console.WriteLine($"tool error: {(isFetchError ? "yes" : "no")}");
return isFetchError ? 1 : 0;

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

// surl-mcp: a server on a free port with a file whose name has a space in it.
static async Task<JsonElement> StartServerWithSpacedFileNameAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["reports/q3 sales.csv"] = "region,total\nnorth east,42\n" },
    });
    return started.StructuredContent!.Value;
}

// The parts, as an agent has them: no encoding done by hand.
static Dictionary<string, object?> DescribeUrlParts(string scenario, Uri boundUrl)
{
    string? scheme = scenario == "no-scheme" ? null : "http";
    string port = scenario == "bad-port" ? "eighty" : boundUrl.Port.ToString();
    var urlParts = new Dictionary<string, object?>
    {
        ["scheme"] = scheme,
        ["host"] = boundUrl.Host,
        ["port"] = port,
        ["path"] = "/reports/q3 sales.csv",
        ["query"] = "region=north east",
    };

    string[]? flags = ChooseFlags(scenario);
    if (flags is not null)
    {
        urlParts["flags"] = flags;
    }

    return urlParts;
}

static string[]? ChooseFlags(string scenario) => scenario switch
{
    "encode" or "bad-port" or "no-scheme" => new[] { "UrlEncode", "AppendQuery" },
    "equals" => new[] { "UrlEncode" },
    _ => null,
};

static void ReportFetch(JsonElement fetchAnswer, bool isFetchError)
{
    if (!isFetchError)
    {
        Console.WriteLine($"statusCode: {fetchAnswer.GetProperty("statusCode")}");
        return;
    }

    JsonElement failure = fetchAnswer.GetProperty("failure");
    Console.WriteLine($"transfer failed: {failure.GetProperty("kind")}, exit code {failure.GetProperty("exitCode")}");
}

// The first chunk the server received holds the request; its first line ends at the CR.
static string ReadRequestLine(JsonElement exchange)
{
    JsonElement requestChunk = exchange
        .GetProperty("chunks")
        .EnumerateArray()
        .First(chunk => chunk.GetProperty("direction").GetString() == "received");
    string requestText = requestChunk.GetProperty("data").GetString()!;
    return requestText[..requestText.IndexOf('\r')];
}

// get_exchanges, asked again until the record holds what isReady looks for and two answers 100 ms apart
// agree: the server's record can trail curl by a moment. At most 10 s, then the last answer.
static async Task<JsonElement> ReadSettledRecordAsync(McpClient surl, string serverId, Func<JsonElement, bool> isReady)
{
    JsonElement previousAnswer = default;
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        JsonElement answer = await ReadExchangesAsync(surl, serverId);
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
