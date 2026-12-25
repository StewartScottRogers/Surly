// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Fetches one file from an in-process FTP server four ways, and reads from the recorded exchange which
// data-connection command each way sent.
// Run: dotnet run choose-mode.cs [-- other|refused|log]
//   (no argument) default, no EPSV, active, active without EPRT
//   other         active mode naming an address that is not the client's
//   refused       the same fetch from a server that accepts no anonymous login
//   log           the server's own log of a passive and an active fetch
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;

string scenario = args.Length > 0 ? args[0] : "modes";

bool shouldAllowAnonymous = scenario != "refused";
var serverLog = new StringWriter();
await using SurlServer server = await SurlServer.StartAsync(CreateServerWithOneFile(shouldAllowAnonymous, serverLog));

switch (scenario)
{
    case "modes":
        await FetchAndReportAsync(server, "default", null);
        await FetchAndReportAsync(server, "no EPSV", new CurlFtpOptions { UseEpsv = false });
        await FetchAndReportAsync(server, "active", new CurlFtpOptions { ActiveAddress = "-" });
        await FetchAndReportAsync(server, "active, no EPRT", new CurlFtpOptions { ActiveAddress = "-", UseEprt = false });
        break;
    case "other":
        await FetchAndReportAsync(server, "other address", new CurlFtpOptions { ActiveAddress = "192.0.2.1" });
        break;
    case "refused":
        await FetchAndReportAsync(server, "refused", null);
        break;
    case "log":
        await FetchAndReportAsync(server, "passive", new CurlFtpOptions { UseEpsv = false });
        await FetchAndReportAsync(server, "active", new CurlFtpOptions { ActiveAddress = "-" });
        ReportLoggedDataConnections(serverLog.ToString());
        break;
}

return 0;

static SurlServerOptions CreateServerWithOneFile(bool shouldAllowAnonymous, TextWriter serverLog)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "ftp://127.0.0.1:0" },
        AllowAnonymous = shouldAllowAnonymous,
        RecordExchanges = true,
        Log = serverLog,
        LogLevel = LogLevel.Verbose,
    };
    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
    return options;
}

// One fetch on a client of its own, so it has a control connection of its own and so an exchange of its own.
static async Task FetchAndReportAsync(SurlServer server, string label, CurlFtpOptions? ftpOptions)
{
    int exchangeCountBefore = server.Exchanges.Count;
    try
    {
        string fileText = await FetchFileAsync(server.BoundUrl, ftpOptions);
        await WaitForEveryExchangeToEndAsync(server);
        string dataCommands = ListDataCommands(server.Exchanges[exchangeCountBefore]);
        Console.WriteLine($"{label}: {dataCommands} -> {fileText.TrimEnd()}");
    }
    catch (CurlException failure)
    {
        // The failed attempt's exchange is the last one recorded.
        await WaitForEveryExchangeToEndAsync(server);
        string dataCommands = ListDataCommands(server.Exchanges[^1]);
        Console.WriteLine($"{label}: {dataCommands} -> {(int)failure.Code} {failure.Code}");
    }
}

static async Task<string> FetchFileAsync(Uri serverUrl, CurlFtpOptions? ftpOptions)
{
    var request = new CurlRequest(HttpMethod.Get, $"{serverUrl}hello.txt") { Ftp = ftpOptions };
    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    var reader = new StreamReader(body);
    return await reader.ReadToEndAsync();
}

// The commands of one exchange that open the data connection, in order, with EPRT and PORT cut to their name.
static string ListDataCommands(SurlExchangeRecord exchange)
{
    string receivedText = Encoding.ASCII.GetString(exchange.Received);
    IEnumerable<string> dataCommands = receivedText
        .Split("\r\n")
        .Select(line => line.Split(' ')[0])
        .Where(IsDataConnectionCommand);
    return string.Join(" ", dataCommands);
}

static bool IsDataConnectionCommand(string commandName) =>
    commandName is "EPSV" or "PASV" or "EPRT" or "PORT";

// Each data-connection line is printed from after its "* " marker, cut before " from " and " to ",
// so the addresses and ports, which change from run to run, are left out.
static void ReportLoggedDataConnections(string serverLogText)
{
    IEnumerable<string> dataConnectionLines = serverLogText
        .Split('\n')
        .Where(line => line.Contains("Data connection opened"));
    foreach (string logLine in dataConnectionLines)
    {
        string afterMarker = logLine[(logLine.IndexOf('*') + 2)..];
        string beforeFrom = afterMarker.Split(" from ")[0];
        string beforeTo = beforeFrom.Split(" to ")[0];
        Console.WriteLine(beforeTo);
    }
}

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
