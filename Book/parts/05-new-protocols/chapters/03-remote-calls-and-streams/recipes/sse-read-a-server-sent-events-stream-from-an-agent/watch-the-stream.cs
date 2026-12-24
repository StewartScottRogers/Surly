// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent watches a Server-Sent Events stream through curl-mcp's curl tool with --sse, and
// reports each event until the one it waits for. The stream is sse-server.py on the port given;
// surl-mcp's start_server shows event text served as a file, which is no stream.
// Run: dotnet run watch-the-stream.cs -- <case> <port of sse-server.py>
//   watch            watch /ticks until the event with id 2 arrives (the solution)
//   request-fields   read /headers, which answers the request fields a stream server reads
//   last-event-id    watch /ticks with -v, to see the reconnection's Last-Event-ID
//   time-limit       watch /no-retry, which sends no retry field, under -m 2
//   error-status     watch /missing, a 404, with -f
//   transfer         fetch /ticks with the transfer tool, which has no field for --sse
//   surl             watch a file of event text on a server surl-mcp started
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];
int streamPort = int.Parse(args[1]);
string streamUrl = $"http://127.0.0.1:{streamPort}";

// curl-mcp may read and write only inside this folder, which CURL_MCP_ROOT names.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

switch (scenario)
{
    case "watch":
        await WatchUntilAsync(curl, ["-s", "-m", "20", "--sse", streamUrl + "/ticks"], awaitedEventId: "2");
        break;
    case "request-fields":
        PrintAnswer(await RunCurlAsync(curl, ["-s", "-m", "20", "--sse", streamUrl + "/headers"]));
        break;
    case "last-event-id":
        await PrintLastEventIdsSentAsync(curl, streamUrl + "/ticks");
        break;
    case "time-limit":
        await WatchUntilAsync(curl, ["-sS", "-m", "2", "--sse", streamUrl + "/no-retry"], awaitedEventId: "2");
        break;
    case "error-status":
        await WatchUntilAsync(curl, ["-sS", "-f", "-m", "20", "--sse", streamUrl + "/missing"], awaitedEventId: "2");
        break;
    case "transfer":
        await FetchWithTransferAsync(curl, streamUrl + "/ticks");
        break;
    case "surl":
        await WatchSurlFileAsync(curl, workingFolder);
        break;
    default:
        Console.WriteLine($"unknown case {scenario}");
        return 2;
}

return 0;

// The curl tool answers once curl has ended, so the agent bounds the watch with -m and reads the
// events from standardOutput afterwards, reporting each until the one it waits for.
static async Task WatchUntilAsync(McpClient curl, List<string> commandLine, string awaitedEventId)
{
    CurlAnswer answer = await RunCurlAsync(curl, commandLine);
    Console.WriteLine($"exitCode {answer.ExitCode}, tool error {YesOrNo(answer.IsError)}");
    PrintErrorLines(answer);

    foreach (StreamEvent streamEvent in ParseEvents(answer.StandardOutput))
    {
        Console.WriteLine($"event {streamEvent.Type}, id {streamEvent.Id}: {streamEvent.Data}");
        bool isAwaitedEvent = streamEvent.Id == awaitedEventId;
        if (isAwaitedEvent)
        {
            Console.WriteLine($"event {awaitedEventId} arrived");
            return;
        }
    }

    Console.WriteLine($"event {awaitedEventId} did not arrive");
}

// curl --sse writes each event as "event:", "id:" and "data:" lines, ended by an empty line.
static List<StreamEvent> ParseEvents(string standardOutput)
{
    string normalised = standardOutput.Replace("\r\n", "\n");
    return normalised
        .Split("\n\n", StringSplitOptions.RemoveEmptyEntries)
        .Select(ParseEvent)
        .ToList();
}

static StreamEvent ParseEvent(string eventText)
{
    string[] lines = eventText.Split('\n', StringSplitOptions.RemoveEmptyEntries);
    string type = ValueOf(lines, "event") ?? "";
    string id = ValueOf(lines, "id") ?? "";
    string data = string.Join(" / ", lines
        .Where(line => line.StartsWith("data: "))
        .Select(line => line["data: ".Length..]));
    return new StreamEvent(type, id, data);
}

static string? ValueOf(string[] lines, string fieldName)
{
    string prefix = fieldName + ": ";
    string? line = lines.FirstOrDefault(line => line.StartsWith(prefix));
    return line?[prefix.Length..];
}

// -v writes each request's header lines to standardError, prefixed "> ".
static async Task PrintLastEventIdsSentAsync(McpClient curl, string url)
{
    CurlAnswer answer = await RunCurlAsync(curl, ["-s", "-v", "-m", "20", "--sse", url]);
    Console.WriteLine($"exitCode {answer.ExitCode}, tool error {YesOrNo(answer.IsError)}");

    IEnumerable<string> requestLines = SplitLines(answer.StandardError)
        .Where(line => line.StartsWith("> GET ") || line.StartsWith("> Last-Event-ID:"));
    foreach (string requestLine in requestLines)
    {
        Console.WriteLine($"sent: {requestLine[2..]}");
    }
}

// The transfer tool makes one request; it has no field for --sse, so it neither parses nor reconnects.
static async Task FetchWithTransferAsync(McpClient curl, string url)
{
    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = url });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    JsonElement root = answer.RootElement;

    Console.WriteLine($"statusCode {root.GetProperty("statusCode").GetInt32()}, tool error {YesOrNo(result.IsError is true)}");
    string body = root.GetProperty("body").GetProperty("content").GetString() ?? "";
    foreach (string bodyLine in SplitLines(body))
    {
        Console.WriteLine($"body: {bodyLine}");
    }
}

// surl serves a file of event text as text/plain, which curl does not follow as a stream.
static async Task WatchSurlFileAsync(McpClient curl, string workingFolder)
{
    await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["events.txt"] = "id: 1\ndata: one\n\n" },
    });
    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string fileUrl = server.GetProperty("bound_urls")[0].GetString()! + "events.txt";

    PrintAnswer(await RunCurlAsync(curl, ["-s", "-m", "20", "--sse", fileUrl]));

    int exchangeCount = await CountExchangesAsync(surl, serverId);
    Console.WriteLine($"surl exchanges: {exchangeCount}");
}

static void PrintAnswer(CurlAnswer answer)
{
    Console.WriteLine($"exitCode {answer.ExitCode}, tool error {YesOrNo(answer.IsError)}");
    foreach (string outputLine in SplitLines(answer.StandardOutput))
    {
        Console.WriteLine($"standardOutput: {outputLine}");
    }

    PrintErrorLines(answer);
}

static void PrintErrorLines(CurlAnswer answer)
{
    foreach (string errorLine in SplitLines(answer.StandardError))
    {
        Console.WriteLine($"standardError: {errorLine}");
    }
}

static string[] SplitLines(string text) => text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);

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

// curl-mcp's curl tool takes curl's own command line and answers exitCode, standardOutput and
// standardError; a nonzero exit code makes the call a tool error.
static async Task<CurlAnswer> RunCurlAsync(McpClient curl, List<string> commandLine)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    JsonElement root = answer.RootElement;
    return new CurlAnswer(
        root.GetProperty("exitCode").GetInt32(),
        ReadStreamText(root, "standardOutput"),
        ReadStreamText(root, "standardError"),
        result.IsError is true);
}

static string ReadStreamText(JsonElement root, string streamName) =>
    root.TryGetProperty(streamName, out JsonElement stream) && stream.ValueKind == JsonValueKind.Object
        ? stream.GetProperty("content").GetString() ?? ""
        : "";

// The number of exchanges the server recorded: get_exchanges, asked again until it holds one,
// since the server's record can trail curl by a moment. At most 10 s.
static async Task<int> CountExchangesAsync(McpClient surl, string serverId)
{
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
        int exchangeCount = result.StructuredContent!.Value.GetProperty("exchanges").GetArrayLength();
        if (exchangeCount > 0)
        {
            return exchangeCount;
        }

        await Task.Delay(100);
    }

    return 0;
}

static string YesOrNo(bool isTrue) => isTrue ? "yes" : "no";

record StreamEvent(string Type, string Id, string Data);

record CurlAnswer(int ExitCode, string StandardOutput, string StandardError, bool IsError);
