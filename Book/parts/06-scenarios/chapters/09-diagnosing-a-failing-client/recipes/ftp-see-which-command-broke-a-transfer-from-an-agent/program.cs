// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An FTP job that fails now and then runs through curl-mcp's curl tool against a surl-mcp server whose fault rules
// answer its first upload 451 and drop its first download. The agent reads the server's record and reports, for each
// session that ended on a failure, the job's last command and the reply that ended it. Run: dotnet run program.cs -- <case>
//   runs      what each of three runs of the job got back
//   failed    the failed sessions, from get_exchanges, with the fault rule get_events names for each
//   passing   how many sessions sent STOR nightly.csv
//   real      a server with no fault rule and no --allow-uploads: one run, then the failed sessions
//   locked    a server with no anonymous login: one run
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];
bool isServerFaulty = scenario is "runs" or "failed" or "passing";
bool shouldPrintRuns = scenario is "runs" or "real" or "locked";
int runCount = isServerFaulty ? 3 : 1;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. The job uploads nightly.csv from here.
string workingFolder = Directory.GetCurrentDirectory();
File.WriteAllText("nightly.csv", "id,total\n1,42\n");
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: the stand-in, with two fault rules spent once each on the faulty server.
List<string> serverArguments = BuildServerArguments(scenario, isServerFaulty);
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
    ["arguments"] = serverArguments,
    ["files"] = new Dictionary<string, string>
    {
        ["outbox/README.txt"] = "Uploads land here.\n",
        ["inbox/orders.csv"] = "order,qty\n7,3\n",
    },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// The job runs three times on the faulty server, once on the others.
for (int run = 1; run <= runCount; run++)
{
    string result = await RunJobAsync();
    if (shouldPrintRuns)
    {
        Console.WriteLine($"run {run}: {result}");
    }
}

await WaitForRecordToSettleAsync();

switch (scenario)
{
    case "failed":
    case "real":
        await ReportFailedSessionsAsync();
        break;
    case "passing":
        await ReportSessionsThatSentTheUploadAsync();
        break;
}

return 0;

static List<string> BuildServerArguments(string scenario, bool isServerFaulty)
{
    List<string> serverArguments = [];
    if (scenario != "locked")
    {
        serverArguments.Add("--allow-anonymous");
    }

    if (scenario != "real")
    {
        serverArguments.Add("--allow-uploads");
    }

    if (isServerFaulty)
    {
        serverArguments.AddRange(["--fault", "error;scheme=ftp;command=STOR;path=/outbox;reply=451 Local error in processing;times=1"]);
        serverArguments.AddRange(["--fault", "drop;stage=command;command=RETR;path=/inbox;times=1"]);
    }

    return serverArguments;
}

// The FTP job: uploads nightly.csv to outbox/, then fetches inbox/orders.csv. A failed step ends the run.
async Task<string> RunJobAsync()
{
    string uploadFailure = await RunCurlAsync(["-sS", "-T", "nightly.csv", serverUrl + "outbox/nightly.csv"]);
    if (uploadFailure != "")
    {
        return uploadFailure;
    }

    string downloadFailure = await RunCurlAsync(["-sS", "-o", "orders.csv", serverUrl + "inbox/orders.csv"]);
    if (downloadFailure != "")
    {
        return downloadFailure;
    }

    return "passed";
}

// The record is kept as exchanges run: wait, with a bound, until every exchange that started has ended.
async Task WaitForRecordToSettleAsync()
{
    for (int attempt = 0; attempt < 50; attempt++)
    {
        int startedCount = (await GetEventsAsync("exchange_started")).Count;
        int endedCount = (await GetEventsAsync("exchange_ended")).Count;
        if (startedCount == endedCount)
        {
            return;
        }

        await Task.Delay(200);
    }
}

async Task ReportSessionsThatSentTheUploadAsync()
{
    List<JsonElement> exchanges = await GetExchangesAsync();
    int uploadSessionCount = exchanges.Count(exchange => ReadCommands(exchange).Contains("STOR nightly.csv"));
    Console.WriteLine($"{uploadSessionCount} sessions sent STOR nightly.csv");
}

// Each session that did not end on a 2xx or 3xx reply to its last command, and the fault rule that acted in it.
async Task ReportFailedSessionsAsync()
{
    List<JsonElement> appliedFaults = await GetEventsAsync("fault_applied");
    bool hasFailedSession = false;
    foreach (JsonElement exchange in await GetExchangesAsync())
    {
        (string? lastCommand, string? lastReply) = ReadLastCommandAndReply(exchange);
        bool hasEndedWell = lastReply is ['2' or '3', ..];
        if (lastCommand is null || hasEndedWell)
        {
            continue;
        }

        hasFailedSession = true;
        long exchangeId = exchange.GetProperty("exchange_id").GetInt64();
        Console.WriteLine($"exchange {exchangeId}: {lastCommand} -> {lastReply ?? "no reply"}");
        PrintFaultsInExchange(appliedFaults, exchangeId);
    }

    if (!hasFailedSession)
    {
        Console.WriteLine("no failed session in the record");
    }
}

static void PrintFaultsInExchange(List<JsonElement> appliedFaults, long exchangeId)
{
    IEnumerable<JsonElement> faultsInExchange = appliedFaults
        .Where(fault => fault.GetProperty("exchange_id").GetInt64() == exchangeId);
    foreach (JsonElement fault in faultsInExchange)
    {
        Console.WriteLine($"  fault {fault.GetProperty("rule_id")}: {fault.GetProperty("fault_kind")} at {fault.GetProperty("stage")} stage, on {fault.GetProperty("target")}");
    }
}

// The last command a session sent before QUIT, and the last reply to it, if any. The chunks are in the order they
// crossed; a file's bytes cross between a 1xx reply and the next reply, and are not commands.
static (string? Command, string? Reply) ReadLastCommandAndReply(JsonElement exchange)
{
    string? lastCommand = null;
    string? lastReply = null;
    bool isInFileData = false;
    foreach ((string direction, string text) in ReadChunks(exchange))
    {
        if (direction == "sent" && IsReply(text))
        {
            // The greeting comes before any command, so it answers none.
            lastReply = lastCommand is null ? null : text.TrimEnd();
            isInFileData = IsPreliminaryReply(text);
            continue;
        }

        if (direction != "received" || isInFileData)
        {
            continue;
        }

        string[] lines = SplitLines(text);
        string? commandBeforeQuit = lines.TakeWhile(line => line != "QUIT").LastOrDefault();
        if (commandBeforeQuit is not null)
        {
            lastCommand = commandBeforeQuit;
            lastReply = null;
        }

        if (lines.Contains("QUIT"))
        {
            return (lastCommand, lastReply);
        }
    }

    return (lastCommand, lastReply);
}

// The commands a session sent, a file's bytes left out.
static List<string> ReadCommands(JsonElement exchange)
{
    List<string> commands = [];
    bool isInFileData = false;
    foreach ((string direction, string text) in ReadChunks(exchange))
    {
        if (direction == "sent" && IsReply(text))
        {
            isInFileData = IsPreliminaryReply(text);
        }
        else if (direction == "received" && !isInFileData)
        {
            commands.AddRange(SplitLines(text));
        }
    }

    return commands;
}

static IEnumerable<(string Direction, string Text)> ReadChunks(JsonElement exchange) => exchange
    .GetProperty("chunks")
    .EnumerateArray()
    .Select(chunk => (chunk.GetProperty("direction").GetString()!, chunk.GetProperty("data").GetString()!));

static bool IsReply(string text) => Regex.IsMatch(text, @"^[1-5]\d\d ");

// A 1xx reply opens the data transfer: the file's bytes follow until the next reply.
static bool IsPreliminaryReply(string reply) => reply[0] == '1';

static string[] SplitLines(string text) => text.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

// get_exchanges answers each exchange with its chunks, the bytes in the order they crossed.
async Task<List<JsonElement>> GetExchangesAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?> { ["server_id"] = serverId });
    return result.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .Select(exchange => exchange.Clone())
        .ToList();
}

// get_events answers the events kept of one kind, oldest first.
async Task<List<JsonElement>> GetEventsAsync(string kind)
{
    CallToolResult result = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { kind },
    });
    return result.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .Select(serverEvent => serverEvent.Clone())
        .ToList();
}

// The curl tool runs curl's own arguments, one list item each, with no shell. A refusal is an answer with a
// non-zero exitCode, not a failure of the call; this answers "" for exit 0, else the exit code and curl's message.
async Task<string> RunCurlAsync(string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    JsonElement exitCode = answer.GetProperty("exitCode");
    if (exitCode.GetInt32() == 0)
    {
        return "";
    }

    JsonElement standardError = answer.GetProperty("standardError");
    bool hasNoMessage = standardError.ValueKind == JsonValueKind.Null;
    string curlMessage = hasNoMessage ? "" : standardError.GetProperty("content").GetString()!.Trim();
    return $"exit {exitCode} {curlMessage}";
}

static async Task<McpClient> StartHostAsync(string hostName, string rootVariable, string rootFolder)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = hostName,
        Command = hostName,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    });
    return await McpClient.CreateAsync(transport);
}
