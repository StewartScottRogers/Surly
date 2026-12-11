// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent calls a Connect service through curl-mcp's curl tool with --connect-rpc, and reads the
// replies one line at a time. The service is connect-server.py on the port given; surl-mcp's
// start_server shows that surl has no Connect server.
// Run: dotnet run call-the-service.cs -- <case> <port of connect-server.py>
//   call-the-service    call Greet, unary, then GreetMany, server-streaming (the solution)
//   what-is-sent        send two messages from names.json to /echo/Stream, which answers what it got
//   unary-error         call Greet with no name, which the service answers with a Connect error
//   stream-error        call GreetMany with no name, whose end-of-stream message carries the error
//   stream-without-end  read a stream that stops without its end-of-stream message
//   surl                send the call to a server surl-mcp started
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];
int servicePort = int.Parse(args[1]);
string serviceUrl = $"http://127.0.0.1:{servicePort}";
string greetUrl = serviceUrl + "/greet.v1.GreetService/Greet";
string greetManyUrl = serviceUrl + "/greet.v1.GreetService/GreetMany";

// curl-mcp may read and write only inside this folder, which CURL_MCP_ROOT names.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// Each element of args reaches curl as it is, with no shell between, so the JSON needs no quoting.
switch (scenario)
{
    case "call-the-service":
        await CallAndReadRepliesAsync(curl, ["-s", "--connect-rpc", "unary", "-d", """{"name":"Ada"}""", greetUrl]);
        await CallAndReadRepliesAsync(curl, ["-s", "--connect-rpc", "stream", "-d", """{"name":"Ada","count":3}""", greetManyUrl]);
        break;
    case "what-is-sent":
        PrintAnswer(await RunCurlAsync(curl, ["-s", "--connect-rpc", "stream", "-d", "@names.json", serviceUrl + "/echo/Stream"]));
        break;
    case "unary-error":
        await CallAndReadRepliesAsync(curl, ["-s", "--connect-rpc", "unary", "-d", "{}", greetUrl]);
        break;
    case "stream-error":
        await CallAndReadRepliesAsync(curl, ["-sS", "--connect-rpc", "stream", "-d", """{"count":2}""", greetManyUrl]);
        break;
    case "stream-without-end":
        PrintAnswer(await RunCurlAsync(curl, ["-sS", "--connect-rpc", "stream", serviceUrl + "/broken/Stream"]));
        break;
    case "surl":
        await CallSurlAsync(curl, workingFolder);
        break;
    default:
        Console.WriteLine($"unknown case {scenario}");
        return 2;
}

return 0;

// curl writes each reply message on a line of its own, so the agent reads standardOutput a line at a
// time. A Connect error in a unary reply is a message like any other; the agent looks for its code.
static async Task CallAndReadRepliesAsync(McpClient curl, List<string> commandLine)
{
    CurlAnswer answer = await RunCurlAsync(curl, commandLine);
    PrintAnswer(answer);

    foreach (string replyLine in SplitLines(answer.StandardOutput))
    {
        Console.WriteLine(DescribeReply(replyLine));
    }
}

static string DescribeReply(string replyLine)
{
    using JsonDocument reply = JsonDocument.Parse(replyLine);
    JsonElement root = reply.RootElement;

    bool isConnectError = root.TryGetProperty("code", out JsonElement code);
    if (isConnectError)
    {
        string message = root.GetProperty("message").GetString()!;
        return $"Connect error {code.GetString()}: {message}";
    }

    return $"greeting: {root.GetProperty("greeting").GetString()}";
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
    string surlUrl = server.GetProperty("bound_urls")[0].GetString()! + "greet.v1.GreetService/Greet";

    CurlAnswer answer = await RunCurlAsync(curl,
        ["-sS", "-f", "--connect-rpc", "unary", "-d", """{"name":"Ada"}""", "-o", "refused.txt", surlUrl]);
    PrintAnswer(answer);

    string requestLine = await ReadFirstRequestLineAsync(surl, serverId);
    Console.WriteLine($"surl received: {requestLine}");
}

static void PrintAnswer(CurlAnswer answer)
{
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
// standardError; a nonzero exit code makes the call a tool error.
static async Task<CurlAnswer> RunCurlAsync(McpClient curl, List<string> commandLine)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    JsonElement root = answer.RootElement;
    return new CurlAnswer(
        root.GetProperty("exitCode").GetInt32(),
        ReadStreamText(root, "standardOutput"),
        ReadStreamText(root, "standardError"),
        result.IsError is true);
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

record CurlAnswer(int ExitCode, string StandardOutput, string StandardError, bool IsError);
