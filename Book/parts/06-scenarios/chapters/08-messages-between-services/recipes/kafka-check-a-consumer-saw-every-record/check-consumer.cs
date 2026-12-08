// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent checks that a consumer saw every record of a Kafka topic: curl-mcp is the consumer and what it
// reports is its output, surl-mcp reads the broker log, and the agent compares the two and names what the
// consumer missed. Run: dotnet run check-consumer.cs -- <scenario>
//   solution      the consumer reads from offset 0 and sees all six records
//   skipped       the consumer starts from offset 2, as if it had saved a wrong offset
//   late          the consumer ends after four records; two more are produced after it
//   pages         the log read three records at a time
//   kept          the log read before and after the consumer
//   past-the-end  a read of the log from an offset past the end
//   no-topic      a read of a topic nobody wrote to
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string here = Directory.GetCurrentDirectory();
await using McpClient surlHost = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", here);
await using McpClient curlHost = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", here);

// surl-mcp: a Kafka broker that takes anonymous clients, for a test.
CallToolResult started = await surlHost.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "kafka://127.0.0.1:0" },
    ["arguments"] = new[] { "--allow-anonymous" },
});
JsonElement broker = started.StructuredContent!.Value;
string serverId = broker.GetProperty("server_id").GetString()!;
string brokerUrl = broker.GetProperty("bound_urls")[0].GetString()!;
string ordersUrl = brokerUrl + "orders";

// The producers: the first three records through surl-mcp, the next through curl, as two kinds of producer.
// A Kafka produce is acknowledged by the broker before it returns, so the log holds each record at once.
foreach (string value in new[] { "evt-1", "evt-2", "evt-3" })
{
    await PublishThroughSurlAsync(value);
}

int lastNumberBeforeConsumer = scenario == "late" ? 4 : 6;
for (int number = 4; number <= lastNumberBeforeConsumer; number++)
{
    await ProduceThroughCurlAsync($"evt-{number}");
}

switch (scenario)
{
    case "solution":
    case "skipped":
    case "late":
        return await CheckTheConsumerSawEveryRecordAsync();
    case "pages":
        await PrintTheLogInPagesAsync();
        break;
    case "kept":
        await PrintTheLogAroundTheConsumerAsync();
        break;
    case "past-the-end":
        await ShowAsync("orders", 9);
        break;
    case "no-topic":
        await ShowAsync("refunds", 0);
        break;
}

return 0;

Task PublishThroughSurlAsync(string value) =>
    surlHost.CallToolAsync("publish_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = "orders",
        ["payload"] = value,
    }).AsTask();

Task ProduceThroughCurlAsync(string value) => CurlAsync("-sS", "-d", value, ordersUrl);

async Task<int> CheckTheConsumerSawEveryRecordAsync()
{
    // What the consumer reports is what the curl tool consumes: each value, a newline after each.
    int startOffset = scenario == "skipped" ? 2 : 0;
    string[] reported = await ConsumeAsync(startOffset);
    Console.WriteLine($"consumer reported: {string.Join(", ", reported)}");
    if (scenario == "late")
    {
        await ProduceThroughCurlAsync("evt-5");
        await ProduceThroughCurlAsync("evt-6");
    }

    List<LogRecord> log = await ReadAllAsync();
    string[] missed = [.. log
        .Where(record => !reported.Contains(record.Text))
        .Select(record => $"offset {record.Offset} {record.Text}")];
    Console.WriteLine($"the log holds {log.Count} records");

    bool hasMissedAny = missed.Length > 0;
    if (hasMissedAny)
    {
        Console.WriteLine($"the consumer missed {string.Join(", ", missed)}");
        return 1;
    }

    Console.WriteLine("the consumer saw every record");
    return 0;
}

async Task PrintTheLogInPagesAsync()
{
    long nextOffset = 0;
    bool hasMore = true;
    while (hasMore)
    {
        JsonElement page = await ReadLogAsync(nextOffset, limit: 3);
        string texts = string.Join(", ", RecordsOn(page).Select(record => record.Text));
        long pageNextOffset = page.GetProperty("next_offset").GetInt64();
        bool pageHasMore = page.GetProperty("has_more").GetBoolean();
        Console.WriteLine($"page from {nextOffset}: {texts}, next {pageNextOffset}, more {pageHasMore}");
        nextOffset = pageNextOffset;
        hasMore = pageHasMore;
    }
}

async Task PrintTheLogAroundTheConsumerAsync()
{
    List<LogRecord> before = await ReadAllAsync();
    Console.WriteLine($"before the consumer: {before.Count} records");
    string[] reported = await ConsumeAsync(0);
    Console.WriteLine($"the consumer reported: {reported.Length} records");
    List<LogRecord> after = await ReadAllAsync();
    Console.WriteLine($"after the consumer: {after.Count} records");
}

// The curl tool runs curl with the arguments given, as the console would; its answer is text, as JSON.
async Task<string> CurlAsync(params string[] arguments)
{
    CallToolResult result = await curlHost.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = arguments });
    using JsonDocument answer = JsonDocument.Parse(result.Content.OfType<TextContentBlock>().Single().Text);
    return answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;
}

// A consume from an offset writes each value and a newline, to the end of the log.
async Task<string[]> ConsumeAsync(int offset)
{
    string output = await CurlAsync("-sS", $"{ordersUrl}?offset={offset}");
    return output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
}

// read_log is the broker's own view of the topic: offsets and text, a page at a time.
async Task<JsonElement> ReadLogAsync(long fromOffset, int limit)
{
    CallToolResult result = await surlHost.CallToolAsync("read_log", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = "orders",
        ["from_offset"] = fromOffset,
        ["limit"] = limit,
    });
    return result.StructuredContent!.Value.Clone();
}

// The whole log: pages are followed with next_offset until has_more is false.
async Task<List<LogRecord>> ReadAllAsync()
{
    var records = new List<LogRecord>();
    long nextOffset = 0;
    bool hasMore = true;
    while (hasMore)
    {
        JsonElement page = await ReadLogAsync(nextOffset, limit: 100);
        records.AddRange(RecordsOn(page));
        nextOffset = page.GetProperty("next_offset").GetInt64();
        hasMore = page.GetProperty("has_more").GetBoolean();
    }

    return records;
}

// A read the broker refuses is a tool error whose text names the log.
async Task ShowAsync(string topic, long fromOffset)
{
    CallToolResult result = await surlHost.CallToolAsync("read_log", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
        ["from_offset"] = fromOffset,
    });
    string toolErrorAnswer = result.IsError == true ? "yes" : "no";
    string text = result.Content.OfType<TextContentBlock>().Single().Text;
    Console.WriteLine($"read_log {topic} from {fromOffset}: tool error {toolErrorAnswer}, {text}");
}

static IEnumerable<LogRecord> RecordsOn(JsonElement page) =>
    page.GetProperty("records")
        .EnumerateArray()
        .Select(record => new LogRecord(record.GetProperty("offset").GetInt64(), record.GetProperty("text").GetString()!));

static async Task<McpClient> StartHostAsync(string command, string rootVariable, string root)
{
    var options = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = root },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(options));
}

record LogRecord(long Offset, string Text);
