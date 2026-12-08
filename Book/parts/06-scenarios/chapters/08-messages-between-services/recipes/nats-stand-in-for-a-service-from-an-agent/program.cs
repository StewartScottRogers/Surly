// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent stands in for a NATS service: surl-mcp is the NATS server, a curl-mcp subscriber listens on
// prices.get, the app's request is a second curl-mcp call, and the agent reads the request's reply subject
// from the server's record and answers it with publish_message.
// Run: dotnet run program.cs -- <scenario>
//   solution   the agent answers price=9.99
//   none       nothing is subscribed to prices.get
//   silent     the subscriber receives the request and the agent never answers
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";
bool isSilentStandIn = scenario == "silent";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "nats://127.0.0.1:0" },
    ["arguments"] = new[] { "--allow-anonymous" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string natsUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

if (scenario == "none")
{
    CurlRun unanswered = await RunCurlAsync("-sS", "-m", "10", "-d", "sku=A1", $"{natsUrl}prices.get?request");
    Console.WriteLine($"app: exit {unanswered.ExitCode}, {unanswered.Errors}");
    return 0;
}

// The listening side: a subscriber to prices.get that ends after one message. The call runs while the agent
// goes on; the server's record shows its SUB once the server has it.
Task<CurlRun> subscriber = RunCurlAsync("-sS", "-m", "20", $"{natsUrl}prices.get?count=1");
await FindInServerRecordAsync("received", @"SUB prices\.get 1\r\n");

// The app: a request with a reply subject of curl's own, which waits for one reply.
string appTimeoutSeconds = isSilentStandIn ? "3" : "10";
Task<CurlRun> app = RunCurlAsync("-sS", "-m", appTimeoutSeconds, "-d", "sku=A1", $"{natsUrl}prices.get?request");
Match appRequest = await FindInServerRecordAsync("received", @"PUB prices\.get (_INBOX\.[0-9a-f]+) 6\r\n");
string replySubject = appRequest.Groups[1].Value;
CurlRun subscriberRun = await subscriber;
string whatTheAppAsked = subscriberRun.Output.TrimEnd();

if (isSilentStandIn)
{
    Console.WriteLine($"the subscriber received: {whatTheAppAsked}");
    CurlRun unansweredApp = await app;
    Console.WriteLine($"app: exit {unansweredApp.ExitCode}, {unansweredApp.Errors}");
    return 0;
}

// The answer: publish_message puts price=9.99 on the bus under the reply subject, written as a topic.
await surl.CallToolAsync("publish_message", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["topic"] = replySubject.Replace('.', '/'),
    ["payload"] = "price=9.99",
});
CurlRun answeredApp = await app;
Console.WriteLine($"app got: {answeredApp.Output} (exit {answeredApp.ExitCode})");
Console.WriteLine($"the app asked: {whatTheAppAsked}");
Console.WriteLine($"reply subject: {replySubject}");

// The server's record of both sides: the app's PUB it received, and the reply it sent the app as a MSG on the inbox.
Console.WriteLine($"server record, the app's request: {appRequest.Value.TrimEnd()}");
string replyPattern = Regex.Escape($"MSG {replySubject} ") + @"\d+ 10\r\nprice=9\.99\r\n";
Match replyToApp = await FindInServerRecordAsync("sent", replyPattern);
string replyHeader = replyToApp.Value.Split('\r')[0];
Console.WriteLine($"server record, the reply sent to the app: {replyHeader}");
return 0;

// curl-mcp's curl tool runs curl with the arguments given; its answer is text, as JSON.
async Task<CurlRun> RunCurlAsync(params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string output = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string errors = answer.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    return new CurlRun(exitCode, output, errors);
}

// The server's record: get_exchanges gives what each client sent (received) and what the server sent it (sent),
// chunk by chunk. It is written as the server works, so look for the pattern every 100 ms, for at most 10 s.
async Task<Match> FindInServerRecordAsync(string direction, string pattern)
{
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        Match? found = await SearchServerRecordOnceAsync(direction, pattern);
        if (found is not null)
        {
            return found;
        }

        await Task.Delay(100);
    }

    throw new TimeoutException($"the server's record held no {direction} {pattern} after 10 s");
}

async Task<Match?> SearchServerRecordOnceAsync(string direction, string pattern)
{
    CallToolResult record = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["max_exchanges"] = 100,
    });
    JsonElement exchanges = record.StructuredContent!.Value.GetProperty("exchanges");
    foreach (JsonElement exchange in exchanges.EnumerateArray())
    {
        Match found = Regex.Match(JoinChunks(exchange, direction), pattern);
        if (found.Success)
        {
            return found;
        }
    }

    return null;
}

static string JoinChunks(JsonElement exchange, string direction)
{
    IEnumerable<string> chunkTexts = exchange.GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == direction)
        .Select(DecodeChunk);
    return string.Concat(chunkTexts);
}

static string DecodeChunk(JsonElement chunk)
{
    string data = chunk.GetProperty("data").GetString()!;
    bool isBase64 = chunk.TryGetProperty("encoding", out JsonElement encoding) && encoding.GetString() == "base64";
    if (!isBase64)
    {
        return data;
    }

    return Encoding.UTF8.GetString(Convert.FromBase64String(data));
}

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

record CurlRun(int ExitCode, string Output, string Errors);
