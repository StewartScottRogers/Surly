// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts an RTSP server with surl-mcp, walks it through OPTIONS, DESCRIBE and SETUP with
// curl-mcp's transfer, and reads back with get_exchanges the request line each one sent.
// Run: dotnet run describe-and-set-up.cs -- <case>
//   walk          OPTIONS, DESCRIBE and SETUP, then the request line of each exchange (the default)
//   udp-refused   SETUP asking for RTP over UDP, then the request line the server received
//   description   DESCRIBE, then the Content-Type and body of its answer
//   interleaved   SETUP asking for RTP inside the RTSP connection, then the answer's Session header
//   refused       PLAY, then whether it was a tool error and how many exchanges the server saw
//   schema        what transfer's own description says of its method argument
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "walk";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// An RTSP server on a free port that serves one file from memory as a stream.
JsonElement server = await StartRtspServerAsync(surl);
string serverId = server.GetProperty("server_id").GetString()!;
string streamUrl = server.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

const string UdpTransport = "RTP/AVP;unicast;client_port=5000-5001";
const string InterleavedTransport = "RTP/AVP/TCP;unicast;interleaved=0-1";

switch (scenario)
{
    case "walk":
        await PrintTransferAsync(curl, streamUrl, "OPTIONS", headerName: null, headerValue: null);
        await PrintTransferAsync(curl, streamUrl, "DESCRIBE", "Accept", "application/sdp");
        await PrintTransferAsync(curl, streamUrl, "SETUP", "Transport", InterleavedTransport);
        await PrintRequestLinesAsync(surl, serverId, expectedExchanges: 3);
        break;
    case "udp-refused":
        await PrintTransferAsync(curl, streamUrl, "SETUP", "Transport", UdpTransport);
        await PrintRequestLinesAsync(surl, serverId, expectedExchanges: 1);
        break;
    case "description":
        await PrintDescriptionAsync(curl, streamUrl);
        break;
    case "interleaved":
        await PrintInterleavedSetupAsync(curl, streamUrl, InterleavedTransport);
        break;
    case "refused":
        await PrintRefusedPlayAsync(curl, surl, serverId, streamUrl);
        break;
    case "schema":
        await PrintMethodDescriptionAsync(curl);
        break;
    default:
        Console.WriteLine($"unknown case {scenario}");
        return 2;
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

static async Task<JsonElement> StartRtspServerAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "rtsp://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    return started.StructuredContent!.Value;
}

// transfer with an RTSP method and, when the method needs one, a header.
static async Task<CallToolResult> TransferAsync(McpClient curl, string streamUrl, string method, string? headerName, string? headerValue)
{
    var request = new Dictionary<string, object?> { ["url"] = streamUrl, ["method"] = method };
    if (headerName is not null)
    {
        request["headers"] = new JsonArray(new JsonObject { ["name"] = headerName, ["value"] = headerValue });
    }

    return await curl.CallToolAsync("transfer", request);
}

// The status of the answer, the method curl-mcp reports it used, and whether the call was a tool error.
static async Task PrintTransferAsync(McpClient curl, string streamUrl, string method, string? headerName, string? headerValue)
{
    CallToolResult result = await TransferAsync(curl, streamUrl, method, headerName, headerValue);
    JsonElement answer = ReadJsonAnswer(result);
    string effectiveMethod = answer.GetProperty("info").GetProperty("effectiveMethod").GetString()!;
    Console.WriteLine($"transfer {method}: statusCode {answer.GetProperty("statusCode")}, effectiveMethod {effectiveMethod}, tool error {YesOrNo(result.IsError == true)}");
}

// The answer to DESCRIBE: its Content-Type, then its body, the session description.
static async Task PrintDescriptionAsync(McpClient curl, string streamUrl)
{
    CallToolResult result = await TransferAsync(curl, streamUrl, "DESCRIBE", "Accept", "application/sdp");
    JsonElement answer = ReadJsonAnswer(result);
    Console.WriteLine($"statusCode: {answer.GetProperty("statusCode")}");
    Console.WriteLine($"Content-Type: {FindHeader(answer, "Content-Type")}");
    string bodyContent = answer.GetProperty("body").GetProperty("content").GetString()!;
    Console.Write(bodyContent.ReplaceLineEndings("\n"));
}

// SETUP with RTP carried inside the RTSP connection: the status and the Session header.
static async Task PrintInterleavedSetupAsync(McpClient curl, string streamUrl, string transport)
{
    CallToolResult result = await TransferAsync(curl, streamUrl, "SETUP", "Transport", transport);
    JsonElement answer = ReadJsonAnswer(result);
    Console.WriteLine($"transfer SETUP: statusCode {answer.GetProperty("statusCode")}, tool error {YesOrNo(result.IsError == true)}");
    Console.WriteLine($"Session: {FindHeader(answer, "Session")}");
    Console.WriteLine($"Transport: {FindHeader(answer, "Transport")}");
}

// PLAY, which transfer refuses: the failure's kind and text, then how many exchanges reached the server.
static async Task PrintRefusedPlayAsync(McpClient curl, McpClient surl, string serverId, string streamUrl)
{
    CallToolResult result = await TransferAsync(curl, streamUrl, "PLAY", headerName: null, headerValue: null);
    JsonElement failure = ReadJsonAnswer(result).GetProperty("failure");
    Console.WriteLine($"transfer PLAY: tool error {YesOrNo(result.IsError == true)}, failure {failure.GetProperty("kind").GetString()}");
    Console.WriteLine(failure.GetProperty("text").GetString());

    // Give a request that was sent time to be recorded before counting.
    await Task.Delay(TimeSpan.FromSeconds(1));
    JsonElement exchanges = await GetExchangesAsync(surl, serverId);
    Console.WriteLine($"exchanges: {exchanges.GetArrayLength()}");
}

// The description curl-mcp gives transfer's method argument, as tools/list answers it.
static async Task PrintMethodDescriptionAsync(McpClient curl)
{
    IList<McpClientTool> tools = await curl.ListToolsAsync();
    McpClientTool transfer = tools.Single(tool => tool.Name == "transfer");
    JsonElement methodArgument = transfer.JsonSchema.GetProperty("properties").GetProperty("method");
    Console.WriteLine($"method: {methodArgument.GetProperty("description").GetString()}");
}

// The first line each client sent in each exchange: the request line as it reached the server.
static async Task PrintRequestLinesAsync(McpClient surl, string serverId, int expectedExchanges)
{
    JsonElement exchanges = await WaitForAnsweredExchangesAsync(surl, serverId, expectedExchanges);
    foreach (JsonElement exchange in exchanges.EnumerateArray())
    {
        string received = exchange.GetProperty("chunks")[0].GetProperty("data").GetString()!;
        string requestLine = received.Split("\r\n")[0];
        Console.WriteLine($"exchange {exchange.GetProperty("exchange_id")} received: {requestLine}");
    }
}

static async Task<JsonElement> GetExchangesAsync(McpClient surl, string serverId)
{
    CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    return result.StructuredContent!.Value.GetProperty("exchanges").Clone();
}

// get_exchanges, asked again until every expected exchange has its reply: the server's record can
// trail curl by a moment. At most 10 s.
static async Task<JsonElement> WaitForAnsweredExchangesAsync(McpClient surl, string serverId, int expectedExchanges)
{
    JsonElement exchanges = default;
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        exchanges = await GetExchangesAsync(surl, serverId);
        bool isEveryExchangeAnswered = exchanges.GetArrayLength() >= expectedExchanges
            && exchanges.EnumerateArray().All(HasReply);
        if (isEveryExchangeAnswered)
        {
            return exchanges;
        }

        await Task.Delay(100);
    }

    return exchanges;
}

// True once the exchange's last chunk is something the server sent.
static bool HasReply(JsonElement exchange)
{
    JsonElement finalChunk = exchange.GetProperty("chunks").EnumerateArray().LastOrDefault();
    return finalChunk is { ValueKind: JsonValueKind.Object } && finalChunk.GetProperty("direction").GetString() == "sent";
}

static string FindHeader(JsonElement answer, string headerName)
{
    JsonElement header = answer.GetProperty("headers")
        .EnumerateArray()
        .FirstOrDefault(candidate => string.Equals(candidate.GetProperty("name").GetString(), headerName, StringComparison.OrdinalIgnoreCase));
    return header.ValueKind is JsonValueKind.Object ? header.GetProperty("value").GetString()! : "(none)";
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

static string YesOrNo(bool isTrue) => isTrue ? "yes" : "no";
