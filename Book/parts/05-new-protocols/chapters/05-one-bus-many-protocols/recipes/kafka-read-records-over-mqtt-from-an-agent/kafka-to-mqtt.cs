// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent checks that a Kafka record reaches an MQTT 5 subscriber: surl-mcp serves both on one bus, the curl tool
// produces to shop.orders and subscribes to shop/orders, and surl-mcp's store tools read what was kept.
// Run: dotnet run kafka-to-mqtt.cs -- <case>
//   transfer      produce one record, subscribe over MQTT 5 (the default)
//   store         the same, then read the store under each spelling
//   ends          the same transfer, then the subscriber's curl exit
//   reverse       publish_message to shop/orders, then consume shop.orders over Kafka
//   no-anonymous  a producer with no login, on a server without --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "transfer";
bool shouldAllowAnonymous = scenario != "no-anonymous";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// Kafka and MQTT 5 on one bus; the last message under shop/ is kept, and an MQTT 5 subscribe ends once it is sent.
List<string> serverArguments = ["--topic", "shop/#;retain", "--mqtt5-disconnect-after-retained"];
if (shouldAllowAnonymous)
{
    serverArguments.Add("--allow-anonymous");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "kafka://127.0.0.1:0", "mqtt5://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string kafkaBaseUrl = boundUrls[0].GetString()!;
string mqtt5BaseUrl = boundUrls[1].GetString()!;

if (scenario == "reverse")
{
    await PublishOverMqttAndConsumeOverKafkaAsync();
    return 0;
}

await ProduceOneRecordAsync();
if (scenario == "no-anonymous")
{
    return 0;
}

JsonElement subscribed = await RunCurlAsync("-s", "-S", "-m", "10", mqtt5BaseUrl + "shop/orders");
Console.WriteLine($"MQTT subscriber of shop/orders: [{StandardOutput(subscribed)}]");
if (scenario == "ends")
{
    Console.WriteLine($"subscriber exit {ExitCode(subscribed)}");
}

if (scenario == "store")
{
    await ReadTheStoreUnderEachSpellingAsync();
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

// The test's own publish, under the MQTT name, then a Kafka consumer of the Kafka name.
async Task PublishOverMqttAndConsumeOverKafkaAsync()
{
    await CallSurlToolAsync("publish_message", new() { ["topic"] = "shop/orders", ["payload"] = "order-1001 placed" });
    JsonElement consumed = await RunCurlAsync("-s", "-S", "-m", "10", kafkaBaseUrl + "shop.orders");
    string recordsOnOneLine = StandardOutput(consumed).Replace("\n", "|");
    Console.WriteLine($"Kafka consumer of shop.orders: [{recordsOnOneLine}]");
}

async Task ProduceOneRecordAsync()
{
    JsonElement produced = await RunCurlAsync("-s", "-S", "-m", "10", "-d", "order-1001 placed", kafkaBaseUrl + "shop.orders");
    string errorText = produced.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    string producerLine = $"producer exit {ExitCode(produced)} {errorText}";
    Console.WriteLine(producerLine.TrimEnd());
}

async Task ReadTheStoreUnderEachSpellingAsync()
{
    JsonElement retained = await CallSurlToolAsync("read_retained_message", new() { ["topic"] = "shop/orders" });
    Console.WriteLine($"read_retained_message shop/orders: {retained.GetProperty("text").GetString()}");

    JsonElement log = await CallSurlToolAsync("read_log", new() { ["topic"] = "shop/orders" });
    IEnumerable<string> records = log.GetProperty("records")
        .EnumerateArray()
        .Select(record => $"{record.GetProperty("offset")} {record.GetProperty("text")}");
    Console.WriteLine($"read_log shop/orders: {string.Join(", ", records)}");

    // The Kafka spelling is a tool error, so it is called directly rather than through CallSurlToolAsync.
    CallToolResult dotted = await surl.CallToolAsync("read_log", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = "shop.orders",
    });
    string errorText = dotted.Content.OfType<TextContentBlock>().First().Text;
    Console.WriteLine($"read_log shop.orders: tool error {dotted.IsError}, {errorText}");
}

// A surl-mcp tool on this server: its structured answer.
async Task<JsonElement> CallSurlToolAsync(string tool, Dictionary<string, object?> toolArguments)
{
    toolArguments["server_id"] = serverId;
    CallToolResult result = await surl.CallToolAsync(tool, toolArguments);
    return result.StructuredContent!.Value;
}

// curl-mcp answers in text, as JSON, also when curl's exit is not 0.
async Task<JsonElement> RunCurlAsync(params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

static int ExitCode(JsonElement answer) => answer.GetProperty("exitCode").GetInt32();

static string StandardOutput(JsonElement answer) => answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
