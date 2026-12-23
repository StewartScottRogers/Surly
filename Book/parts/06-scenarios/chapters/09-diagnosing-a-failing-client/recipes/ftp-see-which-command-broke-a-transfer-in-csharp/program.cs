// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An FTP job that fails now and then runs against an in-process Surl.Api server whose fault rules answer its first
// upload 451 and drop its first download. The test reads the server's record and prints, for each session that
// ended on a failure, the job's last command and the reply that ended it. Run: dotnet run program.cs -- <case>
//   runs      what each of three runs of the job got back
//   failed    the failed sessions, from the recorded exchanges, with the fault rule that acted in each
//   passing   how many sessions sent STOR nightly.csv
//   real      a server with no fault rule and no AllowUploads: one run, then the failed sessions
//   locked    a server with no anonymous login: one run
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args[0];
bool isServerFaulty = scenario is "runs" or "failed" or "passing";
bool shouldPrintRuns = scenario is "runs" or "real" or "locked";
int runCount = isServerFaulty ? 3 : 1;

// The stand-in: uploads taken, two fault rules spent once each, and the record kept.
var options = new SurlServerOptions
{
    ListenUrls = { "ftp://127.0.0.1:0" },
    AllowAnonymous = scenario != "locked",
    AllowUploads = scenario != "real",
    RecordExchanges = true,
};
options.Files["outbox/README.txt"] = "Uploads land here.\n"u8.ToArray();
options.Files["inbox/orders.csv"] = "order,qty\n7,3\n"u8.ToArray();
if (isServerFaulty)
{
    options.Faults.Add(SurlFault.ProtocolError("451 Local error in processing") with { Scheme = "ftp", Command = "STOR", Path = "/outbox", Times = 1 });
    options.Faults.Add(SurlFault.DropConnection() with { Stage = FaultStage.Command, Command = "RETR", Path = "/inbox", Times = 1 });
}

await using SurlServer server = await SurlServer.StartAsync(options);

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
        return ReportFailedSessions();
    case "passing":
        ReportSessionsThatSentTheUpload();
        break;
}

return 0;

// The FTP job: uploads nightly.csv to outbox/, then fetches inbox/orders.csv. A failed step ends the run.
async Task<string> RunJobAsync()
{
    try
    {
        await UploadNightlyFileAsync();
        await DownloadOrdersAsync();
        return "passed";
    }
    catch (CurlException failure)
    {
        return $"curl code {(int)failure.Code} {failure.Code}";
    }
}

async Task UploadNightlyFileAsync()
{
    await using CurlClient client = CurlClient.Create();
    var upload = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}outbox/nightly.csv")
    {
        Body = CurlContent.FromBytes("id,total\n1,42\n"u8.ToArray()),
    };
    await client.SendAsync(upload, CancellationToken.None);
}

async Task DownloadOrdersAsync()
{
    await using CurlClient client = CurlClient.Create();
    var download = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}inbox/orders.csv");
    CurlResponse response = await client.SendAsync(download, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
}

// The record is kept as exchanges run, so wait, with a bound, until every exchange that started has ended.
async Task WaitForRecordToSettleAsync()
{
    for (int attempt = 0; attempt < 50; attempt++)
    {
        int startedCount = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.ExchangeStarted }).Count;
        int endedCount = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded }).Count;
        if (startedCount == endedCount)
        {
            return;
        }

        await Task.Delay(200);
    }
}

void ReportSessionsThatSentTheUpload()
{
    int uploadSessionCount = server.Exchanges.Count(exchange => ReadCommands(exchange).Contains("STOR nightly.csv"));
    Console.WriteLine($"{uploadSessionCount} sessions sent STOR nightly.csv");
}

// Each session that did not end on a 2xx or 3xx reply to its last command, and the fault rule that acted in it.
int ReportFailedSessions()
{
    List<FaultAppliedEvent> appliedFaults = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.FaultApplied })
        .Cast<FaultAppliedEvent>()
        .ToList();
    bool hasFailedSession = false;
    foreach (SurlExchangeRecord exchange in server.Exchanges)
    {
        (string? lastCommand, string? lastReply) = ReadLastCommandAndReply(exchange);
        bool hasEndedWell = lastReply is ['2' or '3', ..];
        if (lastCommand is null || hasEndedWell)
        {
            continue;
        }

        hasFailedSession = true;
        Console.WriteLine($"exchange {exchange.ExchangeId}: {lastCommand} -> {lastReply ?? "no reply"}");
        PrintFaultsInExchange(appliedFaults, exchange.ExchangeId);
    }

    if (!hasFailedSession)
    {
        Console.WriteLine("no failed session in the record");
        return 1;
    }

    return 0;
}

static void PrintFaultsInExchange(List<FaultAppliedEvent> appliedFaults, long exchangeId)
{
    IEnumerable<FaultAppliedEvent> faultsInExchange = appliedFaults.Where(fault => fault.ExchangeId == exchangeId);
    foreach (FaultAppliedEvent fault in faultsInExchange)
    {
        Console.WriteLine($"  fault {fault.RuleId}: {fault.Kind} at {fault.Stage} stage, on {fault.Target}");
    }
}

// The last command a session sent before QUIT, and the last reply to it, if any. The chunks are in the order they
// crossed; a file's bytes cross between a 1xx reply and the next reply, and are not commands.
static (string? Command, string? Reply) ReadLastCommandAndReply(SurlExchangeRecord exchange)
{
    string? lastCommand = null;
    string? lastReply = null;
    bool isInFileData = false;
    foreach (SurlExchangeChunk chunk in exchange.Chunks)
    {
        string text = Encoding.ASCII.GetString(chunk.Bytes.Span);
        if (chunk.Direction == SurlExchangeDirection.Sent && IsReply(text))
        {
            // The greeting comes before any command, so it answers none.
            lastReply = lastCommand is null ? null : text.TrimEnd();
            isInFileData = IsPreliminaryReply(text);
            continue;
        }

        if (chunk.Direction != SurlExchangeDirection.Received || isInFileData)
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
static List<string> ReadCommands(SurlExchangeRecord exchange)
{
    List<string> commands = [];
    bool isInFileData = false;
    foreach (SurlExchangeChunk chunk in exchange.Chunks)
    {
        string text = Encoding.ASCII.GetString(chunk.Bytes.Span);
        if (chunk.Direction == SurlExchangeDirection.Sent && IsReply(text))
        {
            isInFileData = IsPreliminaryReply(text);
        }
        else if (chunk.Direction == SurlExchangeDirection.Received && !isInFileData)
        {
            commands.AddRange(SplitLines(text));
        }
    }

    return commands;
}

static bool IsReply(string text) => Regex.IsMatch(text, @"^[1-5]\d\d ");

// A 1xx reply opens the data transfer: the file's bytes follow until the next reply.
static bool IsPreliminaryReply(string reply) => reply[0] == '1';

static string[] SplitLines(string text) => text.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
