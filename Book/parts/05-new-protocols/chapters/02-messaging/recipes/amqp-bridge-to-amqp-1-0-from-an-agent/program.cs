// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent bridges AMQP 0-9-1 and AMQP 1.0 on one surl-mcp server: curl-mcp sends and receives over each
// version, and surl-mcp says when a message has reached the queue.
// Run: dotnet run program.cs -- <scenario>
//   solution  send over 0-9-1, receive over 1.0, then look again over 0-9-1
//   reverse   send over 1.0, receive over 0-9-1
//   order     one message from each version, received in the order sent
//   address   a different address holds nothing; the message is still on orders
//   wrong     a wrong password on each listener
//   locked    a server started without --allow-plaintext-auth
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";
bool shouldAllowPlaintextLogin = scenario != "locked";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: one server, an AMQP 0-9-1 listener and an AMQP 1.0 listener, one account, one message bus.
var serverArguments = new List<string> { "--user", "alice:s3cret" };
if (shouldAllowPlaintextLogin)
{
    serverArguments.Add("--allow-plaintext-auth");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "amqp://127.0.0.1:0", "amqp1://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
JsonElement boundUrls = startedServer.GetProperty("bound_urls");
string amqp091BaseUrl = boundUrls[0].GetString()! + "%2F/";   // %2F is the virtual host /
string amqp1BaseUrl = boundUrls[1].GetString()!;               // AMQP 1.0 has only an address
long lastSequence = 0;

switch (scenario)
{
    case "solution":
        await SendAsync("0-9-1", "hello");
        await ReceiveAsync("over 1.0", "1.0", "orders");
        await ReceiveAsync("over 0-9-1 after", "0-9-1", "orders");
        await PrintWhatIsLeftOnOrdersAsync();
        break;
    case "reverse":
        await SendAsync("1.0", "back");
        await ReceiveAsync("over 0-9-1", "0-9-1", "orders");
        break;
    case "order":
        await SendAsync("0-9-1", "one");
        await SendAsync("1.0", "two");
        await ReceiveAsync("first over 0-9-1", "0-9-1", "orders");
        await ReceiveAsync("second over 0-9-1", "0-9-1", "orders");
        break;
    case "address":
        await SendAsync("0-9-1", "only-orders");
        await ReceiveAsync("refunds over 1.0", "1.0", "refunds", waitSeconds: 2);
        await ReceiveAsync("orders over 1.0", "1.0", "orders");
        break;
    case "wrong":
        await ReceiveAsync("1.0", "1.0", "orders", password: "wrong");
        await ReceiveAsync("0-9-1", "0-9-1", "orders", password: "wrong");
        break;
    case "locked":
        await ReceiveAsync("1.0", "1.0", "orders");
        await ReceiveAsync("0-9-1", "0-9-1", "orders");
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

string QueueUrl(string version, string queue)
{
    string baseUrl = version == "0-9-1" ? amqp091BaseUrl : amqp1BaseUrl;
    return baseUrl + queue;
}

// curl-mcp's curl tool runs curl with the arguments given: -d is a send, no -d a receive. An AMQP 1.0
// receive from an empty address waits, so every receive carries -m, curl's time limit in seconds.
async Task SendAsync(string version, string text)
{
    await RunCurlAsync(["-sS", "-u", "alice:s3cret", "-d", text, QueueUrl(version, "orders")]);
    await WaitUntilEnqueuedAsync();
}

// The send is asynchronous: wait, with a bound, for the bus to say the message is on the queue.
async Task WaitUntilEnqueuedAsync()
{
    for (int attempt = 0; attempt < 10; attempt++)
    {
        JsonElement busChange = await WaitForNextBusChangeAsync();
        lastSequence = busChange.GetProperty("sequence").GetInt64();
        bool isEnqueued = busChange.GetProperty("change").GetString() == "enqueued";
        if (isEnqueued)
        {
            return;
        }
    }

    throw new TimeoutException("no enqueued event");
}

async Task<JsonElement> WaitForNextBusChangeAsync()
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "bus",
        ["after_sequence"] = lastSequence,
        ["timeout_ms"] = 10000,
    });
    JsonElement waitResult = waited.StructuredContent!.Value;
    if (!waitResult.TryGetProperty("event", out JsonElement busChange))
    {
        throw new TimeoutException("the bus did not report the message in 10 s");
    }

    return busChange;
}

async Task ReceiveAsync(string label, string version, string queue, int waitSeconds = 5, string password = "s3cret")
{
    string[] curlArguments = ["-sS", "-m", waitSeconds.ToString(), "-u", $"alice:{password}", QueueUrl(version, queue)];
    CurlAnswer answer = await RunCurlAsync(curlArguments);
    string toolErrorWord = answer.IsToolError ? "yes" : "no";
    string line = $"{label}: exit {answer.ExitCode}, tool error {toolErrorWord}, output [{answer.Output}]";
    bool hasError = answer.Error.Length > 0;
    Console.WriteLine(hasError ? $"{line}, error {answer.Error}" : line);
}

// browse_queue lists what is ready on the queue without taking it, and counts what is in flight.
// The receivers have gone, but the server settles what they took only once it has noticed: browse
// again until nothing is in flight, for at most 10 s.
async Task PrintWhatIsLeftOnOrdersAsync()
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    JsonElement queuePage = await BrowseOrdersAsync();
    while (InFlightCount(queuePage) > 0 && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        queuePage = await BrowseOrdersAsync();
    }

    int readyCount = queuePage.GetProperty("ready_count").GetInt32();
    Console.WriteLine($"queue orders: ready {readyCount}, in flight {InFlightCount(queuePage)}");
}

static int InFlightCount(JsonElement queuePage) => queuePage.GetProperty("in_flight_count").GetInt32();

async Task<JsonElement> BrowseOrdersAsync()
{
    CallToolResult browsed = await surl.CallToolAsync("browse_queue", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["queue"] = "orders",
    });
    return browsed.StructuredContent!.Value.Clone();
}

async Task<CurlAnswer> RunCurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answerDocument = JsonDocument.Parse(answerText);
    JsonElement answer = answerDocument.RootElement;
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    bool isToolError = result.IsError == true;
    string output = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string error = answer.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    return new CurlAnswer(exitCode, isToolError, output, error);
}

record CurlAnswer(int ExitCode, bool IsToolError, string Output, string Error);
