// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent checks which OpenTelemetry spans a client sent: it starts a surl-mcp server that receives
// them, runs the client, here curl through curl-mcp, and reads the spans back with run_store_operation.
// Run: dotnet run receive-spans.cs -- <scenario>
//   one-trace   find the client's span by the trace id the agent gave it
//   failed      make one good and one failed request, and ask only for spans of status error
//   clear       empty the store between two checks
//   busy        a receiver that answers the first export 503
//   off         a server without --otlp-receiver
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string AgentTraceId = "4bf92f3577b34da6a3ce929d0e0e4736";
const string AgentTraceparent = $"00-{AgentTraceId}-00f067aa0ba902b7-01";

string scenario = args[0];
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

string[] serverArguments = scenario switch
{
    "off" => ["--allow-anonymous"],
    "busy" => ["--allow-anonymous", "--otlp-receiver", "--fault", "error;scheme=http;path=/v1/traces;reply=503;times=1"],
    _ => ["--allow-anonymous", "--otlp-receiver"],
};
(string serverId, string serverUrl) = await StartServerAsync(serverArguments);

switch (scenario)
{
    case "one-trace":
        await FetchTracedAsync("hello.txt");
        await ReportSpansAsync(new() { ["trace_id"] = AgentTraceId });
        break;
    case "failed":
        await FetchTracedAsync("hello.txt");
        await FetchTracedAsync("missing.txt");
        await ReportSpansAsync(new() { ["status"] = "error" });
        break;
    case "clear":
        await FetchTracedAsync("hello.txt");
        await RunOtlpOperationAsync("clear", []);
        await ReportSpansAsync([]);
        break;
    case "busy" or "off":
        await FetchTracedAsync("hello.txt");
        await ReportSpansAsync([]);
        break;
    default:
        throw new ArgumentException($"no such scenario: {scenario}");
}

return 0;

async Task<(string Id, string Url)> StartServerAsync(string[] surlArguments)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = surlArguments,
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    JsonElement server = started.StructuredContent!.Value;
    return (server.GetProperty("server_id").GetString()!, server.GetProperty("bound_urls")[0].GetString()!);
}

// The client whose spans the agent checks. Its warnings, if any, are in standardError.
async Task FetchTracedAsync(string fileName)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[]
        {
            "--no-progress-meter", "-H", $"traceparent: {AgentTraceparent}",
            "--otel-endpoint", $"{serverUrl}v1/traces", $"{serverUrl}{fileName}",
        },
    });
    JsonElement answer = JsonDocument.Parse(TextOf(result)).RootElement;
    Console.WriteLine($"curl {fileName}: exitCode {answer.GetProperty("exitCode")}");
    string warning = answer.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
    if (warning.Length > 0)
    {
        Console.WriteLine(warning.Replace(serverUrl, "<server>/"));
    }
}

async Task ReportSpansAsync(Dictionary<string, object?> filter)
{
    CallToolResult result = await RunOtlpOperationAsync("read_spans", filter);
    if (result.IsError == true)
    {
        Console.WriteLine($"read_spans: tool error: {TextOf(result)}");
        return;
    }

    JsonElement[] spans = result.StructuredContent!.Value.GetProperty("result").GetProperty("spans").EnumerateArray().ToArray();
    Console.WriteLine($"read_spans: {spans.Length} found");
    foreach (JsonElement span in spans)
    {
        bool isInAgentsTrace = span.GetProperty("trace_id").GetString() == AgentTraceId;
        Console.WriteLine($"  {span.GetProperty("name")}, {span.GetProperty("kind")}, status {span.GetProperty("status_code")}, " +
            $"{UrlIn(span).Replace(serverUrl, "/")}, in the agent's trace: {(isInAgentsTrace ? "yes" : "no")}");
    }
}

async Task<CallToolResult> RunOtlpOperationAsync(string operation, Dictionary<string, object?> operationArguments)
{
    return await surl.CallToolAsync("run_store_operation", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["store"] = "otlp",
        ["operation"] = operation,
        ["arguments"] = operationArguments,
    });
}

// A span's attributes are a string that holds JSON: a list of keys and typed values.
static string UrlIn(JsonElement span)
{
    using JsonDocument attributes = JsonDocument.Parse(span.GetProperty("attributes").GetString()!);
    return attributes.RootElement.EnumerateArray()
        .Single(attribute => attribute.GetProperty("key").GetString() == "url.full")
        .GetProperty("value").GetProperty("stringValue").GetString()!;
}

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
static async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = Directory.GetCurrentDirectory() },
    });
    return await McpClient.CreateAsync(transport);
}
