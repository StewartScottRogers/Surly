// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent starts a surl-mcp server on a Unix domain socket and fetches through it with curl-mcp's curl tool.
// Run: dotnet run on-a-socket.cs -- <case> <port>
//   fetch          serve on surl.sock, fetch hello.txt through it, read the exchange, stop (the default)
//   transfer       fetch the listen URL with the transfer tool, which has no socket field
//   file-exists    start a server on a path where a file already is
//   outside-root   start a server on a socket path outside SURL_MCP_ROOT
//   unlisted       the same fetch with CURL_MCP_SOCKETS not set
//   other-socket   the socket is listed, the request names a different one
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "fetch";
string port = args.Length > 1 ? args[1] : "8080";
string listenUrl = $"http://localhost:{port}";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", new Dictionary<string, string?> { ["SURL_MCP_ROOT"] = workingFolder });

// Each scenario has its own socket file: a host that ends without stop_server leaves its file behind.
string socketPath = SocketPathFor(scenario);

// curl-mcp refuses any socket not listed in CURL_MCP_SOCKETS, even one inside its root: the operator
// names the sockets, not the agent. The list is PATH-style (';' on Windows), exact names or a trailing *.
var curlEnvironment = new Dictionary<string, string?> { ["CURL_MCP_ROOT"] = workingFolder };
if (scenario != "unlisted")
{
    curlEnvironment["CURL_MCP_SOCKETS"] = socketPath;
}

await using McpClient curl = await StartHostAsync("curl-mcp", curlEnvironment);
CallToolResult result = await StartServerOnSocketAsync(surl, listenUrl, socketPath);
JsonElement started = result.StructuredContent!.Value;

bool wasRefused = result.IsError == true;
if (wasRefused)
{
    PrintRefusal(result, started, scenario, socketPath);
    return ReportToolError(result);
}

Console.WriteLine(started.GetProperty("log_lines")[0].GetString());
string fileUrl = started.GetProperty("bound_urls")[0].GetString()! + "hello.txt";

if (scenario == "transfer")
{
    result = await FetchWithTransferToolAsync(curl, fileUrl);
    return ReportToolError(result);
}

string curlSocketPath = scenario == "other-socket" ? "../surl.sock" : socketPath;
result = await FetchThroughSocketAsync(curl, curlSocketPath, fileUrl);
JsonElement answer = ReadJsonAnswer(result);
JsonElement failure = answer.GetProperty("failure");
bool hasFailed = failure.ValueKind is not JsonValueKind.Null;
if (hasFailed)
{
    Console.WriteLine($"failure: {failure.GetProperty("kind")}");
    Console.WriteLine(failure.GetProperty("text").GetString()!.Replace("\r\n", "\n"));
    return ReportToolError(result);
}

string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
Console.Write(standardOutput.Replace("\r\n", "\n"));
await PrintWhatTheServerSawAsync(surl);
await StopServerAsync(surl, socketPath);
return ReportToolError(result);

static string SocketPathFor(string scenario) => scenario switch
{
    "fetch" => "surl.sock",
    "file-exists" => "taken.sock",
    "outside-root" => "../surl.sock",
    _ => $"{scenario}.sock",
};

static async Task<McpClient> StartHostAsync(string command, Dictionary<string, string?> environment)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = environment,
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

// surl-mcp: one listen URL, and surl's --unix-socket among the arguments. The path is inside the root.
static async Task<CallToolResult> StartServerOnSocketAsync(McpClient surl, string listenUrl, string socketPath)
{
    return await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { listenUrl },
        ["arguments"] = new[] { "--unix-socket", socketPath },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello over a socket\n" },
    });
}

static void PrintRefusal(CallToolResult result, JsonElement started, string scenario, string socketPath)
{
    if (started.TryGetProperty("exit_code", out JsonElement exitCode))
    {
        Console.WriteLine($"exit_code: {exitCode} ({started.GetProperty("exit_code_name")})");
    }

    Console.WriteLine(result.Content.OfType<TextContentBlock>().Single().Text);
    if (scenario == "file-exists")
    {
        string fileContents = File.ReadAllText(socketPath).TrimEnd();
        Console.WriteLine($"{socketPath} still holds: {fileContents}");
    }
}

// transfer describes a request by fields, and none of them is a socket: it connects over TCP.
static async Task<CallToolResult> FetchWithTransferToolAsync(McpClient curl, string fileUrl)
{
    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = fileUrl });
    JsonElement failure = ReadJsonAnswer(result).GetProperty("failure");
    Console.WriteLine($"failure: {failure.GetProperty("kind")} {failure.GetProperty("exitCode")}");
    return result;
}

// curl-mcp's curl tool takes curl's own --unix-socket; the socket must be listed in CURL_MCP_SOCKETS.
static async Task<CallToolResult> FetchThroughSocketAsync(McpClient curl, string socketPath, string fileUrl)
{
    return await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = new[] { "-s", "--unix-socket", socketPath, "-w", "%{http_code}\n", fileUrl },
    });
}

// What the server saw: one exchange, from a client with no address.
static async Task PrintWhatTheServerSawAsync(McpClient surl)
{
    JsonElement recorded = await GetSettledExchangesAsync(surl, EndsWithReply);
    JsonElement exchange = recorded.GetProperty("exchanges")[0];
    Console.WriteLine($"client: {exchange.GetProperty("client")}");

    string requestHead = exchange.GetProperty("chunks")[0].GetProperty("data").GetString()!;
    string hostHeader = requestHead
        .Split("\r\n")
        .First(line => line.StartsWith("Host:"));
    Console.WriteLine(hostHeader);
}

// Stopping the server removes the socket file it made.
static async Task StopServerAsync(McpClient surl, string socketPath)
{
    CallToolResult stopped = await surl.CallToolAsync("stop_server", new Dictionary<string, object?> { ["server_id"] = "s1" });
    JsonElement exitCodeName = stopped.StructuredContent!.Value.GetProperty("exit_code_name");
    Console.WriteLine($"stopped: {exitCodeName}, socket file there: {File.Exists(socketPath)}");
}

// get_exchanges, asked again until the record holds what isReady looks for and two answers 100 ms apart
// agree: the server's record can trail curl by a moment. At most 10 s, then the last answer.
static async Task<JsonElement> GetSettledExchangesAsync(McpClient surl, Func<JsonElement, bool> isReady)
{
    JsonElement previousAnswer = default;
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        var exchangesArguments = new Dictionary<string, object?> { ["server_id"] = "s1", ["after_exchange_id"] = 0 };
        CallToolResult result = await surl.CallToolAsync("get_exchanges", exchangesArguments);
        JsonElement answer = result.StructuredContent!.Value.Clone();

        bool hasPreviousAnswer = previousAnswer.ValueKind is not JsonValueKind.Undefined;
        bool isSettled = hasPreviousAnswer && answer.GetRawText() == previousAnswer.GetRawText();
        if (isReady(answer) && isSettled)
        {
            return answer;
        }

        previousAnswer = answer;
        await Task.Delay(100);
    }

    return previousAnswer;
}

// True once the newest exchange ends with something the server sent, as every finished exchange here does.
static bool EndsWithReply(JsonElement answer)
{
    JsonElement newestExchange = answer.GetProperty("exchanges").EnumerateArray().LastOrDefault();
    if (newestExchange.ValueKind is not JsonValueKind.Object)
    {
        return false;
    }

    JsonElement finalChunk = newestExchange.GetProperty("chunks").EnumerateArray().LastOrDefault();
    if (finalChunk.ValueKind is not JsonValueKind.Object)
    {
        return false;
    }

    return finalChunk.GetProperty("direction").GetString() == "sent";
}

// The exit code says whether the last call was a tool error.
static int ReportToolError(CallToolResult result)
{
    bool isToolError = result.IsError == true;
    Console.WriteLine($"tool error: {(isToolError ? "yes" : "no")}");
    return isToolError ? 1 : 0;
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
