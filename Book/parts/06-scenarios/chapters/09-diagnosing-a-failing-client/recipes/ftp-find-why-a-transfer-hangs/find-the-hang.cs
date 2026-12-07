// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An FTP download hangs after the login. The job runs through curl-mcp's curl tool against a surl-mcp server
// whose delay rule holds one reply, as a broken network would; the agent then reads the session from
// get_exchanges and names the step that never completed. Run: dotnet run find-the-hang.cs -- <case>
//   passive  the server holds its answer to EPSV, the client's request for a passive data connection (the default)
//   active   the same server, the job in active mode (-P -)
//   retr     the server holds its answer to RETR instead
//   locked   a server without --allow-anonymous: the job only
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "passive";
bool isAnonymousLoginAllowed = scenario != "locked";
bool isActiveMode = scenario == "active";
string heldCommand = scenario == "retr" ? "RETR" : "EPSV";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. The job downloads into it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The stand-in: anonymous FTP with one file, and a rule that holds one command's reply for up to 30 s.
List<string> serverArguments = [];
if (isAnonymousLoginAllowed)
{
    serverArguments.Add("--allow-anonymous");
}

serverArguments.Add("--fault");
serverArguments.Add($"delay;stage=command;command={heldCommand};ms=30000");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
    ["arguments"] = serverArguments.ToArray(),
    ["files"] = new Dictionary<string, string> { ["report.csv"] = "id,total\n1,42\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

// The job, as it runs every night: a download that gives up after 3 s.
File.Delete("report.csv");
await RunNightlyJobAsync();
if (!isAnonymousLoginAllowed)
{
    return 0;
}

JsonElement chunks = await ReadEndedSessionChunksAsync();
(List<FtpStep> steps, string? unansweredCommand) = PairCommandsWithReplies(chunks);
PrintCommands(steps, unansweredCommand);
PrintSlowestStep(steps, chunks);
PrintTransferCompletion(chunks);
await PrintAppliedFaultsAsync();

return 0;

async Task RunNightlyJobAsync()
{
    List<string> curlArguments = ["-s", "-S", "-m", "3", "-o", "report.csv"];
    if (isActiveMode)
    {
        curlArguments.AddRange(["-P", "-"]);
    }

    curlArguments.Add(serverUrl + "report.csv");
    CallToolResult ran = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments.ToArray() });
    string answerText = ran.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    string curlMessage = answer.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    string messageSuffix = curlMessage == "" ? "" : ", " + curlMessage;
    Console.WriteLine($"job: curl exit {answer.GetProperty("exitCode")}{messageSuffix}");

    if (File.Exists("report.csv"))
    {
        Console.Write($"report.csv: {File.ReadAllText("report.csv")}");
    }
}

// The record is whole once the exchange has ended: wait for that, at most 10 s.
async Task<JsonElement> ReadEndedSessionChunksAsync()
{
    CallToolResult ended = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "exchange_ended" },
        ["after_sequence"] = 0,
        ["timeout_ms"] = 10000,
    });
    JsonElement endEvent = ended.StructuredContent!.Value.GetProperty("event");
    long endedExchangeId = endEvent.GetProperty("exchange_id").GetInt64();

    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_exchange_id"] = endedExchangeId - 1,
        ["max_exchanges"] = 1,
    });
    return recorded.StructuredContent!.Value.GetProperty("exchanges")[0].GetProperty("chunks");
}

// Each command the client sent, with the first reply after it and how long that reply took.
static (List<FtpStep> Steps, string? UnansweredCommand) PairCommandsWithReplies(JsonElement chunks)
{
    List<FtpStep> steps = [];
    string? pendingCommand = null;
    DateTimeOffset commandSentAt = default;
    foreach (JsonElement chunk in chunks.EnumerateArray())
    {
        string data = chunk.GetProperty("data").GetString()!.TrimEnd('\r', '\n');
        DateTimeOffset crossedAt = ReadCrossedAt(chunk);
        if (IsFromClient(chunk))
        {
            pendingCommand = data;
            commandSentAt = crossedAt;
            continue;
        }

        if (pendingCommand is null || !IsReplyLine(data))
        {
            continue;
        }

        double secondsToReply = (crossedAt - commandSentAt).TotalSeconds;
        steps.Add(new FtpStep(pendingCommand, data, secondsToReply, crossedAt));
        pendingCommand = null;
    }

    return (steps, pendingCommand);
}

static void PrintCommands(List<FtpStep> steps, string? unansweredCommand)
{
    string answeredVerbs = string.Join(", ", steps.Select(step => step.Verb));
    string unansweredSuffix = unansweredCommand is null ? "" : $", {VerbOf(unansweredCommand)} (no reply)";
    Console.WriteLine($"commands: {answeredVerbs}{unansweredSuffix}");
}

static void PrintSlowestStep(List<FtpStep> steps, JsonElement chunks)
{
    FtpStep slowest = steps.MaxBy(step => step.SecondsToReply);
    if (slowest.SecondsToReply < 2)
    {
        Console.WriteLine($"no step held: every reply came within {Math.Ceiling(slowest.SecondsToReply)} s");
        return;
    }

    // An order, not a gap in time: the client sent nothing after the reply, so it had given up before the reply came.
    bool hasClientSentAfterReply = chunks
        .EnumerateArray()
        .Any(chunk => IsFromClient(chunk) && ReadCrossedAt(chunk) > slowest.RepliedAt);
    string clientLeftNote = hasClientSentAfterReply ? "" : ", and the client sent nothing after it";
    Console.WriteLine($"stuck at: {slowest.Command}; its reply came {slowest.SecondsToReply:0} s later{clientLeftNote}: {slowest.Reply}");

    List<FtpStep> stepsBefore = steps
        .TakeWhile(step => step.Command != slowest.Command)
        .ToList();
    string verbsBefore = string.Join(", ", stepsBefore.Select(step => step.Verb));
    double slowestBefore = Math.Ceiling(stepsBefore.Max(step => step.SecondsToReply));
    Console.WriteLine($"before it: {verbsBefore}, each answered within {slowestBefore} s");

    bool wasRetrSent = steps.Any(step => step.Command.StartsWith("RETR"));
    Console.WriteLine($"RETR sent: {(wasRetrSent ? "yes" : "no")}");
}

// A download that completed ends with 226 on the control connection.
static void PrintTransferCompletion(JsonElement chunks)
{
    string? completionReply = chunks
        .EnumerateArray()
        .Where(chunk => !IsFromClient(chunk))
        .Select(chunk => chunk.GetProperty("data").GetString()!.TrimEnd('\r', '\n'))
        .FirstOrDefault(reply => reply.StartsWith("226 "));
    Console.WriteLine($"transfer complete: {completionReply ?? "no 226 sent"}");
}

// The stand-in also says which of its rules acted: the confirmation a real server cannot give.
async Task PrintAppliedFaultsAsync()
{
    CallToolResult faults = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["kinds"] = new[] { "fault_applied" },
    });
    foreach (JsonElement fault in faults.StructuredContent!.Value.GetProperty("events").EnumerateArray())
    {
        Console.WriteLine($"fault_applied: {fault.GetProperty("rule_id")} {fault.GetProperty("fault_kind")} at stage {fault.GetProperty("stage")} on {fault.GetProperty("target")}, exchange {fault.GetProperty("exchange_id")}");
    }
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

static bool IsFromClient(JsonElement chunk) => chunk.GetProperty("direction").GetString() == "received";

static DateTimeOffset ReadCrossedAt(JsonElement chunk) => DateTimeOffset.Parse(chunk.GetProperty("at").GetString()!);

// An FTP reply line starts with a digit and has a space or a hyphen after its three-digit code.
static bool IsReplyLine(string data) => data.Length > 3 && char.IsAsciiDigit(data[0]) && data[3] is ' ' or '-';

static string VerbOf(string command) => command.Split(' ')[0];

readonly record struct FtpStep(string Command, string Reply, double SecondsToReply, DateTimeOffset RepliedAt)
{
    public string Verb => Command.Split(' ')[0];
}
