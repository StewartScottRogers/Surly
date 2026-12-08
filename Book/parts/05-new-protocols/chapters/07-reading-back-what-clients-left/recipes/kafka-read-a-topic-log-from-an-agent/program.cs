// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent reads the log a producer under test wrote to a Kafka topic, by offset and without consuming it, with
// surl-mcp's read_log, over the official MCP SDK. Run: dotnet run program.cs -- <case>
//   log       the producer writes four records; the agent reads the whole log (the default)
//   from      the agent reads from offset 2
//   paging    the agent reads two records at a time
//   replay    a consumer reads the topic after the agent has
//   past-end  the agent reads from an offset beyond the log
//   no-topic  the agent reads a topic nobody wrote to
//   closed    a broker with no --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "log";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// A Kafka broker. Every topic has one partition. --allow-anonymous lets the producer in with no login.
string[] serverArguments = scenario == "closed" ? [] : ["--allow-anonymous"];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "kafka://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string ordersTopicUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "orders";

if (scenario != "no-topic")
{
    await ProduceOrderStepsAsync();
}

switch (scenario)
{
    case "from":
        PrintPage(await ReadLogAsync("orders", 2, 100));
        break;
    case "paging":
        await ReadTwoAtATimeAsync();
        break;
    case "replay":
        await ReplayAsConsumerAsync();
        break;
    case "past-end":
        await ShowRefusedReadAsync("orders", 9);
        break;
    case "no-topic":
        await ShowRefusedReadAsync("refunds", 0);
        break;
    case "closed":
        await ShowRefusedReadAsync("orders", 0);
        break;
    default:
        PrintPage(await ReadLogAsync("orders", 0, 100));
        break;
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

// The producer under test: one record for each step of an order, written with curl.
async Task ProduceOrderStepsAsync()
{
    string[] orderSteps = ["order-1001:placed", "order-1001:paid", "order-1001:packed", "order-1001:shipped"];
    foreach (string step in orderSteps)
    {
        CurlRun run = await RunCurlAsync("-d", step, ordersTopicUrl);
        if (run.ExitCode != 0)
        {
            Console.WriteLine($"producer could not write: exit {run.ExitCode} ({run.Error})");
            return;
        }
    }
}

async Task ReadTwoAtATimeAsync()
{
    long nextOffset = 0;
    while (true)
    {
        JsonElement page = await ReadLogAsync("orders", nextOffset, 2);
        PrintPage(page, $"page from {nextOffset}");
        if (!page.GetProperty("has_more").GetBoolean())
        {
            return;
        }

        nextOffset = page.GetProperty("next_offset").GetInt64();
    }
}

// A consumer starts where it likes: the records are still there.
async Task ReplayAsConsumerAsync()
{
    PrintPage(await ReadLogAsync("orders", 0, 100), "read_log");
    CurlRun consumer = await RunCurlAsync(ordersTopicUrl + "?offset=2");
    string consumedRecords = consumer.Output
        .Replace("\r", "")
        .Replace("\n", ", ")
        .TrimEnd(',', ' ');
    Console.WriteLine($"consumer from offset 2: {consumedRecords}");
    PrintPage(await ReadLogAsync("orders", 0, 100), "read_log again");
}

// read_log reads the log of a topic from an offset, as many records as the limit, and takes nothing.
async Task<JsonElement> ReadLogAsync(string topic, long fromOffset, int limit)
{
    CallToolResult result = await surl.CallToolAsync("read_log", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
        ["from_offset"] = fromOffset,
        ["limit"] = limit,
    });
    return result.StructuredContent!.Value;
}

async Task ShowRefusedReadAsync(string topic, long fromOffset)
{
    CallToolResult result = await surl.CallToolAsync("read_log", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = topic,
        ["from_offset"] = fromOffset,
    });
    Console.WriteLine($"read_log of {topic} from {fromOffset}: tool error {result.IsError}, {TextOf(result)}");
}

void PrintPage(JsonElement page, string label = "read_log")
{
    JsonElement[] records = page.GetProperty("records").EnumerateArray().ToArray();
    Console.WriteLine($"{label}: {records.Length} records, next_offset {page.GetProperty("next_offset")}, has_more {page.GetProperty("has_more")}");
    foreach (JsonElement record in records)
    {
        Console.WriteLine($"  {record.GetProperty("offset")} {record.GetProperty("text").GetString()}");
    }
}

// The curl tool runs curl's own arguments; -s keeps the progress meter out and -S puts an error message back.
async Task<CurlRun> RunCurlAsync(params string[] curlArguments)
{
    string[] allArguments = ["-s", "-S", "--max-time", "20", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = allArguments,
    });
    JsonElement answer = JsonDocument.Parse(TextOf(result)).RootElement;
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string output = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string error = answer.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
    return new CurlRun(exitCode, output, error);
}

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;

record CurlRun(int ExitCode, string Output, string Error);
