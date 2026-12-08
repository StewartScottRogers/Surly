// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent replays a topic on a surl Kafka broker from an offset: surl-mcp starts the broker and reads
// its log, curl-mcp consumes. Run: dotnet run replay.cs -- <case>
//   solution      a consume from the saved offset 3
//   whole-log     no offset, and offset 0
//   caught-up     an offset equal to the record count
//   past-the-end  an offset past the end
//   not-a-number  an offset that is not a number
//   read-log      the broker's own log, with offsets
//   fresh-broker  the saved offset against a new, empty broker
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string caseName = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

(string serverId, string brokerUrl) = await StartBrokerAsync();

// Five records: a, b and c through surl-mcp, d and e through curl, as two kinds of producer.
foreach (string value in new[] { "a", "b", "c" })
{
    await PublishAsync(value);
}

await ProduceWithCurlAsync("d");
await ProduceWithCurlAsync("e");

switch (caseName)
{
    case "solution":
        await ConsumeAsync("orders?offset=3");
        break;
    case "whole-log":
        await ConsumeAsync("orders");
        await ConsumeAsync("orders?offset=0");
        break;
    case "caught-up":
        await ConsumeAsync("orders?offset=5");
        await PublishAsync("f");
        await ConsumeAsync("orders?offset=5");
        break;
    case "past-the-end":
        await ConsumeAsync("orders?offset=9");
        break;
    case "not-a-number":
        await ConsumeAsync("orders?offset=abc");
        break;
    case "read-log":
        await ReadLogAsync(3);
        await ReadLogAsync(0, limit: 2);
        await ReadLogAsync(9);
        break;
    case "fresh-broker":
        (_, brokerUrl) = await StartBrokerAsync();
        await ConsumeAsync("orders?offset=5");
        break;
    default:
        Console.Error.WriteLine($"unknown case {caseName}");
        return 2;
}

return 0;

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

// start_server answers server_id and bound_urls; the broker takes anonymous clients, for a test.
async Task<(string ServerId, string BrokerUrl)> StartBrokerAsync()
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "kafka://127.0.0.1:0" },
        ["arguments"] = new[] { "--allow-anonymous" },
    });
    JsonElement startedBroker = started.StructuredContent!.Value;
    string newServerId = startedBroker.GetProperty("server_id").GetString()!;
    string newBrokerUrl = startedBroker.GetProperty("bound_urls")[0].GetString()!;
    return (newServerId, newBrokerUrl);
}

// publish_message appends a record to the topic, as a producer would.
async Task PublishAsync(string payload) => await surl.CallToolAsync("publish_message", new Dictionary<string, object?>
{
    ["server_id"] = serverId,
    ["topic"] = "orders",
    ["payload"] = payload,
});

// read_log reads the topic from an offset, with the offsets that curl never prints.
async Task ReadLogAsync(int fromOffset, int? limit = null)
{
    var readArguments = new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = "orders",
        ["from_offset"] = fromOffset,
    };
    if (limit is { } recordLimit)
    {
        readArguments["limit"] = recordLimit;
    }

    CallToolResult result = await surl.CallToolAsync("read_log", readArguments);
    if (result.IsError == true)
    {
        Console.WriteLine($"read_log {fromOffset}: error: {result.Content.OfType<TextContentBlock>().Single().Text}");
        return;
    }

    JsonElement page = result.StructuredContent!.Value;
    IEnumerable<string> records = page
        .GetProperty("records")
        .EnumerateArray()
        .Select(record => $"{record.GetProperty("offset").GetInt32()}={record.GetProperty("text").GetString()}");
    int nextOffset = page.GetProperty("next_offset").GetInt32();
    bool hasMore = page.GetProperty("has_more").GetBoolean();
    Console.WriteLine($"read_log {fromOffset}: {string.Join(" ", records)}, next {nextOffset}, more {hasMore}");
}

// The curl tool runs curl's own arguments, as the console would. Without -d, a kafka: URL consumes.
// -sS keeps the progress meter out and the error in. Its answer is text, as JSON.
async Task<CurlAnswer> RunCurlAsync(params string[] curlArguments)
{
    string[] quietArguments = ["-sS", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    return new CurlAnswer(result.IsError == true, answer.RootElement.Clone());
}

Task ProduceWithCurlAsync(string value) => RunCurlAsync("-d", value, brokerUrl + "orders");

async Task ConsumeAsync(string topicAndQuery)
{
    CurlAnswer answer = await RunCurlAsync(brokerUrl + topicAndQuery);
    JsonElement root = answer.Root;
    int exitCode = root.GetProperty("exitCode").GetInt32();
    string output = root.GetProperty("standardOutput").GetProperty("content").GetString()!.Replace("\n", "|");
    string error = root.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    string toolErrorWord = answer.IsToolError ? "yes" : "no";
    string errorPart = error == "" ? "" : $", error {error}";
    Console.WriteLine($"curl exit {exitCode}, tool error {toolErrorWord}, output [{output}]{errorPart}");
}

record CurlAnswer(bool IsToolError, JsonElement Root);
