// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent's side of the conversation, as a C# file-based app: `dotnet run program.cs -- SCENARIO`.
// It starts surl-mcp and curl-mcp from PATH over standard input and output with the official
// MCP SDK, calls their tools as an agent would, and prints what the recipe's claims check.
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The scenario picks the curl options and how many files to fetch.
(string[] parallelOptions, int fileCount) = args[0] switch
{
    "capped" => (new[] { "--parallel", "--parallel-max", "4" }, 12),
    "uncapped" => (new[] { "--parallel" }, 12),
    "serial" => (Array.Empty<string>(), 3),
    "cap-of-one" => (new[] { "--parallel", "--parallel-max", "1" }, 3),
    _ => throw new ArgumentException(args[0]),
};

(string serverId, string serverUrl) = await StartSlowServerAsync(surl);

// curl-mcp: the curl tool takes the command line's arguments: a glob URL, -o with #1 and --create-dirs.
if (Directory.Exists("got"))
{
    Directory.Delete("got", true);
}

var curlArguments = new List<string>(parallelOptions) { "-s", "--create-dirs", "-o", "got/f#1.txt", $"{serverUrl}f[1-{fileCount}].txt" };
CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });

// What landed in the root: every file must hold the text the server holds under that name.
int fetchedCount = Enumerable.Range(1, fileCount).Count(HoldsTheServersText);

int peakConnections = await MeasurePeakConnectionsAsync(surl, serverId);

using JsonDocument answer = JsonDocument.Parse(ran.Content.OfType<TextContentBlock>().Single().Text);
Console.WriteLine($"curl exit {answer.RootElement.GetProperty("exitCode").GetInt32()}");
Console.WriteLine($"{fetchedCount} of {fileCount} fetched");
Console.WriteLine($"connections {peakConnections}");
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

// surl-mcp: twelve small files in memory, every answer held 1 s by a fault rule, so transfers that
// run together overlap and the server's events can see them.
static async Task<(string ServerId, string ServerUrl)> StartSlowServerAsync(McpClient surl)
{
    Dictionary<string, string> textByName = Enumerable.Range(1, 12)
        .ToDictionary(number => $"f{number}.txt", number => $"file {number}\n");
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = new[] { "--fault", "delay;stage=command;ms=1000" },
        ["files"] = textByName,
    });

    JsonElement server = started.StructuredContent!.Value;
    string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;
    string serverId = server.GetProperty("server_id").GetString()!;
    return (serverId, serverUrl);
}

static bool HoldsTheServersText(int number)
{
    string path = $"got/f{number}.txt";
    return File.Exists(path) && File.ReadAllText(path) == $"file {number}\n";
}

// surl-mcp: the server's events. An exchange is a connection: count up at a start, down at an end.
// curl has exited, but the server sees the connections close a moment later, so ask again (at most 10 s).
static async Task<int> MeasurePeakConnectionsAsync(McpClient surl, string serverId)
{
    int peakConnections = 0;
    for (int attempt = 0; attempt < 100; attempt++)
    {
        List<JsonElement> exchangeEvents = await GetExchangeEventsAsync(surl, serverId);
        (int openConnections, peakConnections) = CountConnections(exchangeEvents);

        bool haveAllClosed = openConnections == 0 && exchangeEvents.Count > 0;
        if (haveAllClosed)
        {
            break;
        }

        await Task.Delay(100);
    }

    return peakConnections;
}

static async Task<List<JsonElement>> GetExchangeEventsAsync(McpClient surl, string serverId)
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_started", "exchange_ended" },
        ["max_events"] = 500,
    });
    return events.StructuredContent!.Value.GetProperty("events").EnumerateArray().ToList();
}

static (int Open, int Peak) CountConnections(List<JsonElement> exchangeEvents)
{
    int openConnections = 0;
    int peakConnections = 0;
    foreach (JsonElement exchangeEvent in exchangeEvents)
    {
        bool isStart = exchangeEvent.GetProperty("kind").GetString() == "exchange_started";
        openConnections += isStart ? 1 : -1;
        peakConnections = Math.Max(peakConnections, openConnections);
    }

    return (openConnections, peakConnections);
}
