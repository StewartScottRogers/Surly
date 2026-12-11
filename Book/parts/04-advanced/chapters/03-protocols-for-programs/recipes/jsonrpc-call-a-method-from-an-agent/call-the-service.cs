// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent calls methods on a JSON-RPC 2.0 service through curl-mcp's curl tool with --jsonrpc,
// and reads each reply line to tell a result from a JSON-RPC error. The service is rpc-server.py
// on the port given; surl-mcp's start_server shows that surl has no JSON-RPC server.
// Run: dotnet run call-the-service.cs -- <case> <port of rpc-server.py>
//   call-a-method       call subtract with two params and read the result (the solution)
//   what-is-sent        send the call to /echo, which answers with the request it was sent
//   batch               send four calls, one a notification and one an unknown method
//   invalid-params      call subtract with one param, which the service answers with an error
//   only-notifications  send a batch of notifications alone
//   bad-params          give params that are not valid JSON
//   surl                send the call to a server surl-mcp started
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];
int servicePort = int.Parse(args[1]);
string serviceUrl = $"http://127.0.0.1:{servicePort}/rpc";
string echoUrl = $"http://127.0.0.1:{servicePort}/echo";

// curl-mcp may read and write only inside this folder, which CURL_MCP_ROOT names.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// Each element of args reaches curl as it is, with no shell between, so the JSON needs no quoting.
const string BatchOfCalls = """sum [1,2,4]; !log ["hello"]; subtract [42,23]; nope""";

switch (scenario)
{
    case "call-a-method":
        await CallAndReadRepliesAsync(curl, ["-s", "--jsonrpc", "subtract [42,23]", serviceUrl]);
        break;
    case "what-is-sent":
        PrintAnswer(await RunCurlAsync(curl, ["-s", "--jsonrpc", "subtract [42,23]", echoUrl]));
        break;
    case "batch":
        await CallAndReadRepliesAsync(curl, ["-s", "--jsonrpc", BatchOfCalls, serviceUrl]);
        break;
    case "invalid-params":
        await CallAndReadRepliesAsync(curl, ["-s", "--jsonrpc", "subtract [42]", serviceUrl]);
        break;
    case "only-notifications":
        await CallAndReadRepliesAsync(curl, ["-s", "--jsonrpc", """!log ["a"]; !log ["b"]""", serviceUrl]);
        break;
    case "bad-params":
        PrintAnswer(await RunCurlAsync(curl, ["-sS", "--jsonrpc", "subtract [42,", echoUrl]));
        break;
    case "surl":
        await CallSurlAsync(curl, workingFolder);
        break;
    default:
        Console.WriteLine($"unknown case {scenario}");
        return 2;
}

return 0;

// A JSON-RPC error comes back with status 200 and exit code 0, like a result, so the agent reads
// each reply line itself: a Response object holds either result or error, never both.
static async Task CallAndReadRepliesAsync(McpClient curl, List<string> commandLine)
{
    CurlAnswer answer = await RunCurlAsync(curl, commandLine);
    PrintAnswer(answer);

    List<string> replyLines = answer.StandardOutput
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .ToList();
    if (replyLines.Count == 0)
    {
        Console.WriteLine("replies: none");
        return;
    }

    foreach (string replyLine in replyLines)
    {
        Console.WriteLine(DescribeReply(replyLine));
    }
}

static string DescribeReply(string replyLine)
{
    using JsonDocument reply = JsonDocument.Parse(replyLine);
    JsonElement root = reply.RootElement;
    string callId = root.GetProperty("id").ToString();

    bool isError = root.TryGetProperty("error", out JsonElement error);
    if (isError)
    {
        int code = error.GetProperty("code").GetInt32();
        string message = error.GetProperty("message").GetString()!;
        return $"id {callId}: JSON-RPC error {code} {message}";
    }

    return $"id {callId}: result {root.GetProperty("result").GetRawText()}";
}

// surl answers the POST itself, as a write it refuses; get_exchanges shows what reached it.
static async Task CallSurlAsync(McpClient curl, string workingFolder)
{
    await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    });
    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string surlUrl = server.GetProperty("bound_urls")[0].GetString()! + "rpc";

    CurlAnswer answer = await RunCurlAsync(curl,
        ["-sS", "-f", "--jsonrpc", "subtract [42,23]", "-o", "refused.txt", surlUrl]);
    PrintAnswer(answer);

    string requestLine = await ReadFirstRequestLineAsync(surl, serverId);
    Console.WriteLine($"surl received: {requestLine}");
}

static void PrintAnswer(CurlAnswer answer)
{
    if (answer.ExitCode is null)
    {
        Console.WriteLine($"curl not run, tool error {YesOrNo(answer.IsError)}, failure {answer.FailureKind}");
        Console.WriteLine(answer.FailureText);
        return;
    }

    Console.WriteLine($"exitCode {answer.ExitCode}, tool error {YesOrNo(answer.IsError)}");
    foreach (string outputLine in SplitLines(answer.StandardOutput).DefaultIfEmpty(""))
    {
        Console.WriteLine($"standardOutput: {outputLine}");
    }

    foreach (string errorLine in SplitLines(answer.StandardError))
    {
        Console.WriteLine($"standardError: {errorLine}");
    }
}

static string[] SplitLines(string text) => text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);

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

// curl-mcp's curl tool takes curl's own command line and answers exitCode, standardOutput and
// standardError; a nonzero exit code is a tool error. A call refused before curl runs answers
// no exit code, only failure, with its kind and text.
static async Task<CurlAnswer> RunCurlAsync(McpClient curl, List<string> commandLine)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    JsonElement root = answer.RootElement;
    JsonElement exitCode = root.GetProperty("exitCode");
    bool hasFailure = root.TryGetProperty("failure", out JsonElement failure) && failure.ValueKind == JsonValueKind.Object;
    return new CurlAnswer(
        exitCode.ValueKind == JsonValueKind.Number ? exitCode.GetInt32() : null,
        ReadStreamText(root, "standardOutput"),
        ReadStreamText(root, "standardError"),
        result.IsError is true,
        hasFailure ? failure.GetProperty("kind").GetString() : null,
        hasFailure ? failure.GetProperty("text").GetString() : null);
}

static string ReadStreamText(JsonElement root, string streamName) =>
    root.TryGetProperty(streamName, out JsonElement stream) && stream.ValueKind == JsonValueKind.Object
        ? stream.GetProperty("content").GetString() ?? ""
        : "";

// The request line of the first exchange the server recorded: get_exchanges, asked again until
// it holds one, since the server's record can trail curl by a moment. At most 10 s.
static async Task<string> ReadFirstRequestLineAsync(McpClient surl, string serverId)
{
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
        JsonElement exchanges = result.StructuredContent!.Value.GetProperty("exchanges");
        if (exchanges.GetArrayLength() > 0)
        {
            string received = exchanges[0].GetProperty("chunks")[0].GetProperty("data").GetString()!;
            return received.Split("\r\n")[0];
        }

        await Task.Delay(100);
    }

    return "(nothing)";
}

static string YesOrNo(bool isTrue) => isTrue ? "yes" : "no";

record CurlAnswer(int? ExitCode, string StandardOutput, string StandardError, bool IsError, string? FailureKind, string? FailureText);
