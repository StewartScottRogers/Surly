// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent calls a gRPC method with a .proto file and by reflection: surl-mcp starts the server and reports
// what it saw, curl-mcp makes the calls. Run: dotnet run call-with-proto.cs -- <case>
//   solution        a call with echo.proto
//   reflection      the same call with no file
//   streaming       a server-streaming method with the file
//   names           renamed.proto, whose field names differ from the server's
//   method          a method the file does not declare
//   file-problems   a file that is missing and one that is not a proto file
//   wrong-service   a file that names a service the server does not serve
//   bytes           what the server sent for the call with the file and for the call by reflection
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. The .proto files
// the recipe lists as fixtures are in it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// A gRPC server on a free port. It serves surl.test.Echo and reflection, and takes anonymous callers.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "grpc://127.0.0.1:0" },
    ["arguments"] = new[] { "--allow-anonymous" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string echoMethodUrl = serverUrl + "surl.test.Echo/Echo";
string helloRequest = """{"message":"hello"}""";

switch (scenario)
{
    case "solution":
        await CallWithCurlAsync("--grpc-proto", "echo.proto", "-d", helloRequest, echoMethodUrl);
        break;
    case "reflection":
        await CallWithCurlAsync("-d", helloRequest, echoMethodUrl);
        break;
    case "streaming":
        await CallWithCurlAsync("--grpc-proto", "echo.proto", "-d", """{"message":"hi","count":2}""", serverUrl + "surl.test.Echo/Expand");
        break;
    case "names":
        await CallWithCurlAsync("--grpc-proto", "renamed.proto", "-d", """{"text":"hello"}""", echoMethodUrl);
        await CallWithCurlAsync("--grpc-proto", "renamed.proto", "-d", helloRequest, echoMethodUrl);
        await CallWithCurlAsync("-d", """{"text":"hello"}""", echoMethodUrl);
        break;
    case "method":
        await CallWithCurlAsync("--grpc-proto", "renamed.proto", "-d", "{}", serverUrl + "surl.test.Echo/Chat");
        break;
    case "file-problems":
        await CallWithCurlAsync("--grpc-proto", "missing.proto", "-d", "{}", echoMethodUrl);
        await CallWithCurlAsync("--grpc-proto", "bad.proto", "-d", "{}", echoMethodUrl);
        break;
    case "wrong-service":
        await CallWithCurlAsync("--grpc-proto", "other.proto", "-d", """{"text":"x"}""", serverUrl + "shop.Echo/Echo");
        break;
    case "bytes":
        await CallWithCurlAsync("--grpc-proto", "echo.proto", "-d", helloRequest, echoMethodUrl);
        await CallWithCurlAsync("-d", helloRequest, echoMethodUrl);
        await CompareTheBytesSentAsync();
        break;
    default:
        Console.Error.WriteLine($"unknown case {scenario}");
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

// The curl tool runs curl's own arguments, as the console would. -sS keeps the progress meter out and the
// error message in. The reply is JSON, printed on one line; an error is curl's first line on standard error.
async Task CallWithCurlAsync(params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments.Prepend("-sS").ToArray(),
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    JsonElement curlAnswer = answer.RootElement;
    int exitCode = curlAnswer.GetProperty("exitCode").GetInt32();
    string output = curlAnswer.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
    string outputOnOneLine = Regex.Replace(output, @"\s+", " ");
    string errorText = curlAnswer.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    string toolError = result.IsError == true ? "yes" : "no";
    string shown = exitCode == 0 ? outputOnOneLine : errorText;
    Console.WriteLine($"curl exit {exitCode}, tool error {toolError}: {shown}");
}

// get_events lists what the server saw as events; each exchange ends with the bytes it sent. A call
// by reflection makes the server send the service's descriptor too, so it sends more.
async Task CompareTheBytesSentAsync()
{
    long[] bytesSentPerExchange = await WaitForTwoEndedExchangesAsync();
    if (bytesSentPerExchange.Length < 2)
    {
        Console.WriteLine($"exchanges: {bytesSentPerExchange.Length} after 10 s, expected 2");
        return;
    }

    bool didReflectionSendMore = bytesSentPerExchange[1] > bytesSentPerExchange[0];
    Console.WriteLine($"exchanges: {bytesSentPerExchange.Length}; the call by reflection made the server send more than the call with the file: {didReflectionSendMore}");
}

// The second exchange can end a moment after curl returns, so ask again until both have, for up to 10 s.
async Task<long[]> WaitForTwoEndedExchangesAsync()
{
    long[] bytesSentPerExchange = [];
    Stopwatch waited = Stopwatch.StartNew();
    while (bytesSentPerExchange.Length < 2 && waited.Elapsed.TotalSeconds < 10)
    {
        bytesSentPerExchange = await BytesSentByEachEndedExchangeAsync();
        await Task.Delay(100);
    }

    return bytesSentPerExchange;
}

async Task<long[]> BytesSentByEachEndedExchangeAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
    });
    return result.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .Where(serverEvent => serverEvent.GetProperty("kind").GetString() == "exchange_ended")
        .Select(serverEvent => serverEvent.GetProperty("sent_byte_count").GetInt64())
        .ToArray();
}
