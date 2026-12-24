// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a Kafka broker that compresses the batches it serves (surl-mcp), puts three records in a topic,
// consumes them with curl-mcp's curl tool, and looks for the codec's mark in what the broker recorded.
// Run: dotnet run program.cs -- <codec>   (codec: gzip, snappy, lz4, zstd, none, or a word surl does not know)
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string codec = args[0];

// The bytes each codec starts its data with, as they appear in a Kafka batch.
var codecMarks = new Dictionary<string, byte[]>
{
    ["gzip"] = [0x1F, 0x8B, 0x08],
    ["snappy"] = [0x82, .. "SNAPPY"u8, 0x00],
    ["lz4"] = [0x04, 0x22, 0x4D, 0x18],
    ["zstd"] = [0x28, 0xB5, 0x2F, 0xFD],
};

string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "kafka://127.0.0.1:0" },
    ["arguments"] = new[] { "--allow-anonymous", "--kafka-fetch-compression", codec },
});
JsonElement startedServer = started.StructuredContent!.Value;
if (started.IsError == true)
{
    int refusalCode = startedServer.GetProperty("exit_code").GetInt32();
    Console.WriteLine($"start_server refused: exit_code {refusalCode}");
    Console.WriteLine(startedServer.GetProperty("lines")[0].GetString());
    return refusalCode;
}

string serverId = startedServer.GetProperty("server_id").GetString()!;
string topicUrl = startedServer.GetProperty("bound_urls")[0].GetString()! + "orders";

foreach (string order in new[] { "placed", "packed", "shipped" })
{
    await surl.CallToolAsync("publish_message", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["topic"] = "orders",
        ["payload"] = order,
    });
}

Console.Write(await ConsumeAsync());
byte[] sentBytes = await BytesTheBrokerSentAsync();
Console.WriteLine($"codec marks sent: {CodecsFoundIn(sentBytes)}");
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

// curl-mcp's curl tool takes curl's arguments. Its answer is text holding JSON.
async Task<string> ConsumeAsync()
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = new[] { "-sS", topicUrl } });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    return answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
}

// get_exchanges gives each chunk that crossed the connection, in order; bytes that are not text come as base64.
async Task<byte[]> BytesTheBrokerSentAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    return recorded.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Where(chunk => chunk.GetProperty("direction").GetString() == "sent")
        .SelectMany(ChunkBytes)
        .ToArray();
}

static byte[] ChunkBytes(JsonElement chunk)
{
    JsonElement data = chunk.GetProperty("data");
    bool isBase64 = chunk.GetProperty("encoding").GetString() == "base64";
    return isBase64 ? data.GetBytesFromBase64() : Encoding.UTF8.GetBytes(data.GetString()!);
}

string CodecsFoundIn(byte[] bytes)
{
    string[] foundCodecs = codecMarks
        .Where(mark => bytes.AsSpan().IndexOf(mark.Value) >= 0)
        .Select(mark => mark.Key)
        .ToArray();
    return foundCodecs.Length == 0 ? "none" : string.Join(", ", foundCodecs);
}
