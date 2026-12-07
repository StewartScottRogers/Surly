// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent uploads a file with curl-mcp's curl tool and -v to a surl-mcp server that refuses
// uploads, then lays curl's side beside the server's: get_exchanges and the login_judged events.
// Run: dotnet run both-sides.cs -- <case>
//   refused          log in with Digest; the server was not started with --allow-uploads (the default)
//   wrong-password   the same upload with the wrong password
//   no-login         the same upload with no login
//   allowed          log in with Digest; the server was started with --allow-uploads
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "refused";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

bool shouldAllowUploads = scenario == "allowed";
(string serverId, string serverUrl) = await StartServerWithOneAccountAsync(surl, shouldAllowUploads);

string[] curlArguments = BuildUploadArguments(scenario, serverUrl + "notes.txt");
CallToolResult uploaded = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
JsonElement answer = JsonDocument.Parse(ReadAnswerText(uploaded)).RootElement;
string? httpCode = answer.GetProperty("standardOutput").GetProperty("content").GetString();
Console.WriteLine($"http_code: {httpCode}");

string verboseOutput = answer.GetProperty("standardError").GetProperty("content").GetString()!;
PrintCurlSide(verboseOutput);

await WaitForEveryExchangeToEndAsync(surl, serverId);
await PrintServerSideAsync(surl, serverId);
await PrintLoginVerdictsAsync(surl, serverId);

// The exit code says whether the curl call was a tool error.
bool wasToolError = uploaded.IsError is true;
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

// surl-mcp: one account; uploads only when the case asks for them.
static async Task<(string ServerId, string ServerUrl)> StartServerWithOneAccountAsync(McpClient surl, bool shouldAllowUploads)
{
    var serverArguments = new List<string> { "--user", "alice:s3cret" };
    if (shouldAllowUploads)
    {
        serverArguments.Add("--allow-uploads");
    }

    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = serverArguments.ToArray(),
    });
    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;
    return (serverId, serverUrl);
}

// curl-mcp: the upload, with -v writing curl's side of the conversation to standard error.
// -o keeps the server's short text body (such as "405 Method Not Allowed") out of standard output.
static string[] BuildUploadArguments(string scenario, string uploadUrl)
{
    var curlArguments = new List<string> { "-s", "-v", "-T", "notes.txt", "-o", "reply.txt", "-w", "%{http_code}" };
    bool shouldLogIn = scenario != "no-login";
    if (shouldLogIn)
    {
        string credentials = scenario == "wrong-password" ? "alice:wrong" : "alice:s3cret";
        curlArguments.AddRange(["--digest", "-u", credentials]);
    }

    curlArguments.Add(uploadUrl);
    return curlArguments.ToArray();
}

// curl's side: request lines it sent (>), status lines and Allow it received (<). Lines may end in CR.
static void PrintCurlSide(string verboseOutput)
{
    IEnumerable<string> tellingLines = verboseOutput
        .Split('\n')
        .Select(verboseLine => verboseLine.TrimEnd('\r'))
        .Where(IsTellingVerboseLine);
    foreach (string verboseLine in tellingLines)
    {
        string direction = verboseLine.StartsWith('>') ? "sent" : "got";
        Console.WriteLine($"curl {direction}: {verboseLine}");
    }
}

static bool IsTellingVerboseLine(string verboseLine) =>
    verboseLine.StartsWith("> PUT ")
    || verboseLine.StartsWith("< HTTP/")
    || verboseLine.StartsWith("< Allow: ");

// The server's side: get_exchanges holds the bytes as they crossed; print each head's first line
// and the headers that explain the outcome.
static async Task PrintServerSideAsync(McpClient surl, string serverId)
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    IEnumerable<JsonElement> chunks = recorded.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .SelectMany(exchange => exchange.GetProperty("chunks").EnumerateArray());
    foreach (JsonElement chunk in chunks)
    {
        PrintChunkIfHead(chunk);
    }
}

static void PrintChunkIfHead(JsonElement chunk)
{
    bool wasReceived = chunk.GetProperty("direction").GetString() == "received";
    string[] chunkLines = chunk.GetProperty("data").GetString()!.Split("\r\n");
    string headStart = wasReceived ? "PUT " : "HTTP/";
    bool isHead = chunkLines[0].StartsWith(headStart);
    if (!isHead)
    {
        return;
    }

    IEnumerable<string> summary = TellingHeaders(chunkLines).Prepend(chunkLines[0]);
    string side = wasReceived ? "received" : "sent";
    Console.WriteLine($"server {side}: {string.Join(" | ", summary)}");
}

// The login the client sent, cut at its first comma, and the methods the server allows.
static IEnumerable<string> TellingHeaders(string[] chunkLines) =>
    chunkLines
        .Where(headLine => headLine.StartsWith("Authorization: ") || headLine.StartsWith("Allow: "))
        .Select(headLine => headLine.StartsWith("Authorization: ") ? headLine.Split(',')[0] : headLine);

// Why: get_events says whether a login was judged, for whom, and the verdict.
static async Task PrintLoginVerdictsAsync(McpClient surl, string serverId)
{
    CallToolResult judged = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "login_judged" },
    });
    JsonElement loginEvents = judged.StructuredContent!.Value.GetProperty("events");
    Console.WriteLine($"login_judged events: {loginEvents.GetArrayLength()}");
    foreach (JsonElement loginEvent in loginEvents.EnumerateArray())
    {
        JsonElement account = loginEvent.GetProperty("account");
        JsonElement mechanism = loginEvent.GetProperty("mechanism");
        bool isAccepted = loginEvent.GetProperty("is_accepted").GetBoolean();
        string verdict = isAccepted ? "accepted" : "refused";
        Console.WriteLine($"  {account} {mechanism}: {verdict}");
    }
}

// The server records an exchange a moment after curl has its answer, so wait (at most 10 s) until
// every exchange it started has ended before reading the record.
static async Task WaitForEveryExchangeToEndAsync(McpClient surl, string serverId)
{
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        List<string?> eventKinds = await ReadExchangeEventKindsAsync(surl, serverId);
        int endedCount = eventKinds.Count(kind => kind == "exchange_ended");
        int startedCount = eventKinds.Count(kind => kind == "exchange_started");
        if (endedCount >= startedCount)
        {
            return;
        }

        await Task.Delay(100);
    }
}

static async Task<List<string?>> ReadExchangeEventKindsAsync(McpClient surl, string serverId)
{
    CallToolResult exchangeEvents = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_started", "exchange_ended" },
        ["max_events"] = 500,
    });
    return exchangeEvents.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .Select(exchangeEvent => exchangeEvent.GetProperty("kind").GetString())
        .ToList();
}

static string ReadAnswerText(CallToolResult result) =>
    result.Content.OfType<TextContentBlock>().Single().Text;
