// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches through curl-mcp's curl tool with --otel-endpoint, then checks with surl-mcp's
// get_exchanges that the request carried a traceparent and that the span curl exported belongs to it.
// surl has no OpenTelemetry collector, so a second surl-mcp server stands in for one: it records the
// export POST and refuses it with 401, as it refuses any anonymous POST.
// Run: dotnet run trace-transfers.cs -- <scenario>
//   one       one fetch with a trace of its own (the default)
//   join      one fetch that joins the agent's own trace, given with -H traceparent
//   warning   one fetch without -s, so curl's warning about the refused export is in standardError
//   refused   a fetch from a port nothing listens on
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "one";

// The trace the agent is part of in the join scenario: version 00, a trace-id, the parent-id it
// gives curl's span, and the flags 01, sampled (W3C Trace Context).
const string AgentTraceId = "4bf92f3577b34da6a3ce929d0e0e4736";
const string ParentIdForCurl = "00f067aa0ba902b7";
const string AgentTraceparent = $"00-{AgentTraceId}-{ParentIdForCurl}-01";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// The server the agent fetches from, and the stand-in collector, each on a free port.
JsonElement fileServer = await StartServerAsync(new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" });
JsonElement collector = await StartServerAsync(new Dictionary<string, string>());
string fileServerUrl = fileServer.GetProperty("bound_urls")[0].GetString()!;
string collectorTracesUrl = collector.GetProperty("bound_urls")[0].GetString() + "v1/traces";

// -s keeps the progress meter, and curl's warning about the export, out of the answer;
// --no-progress-meter drops only the meter, so the warning is left in standardError.
List<string> curlArguments = scenario switch
{
    "join" => ["-s", "-H", $"traceparent: {AgentTraceparent}", "--otel-endpoint", collectorTracesUrl, fileServerUrl + "hello.txt"],
    "warning" => ["--no-progress-meter", "--otel-endpoint", collectorTracesUrl, fileServerUrl + "hello.txt"],
    "refused" => ["-s", "--otel-endpoint", collectorTracesUrl, await UrlNothingListensOnAsync()],
    _ => ["-s", "--otel-endpoint", collectorTracesUrl, fileServerUrl + "hello.txt"],
};

CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
JsonElement answer = ParseToolAnswer(result);
bool isToolError = result.IsError == true;
Console.WriteLine($"curl tool: exitCode {DescribeValue(answer.GetProperty("exitCode"))}, failure {DescribeFailure(answer.GetProperty("failure"))}, tool error: {(isToolError ? "yes" : "no")}");

if (scenario == "warning")
{
    string standardError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
    string warning = standardError.Split('\n').Single(line => line.StartsWith("Warning: OTLP export"));
    Console.WriteLine($"standardError: {warning.Replace(collectorTracesUrl, "<collector>/v1/traces").TrimEnd('\r')}");
    return 0;
}

// The agent's part: what the server was sent, then what the collector was sent.
string? traceparentSent = null;
if (scenario != "refused")
{
    string requestReceived = (await ReadReceivedTextsAsync(fileServer)).Single();
    traceparentSent = Regex.Match(requestReceived, @"\r\ntraceparent: ([^\r]*)\r\n").Groups[1].Value;
    Console.WriteLine($"server got traceparent: {DescribeTraceparent(traceparentSent)}");
}

string exportReceived = (await ReadReceivedTextsAsync(collector)).Single();
string exportRequestLine = exportReceived[..exportReceived.IndexOf("\r\n")];
string exportContentType = Regex.Match(exportReceived, @"\r\nContent-Type: ([^\r]*)\r\n").Groups[1].Value;
string exportBody = exportReceived[(exportReceived.IndexOf("\r\n\r\n") + 4)..];
using JsonDocument export = JsonDocument.Parse(exportBody);
List<JsonElement> spans = SpansOf(export.RootElement);
Console.WriteLine($"collector got: {exportRequestLine}, {exportContentType}, {spans.Count} span");

JsonElement span = spans.Single();
DescribeSpan(span);

if (traceparentSent is not null)
{
    string[] traceparentFields = traceparentSent.Split('-');
    bool isSameTrace = span.GetProperty("traceId").GetString() == traceparentFields[1];
    bool isServersParent = span.GetProperty("spanId").GetString() == traceparentFields[2];
    Console.WriteLine($"span's trace-id is the traceparent's: {(isSameTrace ? "yes" : "no")}; span's span-id is the traceparent's parent-id: {(isServersParent ? "yes" : "no")}");
}

if (scenario == "join")
{
    bool isAgentsTrace = span.GetProperty("traceId").GetString() == AgentTraceId;
    Console.WriteLine($"traceparent sent as given: {(traceparentSent == AgentTraceparent ? "yes" : "no")}; span is in the agent's trace: {(isAgentsTrace ? "yes" : "no")}");
}

return isToolError ? 1 : 0;

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}

async Task<JsonElement> StartServerAsync(Dictionary<string, string> files)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = files,
    });
    return started.StructuredContent!.Value.Clone();
}

// A port that was free a moment ago: start a third server on it and stop it again.
async Task<string> UrlNothingListensOnAsync()
{
    JsonElement spareServer = await StartServerAsync(new Dictionary<string, string>());
    await surl.CallToolAsync("stop_server", new Dictionary<string, object?> { ["server_id"] = spareServer.GetProperty("server_id").GetString() });
    return spareServer.GetProperty("bound_urls")[0].GetString() + "hello.txt";
}

// The text of every request a server received. The record of an exchange may lag the curl tool's
// answer by a moment, so wait up to five seconds for an exchange that ends with the server's reply.
async Task<List<string>> ReadReceivedTextsAsync(JsonElement server)
{
    var everyExchange = new Dictionary<string, object?>
    {
        ["server_id"] = server.GetProperty("server_id").GetString(),
        ["after_exchange_id"] = 0,
    };
    DateTime giveUpAt = DateTime.UtcNow.AddSeconds(5);
    while (true)
    {
        CallToolResult result = await surl.CallToolAsync("get_exchanges", everyExchange);
        List<JsonElement> exchanges = result.StructuredContent!.Value.GetProperty("exchanges").EnumerateArray().ToList();
        bool isRecorded = exchanges.Count > 0 && exchanges.All(EndsWithReply);
        if (isRecorded || DateTime.UtcNow > giveUpAt)
        {
            return exchanges.Select(ReceivedTextOf).ToList();
        }

        await Task.Delay(100);
    }
}

static bool EndsWithReply(JsonElement exchange) =>
    exchange.GetProperty("chunks").EnumerateArray().LastOrDefault() is { ValueKind: JsonValueKind.Object } finalChunk
    && finalChunk.GetProperty("direction").GetString() == "sent";

static string ReceivedTextOf(JsonElement exchange) =>
    string.Concat(exchange.GetProperty("chunks").EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(chunk => chunk.GetProperty("data").GetString()));

// version-traceid-parentid-flags, described by shape, since curl makes new ids for each transfer.
static string DescribeTraceparent(string traceparent)
{
    string[] fields = traceparent.Split('-');
    bool isWellFormed = fields.Length == 4
        && Regex.IsMatch(fields[1], "^[0-9a-f]{32}$")
        && Regex.IsMatch(fields[2], "^[0-9a-f]{16}$");
    if (!isWellFormed)
    {
        return $"not a W3C traceparent: {traceparent}";
    }

    return $"version {fields[0]}, trace-id of 32 hex digits, parent-id of 16, flags {fields[3]}";
}

static List<JsonElement> SpansOf(JsonElement exportedTraces) =>
    exportedTraces.GetProperty("resourceSpans").EnumerateArray()
        .SelectMany(resourceSpans => resourceSpans.GetProperty("scopeSpans").EnumerateArray())
        .SelectMany(scopeSpans => scopeSpans.GetProperty("spans").EnumerateArray())
        .ToList();

static void DescribeSpan(JsonElement span)
{
    Dictionary<string, string> attributes = span.GetProperty("attributes").EnumerateArray()
        .ToDictionary(
            attribute => attribute.GetProperty("key").GetString()!,
            attribute => attribute.GetProperty("value").EnumerateObject().Single().Value.GetString()!);
    string statusCode = attributes.GetValueOrDefault("http.response.status_code", "none");
    string errorType = attributes.GetValueOrDefault("error.type", "none");
    // A span with no status is unset: OpenTelemetry's way of saying nothing went wrong. 2 is error.
    string status = span.TryGetProperty("status", out JsonElement spanStatus)
        ? spanStatus.GetProperty("code").ToString()
        : "unset";
    Console.WriteLine($"span: {span.GetProperty("name")}, kind {span.GetProperty("kind")}, url.full {attributes["url.full"].Replace(new Uri(attributes["url.full"]).GetLeftPart(UriPartial.Authority), "<server>")}");
    Console.WriteLine($"  http.response.status_code {statusCode}, error.type {errorType}, status {status}");
}

static string DescribeValue(JsonElement value) =>
    value.ValueKind == JsonValueKind.Null ? "null" : value.ToString();

static string DescribeFailure(JsonElement failure)
{
    if (failure.ValueKind == JsonValueKind.Null)
    {
        return "null";
    }

    return $"{failure.GetProperty("kind").GetString()} ({failure.GetProperty("text").GetString()})";
}

static JsonElement ParseToolAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
