// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts one surl that speaks STOMP and MQTT 5 with surl-mcp, runs the new service (an MQTT 5 subscriber) and
// the old one (STOMP sends) with curl-mcp's curl tool, shows a message crossing, and reads what the broker kept,
// over the official MCP SDK.
// Run: dotnet run join.cs -- <case>
//   solution        two orders sent to /topic/orders/created; what the new service on orders/created received
//   whole           the same, every message the new service received
//   kept            the same, then the topic's retained message, read with read_retained_message
//   stomp-retained  the same, then a STOMP subscriber to the topic
//   dotted          the old service sends to /topic/orders.created
//   queue           the old service sends to /queue/orders/created
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string chosenCase = args[0];
const string NewServiceTopic = "orders/created";
const string LastOrder = "order 1002\n";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string here = Directory.GetCurrentDirectory();
string receivedFile = Path.Combine(here, "got.txt");
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: one broker for both services, STOMP and MQTT 5 on one message bus, keeping the latest message under
// orders/.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "stomp://127.0.0.1:0", "mqtt5://127.0.0.1:0" },
    ["arguments"] = new[] { "--allow-anonymous", "--topic", "orders/#;retain" },
});
JsonElement server = started.StructuredContent!.Value;
string serverId = server.GetProperty("server_id").GetString()!;
string stomp = server.GetProperty("bound_urls")[0].GetString()!;
string mqtt5 = server.GetProperty("bound_urls")[1].GetString()!;

string destination = chosenCase switch
{
    "dotted" => "topic/orders.created",
    "queue" => "queue/orders/created",
    _ => "topic/orders/created",
};
string[]? received = await JoinAsync(destination, NewServiceTopic);
if (received is null)
{
    Console.WriteLine($"nothing crossed from /{destination} to {NewServiceTopic}");
    return 1;
}

switch (chosenCase)
{
    case "whole":
        PrintLines(received);
        break;
    case "kept":
        await PrintRetainedMessageAsync();
        break;
    case "stomp-retained":
        await PrintWhatAStompSubscriberIsSentAsync();
        break;
    default:
        PrintOrders(received);
        break;
}

return 0;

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

void PrintLines(IEnumerable<string> lines)
{
    Console.Write(string.Concat(lines.Select(line => line + "\n")));
}

void PrintOrders(IEnumerable<string> lines)
{
    IEnumerable<string> orders = lines.Where(line => line.StartsWith("order "));
    PrintLines(orders);
}

// The broker's own record: the topic's retained message, read without a client. The store may trail the
// subscriber a moment, so look for at most ten seconds.
async Task PrintRetainedMessageAsync()
{
    JsonElement kept = default;
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed < TimeSpan.FromSeconds(10))
    {
        kept = await ReadRetainedMessageAsync();
        bool isLastOrderKept = kept.TryGetProperty("text", out JsonElement text) && text.GetString() == LastOrder;
        if (isLastOrderKept)
        {
            break;
        }

        await Task.Delay(200);
    }

    string? keptText = kept.TryGetProperty("text", out JsonElement found) ? found.GetString() : "nothing\n";
    Console.Write($"kept on {NewServiceTopic}: {keptText}");
}

async Task<JsonElement> ReadRetainedMessageAsync()
{
    CallToolResult read = await surl.CallToolAsync("read_retained_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = NewServiceTopic,
    });
    return read.StructuredContent!.Value.Clone();
}

// A STOMP subscriber to the same topic. Nothing comes, so -m 3 ends the wait.
async Task PrintWhatAStompSubscriberIsSentAsync()
{
    JsonElement subscribed = await CurlAsync("-s", "-m", "3", stomp + "topic/orders/created");
    JsonElement exitCode = subscribed.GetProperty("exitCode");
    string output = subscribed.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.WriteLine($"STOMP subscriber: exit code {exitCode}, {output.Length} characters");
}

// The test: starts the new service, has the old one send ping until the new one has it (ten tries a second apart at
// most), then two orders, and waits, ten seconds at most, for the second. Answers every line the new service
// received, or null if nothing crossed.
async Task<string[]?> JoinAsync(string from, string topic)
{
    File.Delete(receivedFile);
    StartNewService(topic);

    bool hasJoined = await SendPingsUntilReceivedAsync(from);
    if (!hasJoined)
    {
        return null;
    }

    await SendAsync(from, "order 1001\n");
    await SendAsync(from, LastOrder);
    await WaitForAsync(() => ReadReceived().Contains("order 1002"), TimeSpan.FromSeconds(10));
    return ReadReceived();
}

// The new service: an MQTT 5 subscriber stays subscribed and writes each message to got.txt as it arrives.
// The call is left running while the agent goes on; -m 30 ends it if nothing else does.
void StartNewService(string topic)
{
    _ = curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "-m", "30", "-o", "got.txt", mqtt5 + topic },
    }).AsTask();
}

// got.txt as far as it is written; curl-mcp still has it open, so share it, and an absent file is nothing yet.
string[] ReadReceived()
{
    try
    {
        using var file = new FileStream(receivedFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        string written = new StreamReader(file).ReadToEnd();
        return written.Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }
    catch (IOException)
    {
        return [];
    }
}

async Task<bool> SendPingsUntilReceivedAsync(string from)
{
    for (int attempt = 0; attempt < 10; attempt++)
    {
        await SendAsync(from, "ping\n");
        bool hasPing = await WaitForAsync(() => ReadReceived().Contains("ping"), TimeSpan.FromSeconds(1));
        if (hasPing)
        {
            return true;
        }
    }

    return false;
}

// Checks every 50 ms until the condition holds or the limit passes; answers whether it held.
async Task<bool> WaitForAsync(Func<bool> condition, TimeSpan limit)
{
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed < limit)
    {
        if (condition())
        {
            return true;
        }

        await Task.Delay(50);
    }

    return false;
}

// The old service: the curl tool sends the message over STOMP, read from its standard input to keep the line feed.
async Task SendAsync(string to, string message)
{
    await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "--data-binary", "@-", stomp + to },
        ["stdin"] = message,
    });
}

async Task<JsonElement> CurlAsync(params string[] arguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = arguments });
    string resultText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(resultText).RootElement.Clone();
}
