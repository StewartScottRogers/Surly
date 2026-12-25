// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Fetches files three folders down from an in-process FTP server with each FtpFileMethod, and reads
// from the recorded exchange which commands each method sent.
// Run: dotnet run walk.cs [-- default|locked|missing|log]
//   (no argument) one file with each method
//   default       a fetch with no method set
//   locked        the same file under a folder whose CWD the server refuses, with each method
//   missing       a missing file, and a missing folder with multicwd and nocwd
//   log           the server's own log of the three fetches
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Protocols;
using Surl.Api;
using Surl.Output;

string scenario = args.Length > 0 ? args[0] : "methods";

var serverLog = new StringWriter();
await using SurlServer server = await SurlServer.StartAsync(CreateServerWithLockedFolder(serverLog));

switch (scenario)
{
    case "methods":
        await FetchWithEachMethodAsync(server);
        break;
    case "default":
        await FetchAndReportAsync(server, "default", null, "a/b/c/one.txt");
        break;
    case "locked":
        await FetchAndReportAsync(server, "multicwd", FtpFileMethod.MultiCwd, "locked/in/there.txt");
        await FetchAndReportAsync(server, "singlecwd", FtpFileMethod.SingleCwd, "locked/in/there.txt");
        await FetchAndReportAsync(server, "nocwd", FtpFileMethod.NoCwd, "locked/in/there.txt");
        Console.WriteLine(FindFirstReply(server.Exchanges[0], "550"));
        break;
    case "missing":
        await FetchAndReportAsync(server, "missing file", FtpFileMethod.MultiCwd, "a/b/c/nope.txt");
        await FetchAndReportAsync(server, "missing folder, multicwd", FtpFileMethod.MultiCwd, "a/nope/x.txt");
        await FetchAndReportAsync(server, "missing folder, nocwd", FtpFileMethod.NoCwd, "a/nope/x.txt");
        break;
    case "log":
        await FetchWithEachMethodAsync(server);
        ReportLoggedCommands(serverLog.ToString());
        break;
}

return 0;

// The server: anonymous FTP, four files, and a rule that answers 550 to every CWD under /locked.
static SurlServerOptions CreateServerWithLockedFolder(TextWriter serverLog)
{
    SurlFault refuseCwdUnderLocked = SurlFault.ProtocolError("550 CWD is not allowed here") with
    {
        Scheme = "ftp",
        Command = "CWD",
        Path = "/locked",
    };
    var options = new SurlServerOptions
    {
        ListenUrls = { "ftp://127.0.0.1:0" },
        AllowAnonymous = true,
        RecordExchanges = true,
        Log = serverLog,
        LogLevel = LogLevel.Verbose,
        Faults = { refuseCwdUnderLocked },
    };
    options.Files["a/b/c/one.txt"] = "one\n"u8.ToArray();
    options.Files["d/e/f/two.txt"] = "two\n"u8.ToArray();
    options.Files["g/h/i/three.txt"] = "three\n"u8.ToArray();
    options.Files["locked/in/there.txt"] = "there\n"u8.ToArray();
    return options;
}

static async Task FetchWithEachMethodAsync(SurlServer server)
{
    await FetchAndReportAsync(server, "multicwd", FtpFileMethod.MultiCwd, "a/b/c/one.txt");
    await FetchAndReportAsync(server, "singlecwd", FtpFileMethod.SingleCwd, "d/e/f/two.txt");
    await FetchAndReportAsync(server, "nocwd", FtpFileMethod.NoCwd, "g/h/i/three.txt");
}

// One fetch on a client of its own, so it has a control connection and an exchange of its own.
static async Task FetchAndReportAsync(SurlServer server, string label, FtpFileMethod? fileMethod, string path)
{
    int exchangeCountBefore = server.Exchanges.Count;
    string outcome = await FetchAsync(server.BoundUrl, fileMethod, path);

    await WaitForEveryExchangeToEndAsync(server);
    string pathCommands = ListPathCommands(server.Exchanges[exchangeCountBefore]);
    Console.WriteLine($"{label}: {pathCommands} -> {outcome}");
}

// The file's text, or the failure's code as a number and a name.
static async Task<string> FetchAsync(Uri serverUrl, FtpFileMethod? fileMethod, string path)
{
    var request = new CurlRequest(HttpMethod.Get, $"{serverUrl}{path}")
    {
        Ftp = fileMethod is null ? null : new CurlFtpOptions { FileMethod = fileMethod.Value },
    };
    try
    {
        await using CurlClient client = CurlClient.Create();
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        var reader = new StreamReader(body);
        string fileText = await reader.ReadToEndAsync();
        return fileText.TrimEnd();
    }
    catch (CurlException failure)
    {
        return $"{(int)failure.Code} {failure.Code}";
    }
}

// The path commands of one exchange, in order: CWD with its argument, SIZE and RETR with theirs.
static string ListPathCommands(SurlExchangeRecord exchange)
{
    string receivedText = Encoding.ASCII.GetString(exchange.Received);
    IEnumerable<string> pathCommands = receivedText
        .Split("\r\n")
        .Where(IsPathCommand);
    return string.Join(", ", pathCommands);
}

static bool IsPathCommand(string line) =>
    line.StartsWith("CWD ") || line.StartsWith("SIZE ") || line.StartsWith("RETR ");

// The first line the server sent that starts with a reply code.
static string FindFirstReply(SurlExchangeRecord exchange, string replyCode)
{
    string sentText = Encoding.ASCII.GetString(exchange.Sent);
    return sentText
        .Split("\r\n")
        .First(line => line.StartsWith(replyCode));
}

static void ReportLoggedCommands(string serverLogText)
{
    string[] logLines = serverLogText.Split('\n');
    int cwdIntoDefCount = logLines.Count(line => line.Contains("< CWD d/e/f"));
    int retrOfThreeCount = logLines.Count(line => line.Contains("< RETR g/h/i/three.txt"));
    int cwdIntoGhiCount = logLines.Count(IsCwdIntoGOrHOrI);

    Console.WriteLine($"CWD d/e/f logged: {cwdIntoDefCount}");
    Console.WriteLine($"RETR g/h/i/three.txt logged: {retrOfThreeCount}");
    Console.WriteLine($"CWD into g, h or i logged: {cwdIntoGhiCount}");
}

static bool IsCwdIntoGOrHOrI(string logLine) =>
    logLine.Contains("< CWD g") || logLine.Contains("< CWD h") || logLine.Contains("< CWD i");

// The server records an exchange a moment after the client has gone, so wait (at most 10 s) until
// every exchange it started has ended before reading the record.
static async Task WaitForEveryExchangeToEndAsync(SurlServer server)
{
    var startedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeStarted };
    var endedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded };
    var waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        bool hasEveryExchangeEnded = server.FindEvents(endedQuery).Count >= server.FindEvents(startedQuery).Count;
        if (hasEveryExchangeEnded)
        {
            return;
        }

        await Task.Delay(100);
    }
}
