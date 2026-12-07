// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches small files from a surl-mcp server and reads back, with get_exchanges, which
// connection carried each request.
// Run: dotnet run reuse.cs -- <case>
//   glob        one curl tool call, a URL glob naming a.txt, b.txt and c.txt (the default)
//   urls        one curl tool call naming the three URLs one by one
//   two-calls   two curl tool calls, a.txt then b.txt
//   close       the glob call, each request sending Connection: close
//   http1.0     one curl tool call for a.txt and b.txt over HTTP/1.0
//   rate        one curl tool call for a.txt and b.txt, 2 s apart (--rate 1/2s)
//   idle        the same, against a server started with --idle-timeout 1
//   transfers   three transfer tool calls, one file each
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "glob";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

bool shouldTimeOutIdleConnections = scenario == "idle";
(string serverId, string serverUrl) = await StartServerAsync(surl, shouldTimeOutIdleConnections);

switch (scenario)
{
    case "transfers":
        await FetchWithTransferCallsAsync();
        break;
    case "two-calls":
        await RunCurlAsync(serverUrl + "a.txt");
        await RunCurlAsync(serverUrl + "b.txt");
        break;
    default:
        string[] extraOptions = ExtraCurlOptionsFor(scenario);
        string[] urls = UrlsFor(scenario, serverUrl);
        await RunCurlAsync([.. extraOptions, .. urls]);
        break;
}

// get_exchanges: one exchange per connection, with the request heads it received.
JsonElement recorded = await ReadSettledExchangesAsync(EndsWithReply);
JsonElement exchanges = recorded.GetProperty("exchanges");
Console.WriteLine($"exchanges: {exchanges.GetArrayLength()}");
foreach (JsonElement exchange in exchanges.EnumerateArray())
{
    IEnumerable<string> requestLines = RequestLinesOf(exchange);
    Console.WriteLine($"exchange {exchange.GetProperty("exchange_id")}: {string.Join(", ", requestLines)}");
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

// surl-mcp: three small files in memory, on a free port; a 1 s idle timeout when the case asks.
static async Task<(string ServerId, string ServerUrl)> StartServerAsync(McpClient surl, bool shouldTimeOutIdleConnections)
{
    string[] surlArguments = shouldTimeOutIdleConnections ? ["--idle-timeout", "1"] : [];
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["a.txt"] = "file a\n", ["b.txt"] = "file b\n", ["c.txt"] = "file c\n" },
        ["arguments"] = surlArguments,
    });

    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;
    return (serverId, serverUrl);
}

static string[] ExtraCurlOptionsFor(string scenario) => scenario switch
{
    "close" => ["-H", "Connection: close"],
    "http1.0" => ["--http1.0"],
    "rate" or "idle" => ["--rate", "1/2s"],
    _ => [],
};

static string[] UrlsFor(string scenario, string serverUrl) => scenario switch
{
    "urls" => [serverUrl + "a.txt", serverUrl + "b.txt", serverUrl + "c.txt"],
    "http1.0" or "rate" or "idle" => [serverUrl + "{a,b}.txt"],
    _ => [serverUrl + "{a,b,c}.txt"],
};

// transfer: one request per call, described by fields.
async Task FetchWithTransferCallsAsync()
{
    foreach (string name in new[] { "a.txt", "b.txt", "c.txt" })
    {
        await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = serverUrl + name });
    }
}

// curl: one command line. -w prints, per transfer, its path and whether it opened a connection.
async Task RunCurlAsync(params string[] optionsAndUrls)
{
    string[] commandLine = CommandLineFor(optionsAndUrls);
    CallToolResult fetched = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    string answerText = fetched.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;

    Console.WriteLine($"exitCode: {answer.GetProperty("exitCode")}");
    string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    IEnumerable<string> writtenLines = standardOutput
        .Split('\n')
        .Select(line => line.Trim())
        .Where(line => line.Length > 0);
    foreach (string written in writtenLines)
    {
        Console.WriteLine(written);
    }
}

// A glob URL takes one -o with #1; separate URLs take one -o each.
static string[] CommandLineFor(string[] optionsAndUrls)
{
    const string ReportEachTransfer = "%{url.path} %{num_connects}\n";
    bool hasGlob = optionsAndUrls.Any(argument => argument.Contains('{'));
    if (hasGlob)
    {
        return ["-s", "--create-dirs", "-o", "got/#1.txt", "-w", ReportEachTransfer, .. optionsAndUrls];
    }

    IEnumerable<string> withOutputs = optionsAndUrls.SelectMany(WithItsOwnOutput);
    return ["--create-dirs", "-s", "-w", ReportEachTransfer, .. withOutputs];
}

static string[] WithItsOwnOutput(string argument)
{
    bool isUrl = argument.StartsWith("http");
    if (!isUrl)
    {
        return [argument];
    }

    string fileName = argument[(argument.LastIndexOf('/') + 1)..];
    return ["-o", "got/" + fileName, argument];
}

static IEnumerable<string> RequestLinesOf(JsonElement exchange) =>
    exchange.GetProperty("chunks").EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(chunk => chunk.GetProperty("data").GetString()!.Split("\r\n")[0]);

// get_exchanges, asked again until the record holds what isReady looks for and two answers 100 ms apart
// agree: the server's record can trail curl by a moment. At most 10 s, then the last answer.
async Task<JsonElement> ReadSettledExchangesAsync(Func<JsonElement, bool> isReady)
{
    JsonElement previous = default;
    var waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["after_exchange_id"] = 0,
        });
        JsonElement current = result.StructuredContent!.Value.Clone();

        bool hasPrevious = previous.ValueKind != JsonValueKind.Undefined;
        bool isSettled = hasPrevious && current.GetRawText() == previous.GetRawText();
        if (isReady(current) && isSettled)
        {
            return current;
        }

        previous = current;
        await Task.Delay(100);
    }

    return previous;
}

// True once the newest exchange ends with something the server sent, as every finished exchange here does.
static bool EndsWithReply(JsonElement recorded)
{
    JsonElement newest = recorded.GetProperty("exchanges").EnumerateArray().LastOrDefault();
    if (newest is not { ValueKind: JsonValueKind.Object })
    {
        return false;
    }

    JsonElement lastChunk = newest.GetProperty("chunks").EnumerateArray().LastOrDefault();
    return lastChunk is { ValueKind: JsonValueKind.Object }
        && lastChunk.GetProperty("direction").GetString() == "sent";
}
