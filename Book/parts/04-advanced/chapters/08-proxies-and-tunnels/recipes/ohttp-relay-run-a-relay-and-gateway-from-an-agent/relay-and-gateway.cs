// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs both halves of Oblivious HTTP as two surl-mcp servers, sends a sealed request
// through them with curl-mcp's curl tool, and asks surl-mcp what each half learned.
// Run: dotnet run relay-and-gateway.cs -- <scenario>
//   fetch          send one request and read the event the gateway kept (the default)
//   who-saw-what   search what the relay received for the file's name
//   new-key        the gateway is stopped and another started; the client keeps its saved key
//   gateway-down   the gateway is stopped and the relay stays
//   no-gateway     a relay path with no gateway address
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

if (scenario == "no-gateway")
{
    CallToolResult refused = await CallStartServerAsync(["--ohttp-relay", "/relay"]);
    JsonElement refusal = refused.StructuredContent!.Value;
    Console.WriteLine($"start_server refused: {refusal.GetProperty("exit_code")} {refusal.GetProperty("exit_code_name")}");
    Console.WriteLine(refusal.GetProperty("lines")[0].GetString());
    return 1;
}

RunningServer gateway = await StartServerAsync(["--ohttp-gateway", "/gateway"]);
await RunCurlAsync(["-sS", "-o", "gateway.keys", $"{gateway.Url}gateway"]);

if (scenario is "new-key" or "gateway-down")
{
    await surl.CallToolAsync("stop_server", new Dictionary<string, object?> { ["server_id"] = gateway.Id });
}

if (scenario == "new-key")
{
    gateway = await StartServerAsync(["--ohttp-gateway", "/gateway"]);
}

RunningServer relay = await StartServerAsync(["--ohttp-relay", $"/relay={gateway.Url}gateway"]);

// surl.test is a name nobody resolves: the gateway answers for it from its own files.
bool hasSucceeded = await RunCurlAsync(
    ["-sS", "--ohttp-relay", $"{relay.Url}relay", "--ohttp-keys", "gateway.keys", "http://surl.test/hello.txt"]);

switch (scenario)
{
    case "fetch":
        await PrintWhatTheGatewayOpenedAsync(gateway);
        break;
    case "who-saw-what":
        await PrintWhatTheRelayReceivedAsync(relay);
        break;
}

return hasSucceeded ? 0 : 1;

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

async Task<CallToolResult> CallStartServerAsync(string[] surlArguments)
{
    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = surlArguments,
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });
}

async Task<RunningServer> StartServerAsync(string[] surlArguments)
{
    CallToolResult started = await CallStartServerAsync(surlArguments);
    JsonElement server = started.StructuredContent!.Value;
    return new RunningServer(server.GetProperty("server_id").GetString()!, server.GetProperty("bound_urls")[0].GetString()!);
}

// Prints curl's output, or its exit code and message, and says whether it succeeded.
async Task<bool> RunCurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    Console.Write(answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString());

    JsonElement failure = answer.RootElement.GetProperty("failure");
    if (failure.ValueKind is JsonValueKind.Null)
    {
        return true;
    }

    Console.WriteLine($"curl exit {failure.GetProperty("exitCode")}");
    Console.WriteLine(answer.RootElement.GetProperty("standardError").GetProperty("content").GetString()!.Trim());
    return false;
}

async Task PrintWhatTheGatewayOpenedAsync(RunningServer gateway)
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = gateway.Id,
        ["kinds"] = new[] { "oblivious_request" },
        ["timeout_ms"] = 10_000,
    });
    JsonElement opened = waited.StructuredContent!.Value.GetProperty("event");
    Console.WriteLine($"the gateway opened: {opened.GetProperty("method")} {opened.GetProperty("inner_scheme")}://{opened.GetProperty("authority")}{opened.GetProperty("path")}, answered {opened.GetProperty("status")}");
}

async Task PrintWhatTheRelayReceivedAsync(RunningServer relay)
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = relay.Id });
    IEnumerable<string> receivedChunks = recorded.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(DecodeChunk);
    string received = string.Concat(receivedChunks);
    Console.WriteLine($"the relay received a sealed request: {received.Contains("message/ohttp-req")}");
    Console.WriteLine($"the relay received the file's name: {received.Contains("hello.txt")}");
}

// surl-mcp gives bytes that are not text, such as a sealed body, in Base64.
static string DecodeChunk(JsonElement chunk)
{
    string data = chunk.GetProperty("data").GetString()!;
    bool isBase64 = chunk.GetProperty("encoding").GetString() == "base64";
    return isBase64 ? Encoding.Latin1.GetString(Convert.FromBase64String(data)) : data;
}

record RunningServer(string Id, string Url);
