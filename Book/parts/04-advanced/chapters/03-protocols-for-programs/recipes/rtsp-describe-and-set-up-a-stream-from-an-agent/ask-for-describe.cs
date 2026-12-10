// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts an RTSP server with surl-mcp, asks curl-mcp for DESCRIBE or SETUP, and reads back
// with get_exchanges the request that really reached the server.
// Run: dotnet run ask-for-describe.cs -- <case>
//   describe   transfer with method DESCRIBE, then the request the server received (the default)
//   answer     transfer with method DESCRIBE, then the answer it hands back
//   setup      transfer with method SETUP and a Transport header, then the request the server received
//   curl-tool  the curl tool with -X DESCRIBE, then the request the server received
//   schema     what transfer's own description says of its method argument
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "describe";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// An RTSP server on a free port that serves one file from memory as a stream.
JsonElement server = await StartRtspServerAsync(surl);
string serverId = server.GetProperty("server_id").GetString()!;
string streamUrl = server.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

switch (scenario)
{
    case "describe":
        await AskWithTransferAsync(curl, streamUrl, "DESCRIBE", "Accept", "application/sdp");
        await PrintReceivedRequestAsync(surl, serverId);
        break;
    case "answer":
        await PrintTransferAnswerAsync(curl, streamUrl);
        break;
    case "setup":
        await AskWithTransferAsync(curl, streamUrl, "SETUP", "Transport", "RTP/AVP;unicast;client_port=5000-5001");
        await PrintReceivedRequestAsync(surl, serverId);
        break;
    case "curl-tool":
        await AskWithCurlToolAsync(curl, streamUrl);
        await PrintReceivedRequestAsync(surl, serverId);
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

// transfer with an RTSP method and the header that method needs; the agent reads the status, the
// method curl-mcp reports it used, and whether the call was a tool error.
static async Task AskWithTransferAsync(McpClient curl, string streamUrl, string method, string headerName, string headerValue)
{
    var request = new Dictionary<string, object?>
    {
        ["url"] = streamUrl,
        ["method"] = method,
        ["headers"] = new JsonArray(new JsonObject { ["name"] = headerName, ["value"] = headerValue }),
    };
    CallToolResult result = await curl.CallToolAsync("transfer", request);
    JsonElement answer = ReadJsonAnswer(result);
    string effectiveMethod = answer.GetProperty("info").GetProperty("effectiveMethod").GetString()!;
    Console.WriteLine($"transfer {method}: statusCode {answer.GetProperty("statusCode")}, effectiveMethod {effectiveMethod}, tool error {YesOrNo(result.IsError == true)}");
}

// The answer transfer hands back for DESCRIBE: its headers, then its body.
static async Task PrintTransferAnswerAsync(McpClient curl, string streamUrl)
{
    var request = new Dictionary<string, object?> { ["url"] = streamUrl, ["method"] = "DESCRIBE" };
    CallToolResult result = await curl.CallToolAsync("transfer", request);
    JsonElement answer = ReadJsonAnswer(result);
    Console.WriteLine($"statusCode: {answer.GetProperty("statusCode")}");
    foreach (JsonElement header in answer.GetProperty("headers").EnumerateArray())
    {
        Console.WriteLine($"{header.GetProperty("name").GetString()}: {header.GetProperty("value").GetString()}");
    }

    string bodyContent = answer.GetProperty("body").GetProperty("content").GetString()!;
    Console.WriteLine($"body: \"{bodyContent}\"");
}

// The curl tool with -X DESCRIBE, as on the command line; the agent reads curl's exit code.
static async Task AskWithCurlToolAsync(McpClient curl, string streamUrl)
{
    string[] curlArguments = ["-s", "-X", "DESCRIBE", "-w", "%{http_code}", streamUrl];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    JsonElement answer = ReadJsonAnswer(result);
    string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"curl -X DESCRIBE: exitCode {answer.GetProperty("exitCode")}, standardOutput \"{standardOutput}\", tool error {YesOrNo(result.IsError == true)}");
}

// The description curl-mcp gives transfer's method argument, as tools/list answers it.
static async Task PrintMethodDescriptionAsync(McpClient curl)
{
    IList<McpClientTool> tools = await curl.ListToolsAsync();
    McpClientTool transfer = tools.Single(tool => tool.Name == "transfer");
    JsonElement methodArgument = transfer.JsonSchema.GetProperty("properties").GetProperty("method");
    Console.WriteLine($"method: {methodArgument.GetProperty("description").GetString()}");
}

// Every request the server received, each as JSON spells it so each \r\n shows.
static async Task PrintReceivedRequestAsync(McpClient surl, string serverId)
{
    JsonElement exchanges = await WaitForOneExchangeAsync(surl, serverId);
    foreach (JsonElement exchange in exchanges.EnumerateArray())
    {
        JsonElement firstChunk = exchange.GetProperty("chunks")[0];
        Console.WriteLine($"exchange {exchange.GetProperty("exchange_id")} {firstChunk.GetProperty("direction")}: {firstChunk.GetProperty("data").GetRawText()}");
    }
}

// get_exchanges, asked again until the one exchange has its reply: the server's record can trail
// curl by a moment. At most 10 s.
static async Task<JsonElement> WaitForOneExchangeAsync(McpClient surl, string serverId)
{
    JsonElement exchanges = default;
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
        exchanges = result.StructuredContent!.Value.GetProperty("exchanges").Clone();
        if (HasReply(exchanges))
        {
            return exchanges;
        }

        await Task.Delay(100);
    }

    return exchanges;
}

// True once there is an exchange and its last chunk is something the server sent.
static bool HasReply(JsonElement exchanges)
{
    JsonElement newestExchange = exchanges.EnumerateArray().LastOrDefault();
    if (newestExchange.ValueKind is not JsonValueKind.Object)
    {
        return false;
    }

    JsonElement finalChunk = newestExchange.GetProperty("chunks").EnumerateArray().LastOrDefault();
    return finalChunk is { ValueKind: JsonValueKind.Object } && finalChunk.GetProperty("direction").GetString() == "sent";
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

static string YesOrNo(bool isTrue) => isTrue ? "yes" : "no";
