// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent tests a sensor-to-alert flow: surl-mcp is the MQTT broker and the mail server, curl-mcp publishes a
// reading as the sensor would and runs the service's calls, and surl-mcp reports the mail that arrived.
// Run: dotnet run program.cs -- <scenario>
//   solution   the boiler reads 81.5 against a limit of 75
//   quiet      readings at or under the limit, and a sensor that never published
#:package ModelContextProtocol.Core@2.4.0

using System.Globalization;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string here = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// One server is the broker and the mail server, with POP3 to read the mailbox; --topic keeps the latest message on every topic under sensors/.
CallToolResult startResult = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "mqtt://127.0.0.1:0", "smtp://127.0.0.1:0", "pop3://127.0.0.1:0" },
    ["arguments"] = new[] { "--allow-anonymous", "--topic", "sensors/#;retain" },
});
JsonElement started = startResult.StructuredContent!.Value;
string serverId = started.GetProperty("server_id").GetString()!;
JsonElement boundUrls = started.GetProperty("bound_urls");
string mqtt = boundUrls[0].GetString()!;
string smtp = boundUrls[1].GetString()!;
string pop3 = boundUrls[2].GetString()!;
long lastSequence = 0;

if (scenario == "solution")
{
    await TestAReadingPastTheLimitAsync();
}
else
{
    await TestReadingsThatSendNothingAsync();
}

await CallSurlAsync("stop_server", new());
return 0;

async Task TestAReadingPastTheLimitAsync()
{
    await PublishReadingAsync("boiler", "81.5");
    Console.WriteLine($"service: {await RunTheServiceAsync("boiler", 75)}");

    // The check: wait, at most 10 s, for the mail store to report the delivery, list the anonymous mailbox (the
    // empty owner), then read it over POP3 with the curl tool: message 1 is the alert, and the list has one line per message.
    JsonElement delivered = await WaitForEventAsync("store_changed", "mail");
    string change = delivered.GetProperty("change").GetString()!;
    string deliveredTo = delivered.GetProperty("name").GetString()!;
    Console.WriteLine($"delivered: {change} {deliveredTo}");

    JsonElement listed = await CallSurlAsync("list_messages", new() { ["owner"] = "", ["mailbox"] = "INBOX" });
    JsonElement messages = listed.GetProperty("messages");
    long firstUid = messages[0].GetProperty("uid").GetInt64();
    Console.WriteLine($"list_messages for the empty owner: {messages.GetArrayLength()} message(s), UID {firstUid}");

    (_, string alert) = await RunCurlAsync("-s", "-m", "10", $"{pop3}1");
    Console.WriteLine($"alert: {JoinTheShownLines(alert)}");
    Console.WriteLine($"mailbox: {await CountMessagesInTheMailboxAsync()} message(s)");

    JsonElement kept = await CallSurlAsync("read_retained_message", new() { ["topic"] = "sensors/boiler/temp" });
    Console.WriteLine($"kept: {DescribeKeptReading(kept)}");
}

async Task TestReadingsThatSendNothingAsync()
{
    await PublishReadingAsync("boiler", "64.0");
    Console.WriteLine($"service: {await RunTheServiceAsync("boiler", 75)}");
    await PublishReadingAsync("kiln", "75");
    Console.WriteLine($"service: {await RunTheServiceAsync("kiln", 75)}");

    JsonElement deliveries = await CallSurlAsync("get_events", new() { ["kinds"] = new[] { "store_changed" }, ["store"] = "mail" });
    Console.WriteLine($"deliveries: {deliveries.GetProperty("events").GetArrayLength()}");
    Console.WriteLine($"mailbox: {await CountMessagesInTheMailboxAsync()} message(s)");
    Console.WriteLine($"service: {await RunTheServiceAsync("pump", 75)}");
}

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = here },
    });
    return await McpClient.CreateAsync(transport);
}

// The sensor: curl -d publishes at QoS 0, which the broker does not acknowledge, so the call can return before the
// reading is kept. Wait, at most 10 s, for that exchange to end: by then the broker has applied it.
async Task PublishReadingAsync(string sensor, string reading)
{
    await RunCurlAsync("-s", "-m", "10", "-d", reading, $"{mqtt}sensors/{sensor}/temp");
    await WaitForEventAsync("exchange_ended");
}

// The service under test: reads a sensor's latest reading and past the limit mails ops@example.com.
async Task<string> RunTheServiceAsync(string sensor, double limit)
{
    string reading = await ReadLatestReadingAsync($"sensors/{sensor}/temp");
    if (reading.Length == 0)
    {
        return $"no reading from {sensor}";
    }

    bool isPastTheLimit = double.Parse(reading, CultureInfo.InvariantCulture) > limit;
    if (!isPastTheLimit)
    {
        return $"no alert for {sensor} at {reading}";
    }

    int exitCode = await MailTheAlertAsync(sensor, reading, limit);
    if (exitCode != 0)
    {
        return $"the alert failed, exit {exitCode}";
    }

    return $"alert sent for {sensor} at {reading}";
}

// Tries five times, a second apart, before giving up with an empty reading.
async Task<string> ReadLatestReadingAsync(string topic)
{
    for (int attempt = 1; attempt <= 5; attempt++)
    {
        if (attempt > 1)
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
        }

        string reading = await SubscribeOnceAsync(topic);
        if (reading.Length > 0)
        {
            return reading;
        }
    }

    return "";
}

// A subscriber is sent the topic's length in two bytes, the topic, then the payload.
async Task<string> SubscribeOnceAsync(string topic)
{
    (_, string answer) = await RunCurlAsync("-s", "-m", "10", $"{mqtt}{topic}");
    await WaitForEventAsync("exchange_ended");

    int headerLength = 2 + topic.Length;
    bool hasPayload = answer.Length > headerLength;
    return hasPayload ? answer[headerLength..] : "";
}

async Task<int> MailTheAlertAsync(string sensor, string reading, double limit)
{
    File.WriteAllText(Path.Combine(here, "alert.eml"),
        $"From: sensors@example.com\r\nTo: ops@example.com\r\nSubject: {sensor} at {reading} C\r\n\r\n{sensor} reads {reading} C, past the limit of {limit} C.\r\n");
    (int exitCode, _) = await RunCurlAsync(
        "-sS", "-m", "10", "--mail-from", "sensors@example.com", "--mail-rcpt", "ops@example.com", "-T", "alert.eml", smtp);
    return exitCode;
}

// Over POP3, the list of the mailbox has one line per message.
async Task<int> CountMessagesInTheMailboxAsync()
{
    (_, string list) = await RunCurlAsync("-s", "-m", "10", pop3);
    return list.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Length;
}

// Leaves out the Received: lines surl adds, which differ from run to run, and the blank lines.
static string JoinTheShownLines(string message)
{
    IEnumerable<string> shownLines = message
        .Split("\r\n")
        .Where(line => line.Length > 0)
        .Where(line => !line.StartsWith("Received:", StringComparison.Ordinal));
    return string.Join(" | ", shownLines);
}

static string DescribeKeptReading(JsonElement kept)
{
    if (!kept.TryGetProperty("text", out JsonElement text))
    {
        return "nothing";
    }

    return text.GetString()!;
}

// surl-mcp answers in structured content; the server is always this one.
async Task<JsonElement> CallSurlAsync(string tool, Dictionary<string, object?> arguments)
{
    arguments["server_id"] = serverId;
    CallToolResult result = await surl.CallToolAsync(tool, arguments);
    return result.StructuredContent?.Clone() ?? default;
}

// wait_for_event returns the first matching event after the last one seen, at most 10 s on.
async Task<JsonElement> WaitForEventAsync(string kind, string? store = null)
{
    var arguments = new Dictionary<string, object?>
    {
        ["kinds"] = new[] { kind },
        ["after_sequence"] = lastSequence,
        ["timeout_ms"] = 10000,
    };
    if (store is not null)
    {
        arguments["store"] = store;
    }

    JsonElement waited = await CallSurlAsync("wait_for_event", arguments);
    if (!waited.TryGetProperty("event", out JsonElement found))
    {
        throw new TimeoutException($"no {kind} event in 10 s");
    }

    lastSequence = found.GetProperty("sequence").GetInt64();
    return found;
}

// curl-mcp's curl tool runs curl with the arguments given; its answer is text, as JSON.
async Task<(int ExitCode, string Output)> RunCurlAsync(params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    JsonElement output = answer.GetProperty("standardOutput");
    string text = output.GetProperty("content").GetString()!;
    if (output.GetProperty("isBase64").GetBoolean())
    {
        text = Encoding.UTF8.GetString(Convert.FromBase64String(text));
    }

    return (answer.GetProperty("exitCode").GetInt32(), text);
}
