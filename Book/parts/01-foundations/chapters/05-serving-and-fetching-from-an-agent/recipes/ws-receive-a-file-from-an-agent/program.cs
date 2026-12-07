// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent receives a file over WebSocket with curl-mcp's curl tool and compares it with what
// surl-mcp's read_file says the server holds.
// Run: dotnet run program.cs -- <case>
//   text      hello.txt, text (the default)
//   binary    logo.bin, six bytes that are not text
//   frame     hello.txt, then the first frame the server sent, from get_exchanges
//   missing   a path the server does not have
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "text";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: a WebSocket server on a free port, a text file and a binary one in memory.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ws://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    ["files_base64"] = new Dictionary<string, string> { ["logo.bin"] = "AAEC/f7/" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string filePath = scenario switch
{
    "binary" => "/logo.bin",
    "missing" => "/missing.txt",
    _ => "/hello.txt",
};

// curl-mcp: curl ws://... writes the message it receives to standard output. It answers in text, as JSON.
var curlArguments = new Dictionary<string, object?> { ["args"] = new[] { "-s", serverUrl + filePath.TrimStart('/') } };
CallToolResult received = await curl.CallToolAsync("curl", curlArguments);
JsonElement answer = ReadJsonAnswer(received);
JsonElement standardOutput = answer.GetProperty("standardOutput");
bool isOutputBase64 = standardOutput.GetProperty("isBase64").GetBoolean();
string receivedMessage = standardOutput.GetProperty("content").GetString()!;
string toolError = received.IsError == true ? "yes" : "no";
string isBase64Text = isOutputBase64 ? "true" : "false";
Console.WriteLine($"curl: exitCode {answer.GetProperty("exitCode")}, tool error {toolError}, {standardOutput.GetProperty("totalBytes")} bytes, isBase64 {isBase64Text}");

// surl-mcp: the file as the server holds it, read from its store rather than over the network.
var readArguments = new Dictionary<string, object?> { ["server_id"] = serverId, ["path"] = filePath };
CallToolResult read = await surl.CallToolAsync("read_file", readArguments);
if (read.IsError == true)
{
    Console.WriteLine($"read_file: {read.Content.OfType<TextContentBlock>().Single().Text}");
    return 1;
}

// read_file answers text for valid UTF-8 and base64 otherwise; compare like with like.
JsonElement heldFile = read.StructuredContent!.Value;
bool isFileText = heldFile.TryGetProperty("text", out JsonElement heldText);
string heldContent = isFileText ? heldText.GetString()! : heldFile.GetProperty("base64").GetString()!;
string heldEncoding = isFileText ? "text" : "base64";
Console.WriteLine($"read_file: {heldFile.GetProperty("byte_count")} bytes, as {heldEncoding}");

bool areBothInTheSameEncoding = isOutputBase64 != isFileText;
bool areTheSameBytes = receivedMessage == heldContent && areBothInTheSameEncoding;
Console.WriteLine(areTheSameBytes ? "the same bytes" : "different bytes");

if (scenario == "frame")
{
    await ShowFirstFrameAsync(surl, serverId);
}

return 0;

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

// The exchange as the server saw it: the request head, the 101 head, then WebSocket frames in base64.
static async Task ShowFirstFrameAsync(McpClient surl, string serverId)
{
    JsonElement record = await ReadSettledExchangesAsync(surl, serverId, HasAnyExchange);
    JsonElement chunks = record.GetProperty("exchanges")[0].GetProperty("chunks");
    JsonElement firstFrameChunk = chunks
        .EnumerateArray()
        .First(chunk => chunk.GetProperty("encoding").GetString() == "base64");
    byte[] frame = Convert.FromBase64String(firstFrameChunk.GetProperty("data").GetString()!);
    Console.WriteLine($"first frame: 0x{frame[0]:x2} 0x{frame[1]:x2}, then {frame.Length - 2} bytes");
}

static bool HasAnyExchange(JsonElement record)
{
    return record.GetProperty("exchanges").GetArrayLength() > 0;
}

// get_exchanges, asked again until the record holds what isReady looks for and two answers 100 ms apart
// agree: the server's record can trail curl by a moment. At most 10 s, then the last answer.
static async Task<JsonElement> ReadSettledExchangesAsync(McpClient surl, string serverId, Func<JsonElement, bool> isReady)
{
    var exchangeArguments = new Dictionary<string, object?> { ["server_id"] = serverId, ["after_exchange_id"] = 0 };
    JsonElement lastRecord = default;
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        CallToolResult result = await surl.CallToolAsync("get_exchanges", exchangeArguments);
        JsonElement record = result.StructuredContent!.Value.Clone();
        bool hasLastRecord = lastRecord.ValueKind != JsonValueKind.Undefined;
        if (isReady(record) && hasLastRecord && record.GetRawText() == lastRecord.GetRawText())
        {
            return record;
        }

        lastRecord = record;
        await Task.Delay(100);
    }

    return lastRecord;
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
