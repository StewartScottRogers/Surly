// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent holds a TELNET session with surl-mcp and curl-mcp, over the official MCP SDK.
// Run: dotnet run telnet-session.cs -- <case>
//   session    send hello, world and quit on stdin, and print the echo (the default)
//   upper      end the session with QUIT in capitals
//   no-quit    send one line and no quit, with a time limit
//   too-long   a server started with --max-line 10, and a line past it
//   terminal   set the terminal type and read what the server was told from get_exchanges
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "session";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

JsonElement startedServer = await StartTelnetServerAsync(surl, shouldLimitLineLength: scenario == "too-long");
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// curl-mcp's curl tool takes a command line and the text curl reads as standard input.
var curlInput = new Dictionary<string, object?>
{
    ["args"] = BuildCurlArguments(scenario, serverUrl),
    ["stdin"] = ChooseSessionText(scenario),
};
CallToolResult result = await curl.CallToolAsync("curl", curlInput);
JsonElement answer = ReadJsonAnswer(result);
PrintCurlAnswer(answer);

if (scenario == "terminal")
{
    string receivedText = await ReadEverythingReceivedAsync(surl, serverId);
    Console.WriteLine($"the server was told vt100: {receivedText.Contains("vt100")}");
    Console.WriteLine($"the server read all three lines: {receivedText.Contains("hello\nworld\nquit\n")}");
}

// The exit code says whether the curl call was a tool error.
bool wasToolError = result.IsError == true;
Console.WriteLine($"tool error: {(wasToolError ? "yes" : "no")}");
return wasToolError ? 1 : 0;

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

// surl-mcp: a TELNET server on a free port. --max-line is a surl option, passed in arguments.
static async Task<JsonElement> StartTelnetServerAsync(McpClient surl, bool shouldLimitLineLength)
{
    var startInput = new Dictionary<string, object?> { ["listen_urls"] = new[] { "telnet://127.0.0.1:0" } };
    if (shouldLimitLineLength)
    {
        startInput["arguments"] = new[] { "--max-line", "10" };
    }

    CallToolResult started = await surl.CallToolAsync("start_server", startInput);
    return started.StructuredContent!.Value;
}

static string ChooseSessionText(string scenario) => scenario switch
{
    "upper" => "one\nQUIT\nnever read\n",
    "no-quit" => "hello\n",
    "too-long" => "short\nthis line is far too long\nnever read\nquit\n",
    _ => "hello\nworld\nquit\n",
};

static List<string> BuildCurlArguments(string scenario, string serverUrl)
{
    var curlArguments = new List<string> { "-s" };
    if (scenario == "no-quit")
    {
        curlArguments.AddRange(["-m", "2"]);
    }

    if (scenario == "terminal")
    {
        curlArguments.AddRange(["-t", "TTYPE=vt100"]);
    }

    curlArguments.Add(serverUrl);
    return curlArguments;
}

static void PrintCurlAnswer(JsonElement answer)
{
    Console.WriteLine($"exitCode: {answer.GetProperty("exitCode")}");
    string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    Console.Write(standardOutput.Replace("\r\n", "\n"));

    JsonElement failure = answer.GetProperty("failure");
    if (failure.ValueKind is not JsonValueKind.Null)
    {
        Console.WriteLine($"failure: {failure.GetProperty("kind")}");
    }
}

// What the client told the server is in the bytes it sent, which surl-mcp keeps: negotiation
// as base64, the lines as text, and the two can share a chunk.
static async Task<string> ReadEverythingReceivedAsync(McpClient surl, string serverId)
{
    JsonElement recorded = await ReadSettledRecordAsync(surl, serverId);
    IEnumerable<string?> receivedPieces = recorded
        .GetProperty("exchanges")
        .EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray())
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received")
        .Select(DecodeChunkData);
    return string.Concat(receivedPieces);
}

static string? DecodeChunkData(JsonElement chunk)
{
    string? data = chunk.GetProperty("data").GetString();
    bool isBase64 = chunk.GetProperty("encoding").GetString() == "base64";
    if (!isBase64)
    {
        return data;
    }

    byte[] bytes = Convert.FromBase64String(data!);
    return Encoding.Latin1.GetString(bytes);
}

// get_exchanges, asked again until the record holds an exchange and two answers 100 ms apart
// agree: the server's record can trail curl by a moment. At most 10 s, then the last answer.
static async Task<JsonElement> ReadSettledRecordAsync(McpClient surl, string serverId)
{
    JsonElement previousAnswer = default;
    var waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["after_exchange_id"] = 0,
        });
        JsonElement answer = result.StructuredContent!.Value.Clone();
        bool hasAnyExchange = answer.GetProperty("exchanges").GetArrayLength() > 0;
        bool hasPreviousAnswer = previousAnswer.ValueKind is not JsonValueKind.Undefined;
        bool isSettled = hasPreviousAnswer && answer.GetRawText() == previousAnswer.GetRawText();
        if (hasAnyExchange && isSettled)
        {
            return answer;
        }

        previousAnswer = answer;
        await Task.Delay(100);
    }

    return previousAnswer;
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}
