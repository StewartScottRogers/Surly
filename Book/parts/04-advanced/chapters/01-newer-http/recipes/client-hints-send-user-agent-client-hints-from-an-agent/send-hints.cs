// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches a file through curl-mcp's curl tool with --client-hints and reads back, with
// surl-mcp's get_exchanges, the request head the server received.
// Run: dotnet run send-hints.cs -- <case>
//   hints     curl --client-hints to 127.0.0.1 (the default)
//   off       the same request without --client-hints
//   last      --client-hints, then --no-client-hints
//   named     --client-hints to shop.example over plain http, pointed at 127.0.0.1 by --resolve
//   https     the same name over https, with --http1.1 and --cacert server.pem
//   agent     --client-hints with -A billing/2.1
//   override  --client-hints, with -H replacing Sec-CH-UA-Platform and dropping Sec-CH-UA-Mobile
//   by-hand   no --client-hints; transfer's headers field carries a browser's three hints
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "hints";
bool shouldUseHttps = scenario == "https";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

(string serverId, int port) = await StartServerWithOneFileAsync(surl, shouldUseHttps);

CallToolResult fetched = scenario == "by-hand"
    ? await FetchWithBrowserHintsByHandAsync(curl, port)
    : await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = CurlCommandLine(scenario, port) });
using JsonDocument answer = JsonDocument.Parse(ReadAnswerText(fetched));
PrintWhatCameBack(scenario, answer.RootElement);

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

// A server on a free port with one file in memory; for https, with the certificate setup made.
static async Task<(string ServerId, int Port)> StartServerWithOneFileAsync(McpClient surl, bool shouldUseHttps)
{
    var request = new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { shouldUseHttps ? "https://127.0.0.1:0" : "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    };
    if (shouldUseHttps)
    {
        request["arguments"] = new[] { "--cert", "server.pem", "--key", "server.key" };
    }

    CallToolResult started = await surl.CallToolAsync("start_server", request);
    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    var boundUrl = new Uri(server.GetProperty("bound_urls")[0].GetString()!);
    return (serverId, boundUrl.Port);
}

// curl-mcp's curl tool takes curl's own command line, so --client-hints and its partners work as
// on the console. -s keeps the progress meter out of the answer; the body comes back as standardOutput.
static List<string> CurlCommandLine(string scenario, int port)
{
    string loopbackUrl = $"http://127.0.0.1:{port}/hello.txt";
    List<string> options = scenario switch
    {
        "off" => [],
        "last" => ["--client-hints", "--no-client-hints"],
        "named" => ["--client-hints", "--resolve", $"shop.example:{port}:127.0.0.1"],
        "https" => ["--client-hints", "--http1.1", "--cacert", "server.pem", "--resolve", $"shop.example:{port}:127.0.0.1"],
        "agent" => ["--client-hints", "-A", "billing/2.1"],
        "override" => ["--client-hints", "-H", "Sec-CH-UA-Platform: \"Linux\"", "-H", "Sec-CH-UA-Mobile:"],
        _ => ["--client-hints"],
    };
    string url = scenario switch
    {
        "named" => $"http://shop.example:{port}/hello.txt",
        "https" => $"https://shop.example:{port}/hello.txt",
        _ => loopbackUrl,
    };

    return ["-s", .. options, url];
}

// transfer has no field for client hints; its headers field sends the ones a browser would, as given.
static async Task<CallToolResult> FetchWithBrowserHintsByHandAsync(McpClient curl, int port)
{
    var headers = new JsonArray(
        Header("Sec-CH-UA", "\"Chromium\";v=\"142\", \"Not_A Brand\";v=\"99\""),
        Header("Sec-CH-UA-Mobile", "?1"),
        Header("Sec-CH-UA-Platform", "\"Android\""));
    return await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = $"http://127.0.0.1:{port}/hello.txt",
        ["headers"] = headers,
    });
}

static JsonObject Header(string name, string value) => new() { ["name"] = name, ["value"] = value };

// The curl tool answers exitCode and standardOutput; transfer answers statusCode and body.
static void PrintWhatCameBack(string scenario, JsonElement answer)
{
    if (scenario == "by-hand")
    {
        Console.WriteLine($"statusCode: {answer.GetProperty("statusCode")}");
        return;
    }

    string body = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"exitCode: {answer.GetProperty("exitCode")}");
    Console.WriteLine($"body: {body.TrimEnd('\n')}");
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
