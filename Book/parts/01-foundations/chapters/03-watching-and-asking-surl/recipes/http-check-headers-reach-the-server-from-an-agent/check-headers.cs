// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent sends custom headers with curl-mcp's transfer and reads back, with surl-mcp's
// get_exchanges, the request head the server received.
// Run: dotnet run check-headers.cs -- <case>
//   sent        the API key and a trace ID (the default)
//   agent       the same, with transfer's userAgent field set
//   twice       the trace ID given twice
//   empty       the API key with an empty value
//   empty-sent  the API key with an empty value and sendEmpty
//   no-accept   an Accept header with an empty value
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "sent";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

(string serverId, string serverUrl) = await StartServerWithOneFileAsync(surl);

Dictionary<string, object?> request = BuildRequest(scenario, serverUrl + "hello.txt");
CallToolResult fetched = await curl.CallToolAsync("transfer", request);
using JsonDocument answer = JsonDocument.Parse(ReadAnswerText(fetched));
int statusCode = answer.RootElement.GetProperty("statusCode").GetInt32();
Console.WriteLine($"statusCode: {statusCode}");

string requestHead = await ReadReceivedRequestHeadAsync(surl, serverId);
foreach (string headLine in requestHead.Split("\r\n"))
{
    Console.WriteLine($"> {headLine}");
}

bool wasToolError = fetched.IsError is true;
return wasToolError ? 1 : 0;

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

// A server on a free port with one file in memory.
static async Task<(string ServerId, string ServerUrl)> StartServerWithOneFileAsync(McpClient surl)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;
    return (serverId, serverUrl);
}

// The request: headers is a list of name and value pairs, sent in that order.
static Dictionary<string, object?> BuildRequest(string scenario, string fileUrl)
{
    JsonObject apiKeyHeader = scenario switch
    {
        "empty" => Header("X-Api-Key", ""),
        "empty-sent" => Header("X-Api-Key", "", shouldSendEmpty: true),
        _ => Header("X-Api-Key", "k123"),
    };
    var headers = new JsonArray(apiKeyHeader, Header("X-Trace-Id", "7f3a9c"));

    if (scenario == "twice")
    {
        headers.Add(Header("X-Trace-Id", "again"));
    }

    if (scenario == "no-accept")
    {
        headers.Add(Header("Accept", ""));
    }

    var request = new Dictionary<string, object?> { ["url"] = fileUrl, ["headers"] = headers };
    if (scenario == "agent")
    {
        request["userAgent"] = "billing/2.1";
    }

    return request;
}

// An empty value removes the header; sendEmpty true sends it with nothing after the colon.
static JsonObject Header(string name, string value, bool shouldSendEmpty = false)
{
    var header = new JsonObject { ["name"] = name, ["value"] = value };
    if (shouldSendEmpty)
    {
        header["sendEmpty"] = true;
    }

    return header;
}

// What arrived: the first received chunk of the exchange holds the request head.
static async Task<string> ReadReceivedRequestHeadAsync(McpClient surl, string serverId)
{
    JsonElement record = await ReadSettledRecordAsync(surl, serverId);
    JsonElement firstExchange = record.GetProperty("exchanges")[0];
    JsonElement firstReceivedChunk = firstExchange
        .GetProperty("chunks")
        .EnumerateArray()
        .First(chunk => chunk.GetProperty("direction").GetString() == "received");
    string receivedText = firstReceivedChunk.GetProperty("data").GetString()!;
    return receivedText.Split("\r\n\r\n")[0];
}

// get_exchanges, asked again until the record ends with the server's reply and two answers 100 ms
// apart agree: the server's record can trail curl by a moment. At most 10 s, then the last answer.
static async Task<JsonElement> ReadSettledRecordAsync(McpClient surl, string serverId)
{
    JsonElement previousRecord = default;
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        JsonElement record = await ReadRecordAsync(surl, serverId);
        bool hasPreviousRecord = previousRecord.ValueKind is not JsonValueKind.Undefined;
        bool isUnchanged = hasPreviousRecord && record.GetRawText() == previousRecord.GetRawText();
        if (EndsWithReply(record) && isUnchanged)
        {
            return record;
        }

        previousRecord = record;
        await Task.Delay(100);
    }

    return previousRecord;
}

static async Task<JsonElement> ReadRecordAsync(McpClient surl, string serverId)
{
    CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_exchange_id"] = 0,
    });
    return result.StructuredContent!.Value.Clone();
}

// True once the newest exchange ends with something the server sent, as every finished exchange here does.
static bool EndsWithReply(JsonElement record)
{
    JsonElement newestExchange = record.GetProperty("exchanges").EnumerateArray().LastOrDefault();
    if (newestExchange.ValueKind is not JsonValueKind.Object)
    {
        return false;
    }

    JsonElement finalChunk = newestExchange.GetProperty("chunks").EnumerateArray().LastOrDefault();
    if (finalChunk.ValueKind is not JsonValueKind.Object)
    {
        return false;
    }

    return finalChunk.GetProperty("direction").GetString() == "sent";
}

static string ReadAnswerText(CallToolResult result) =>
    result.Content.OfType<TextContentBlock>().Single().Text;
