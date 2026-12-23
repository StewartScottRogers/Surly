// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Downloads report-1.csv to report-N.csv in turn with one shared CurlClient, saves each one
// that is there into reports/, and reports the numbers that were 404.
// Run: dotnet run fetch-series.cs [-- last]   (the series ends at 12 by default)
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Surl.Api;

int lastNumber = args.Length > 0 ? int.Parse(args[0]) : 12;

// The server: the series with two gaps, 4 and 9. It records exchanges so the program can count connections.
var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
foreach (int number in Enumerable.Range(1, 12).Except([4, 9]))
{
    options.Files[$"report-{number}.csv"] = Encoding.ASCII.GetBytes($"month,total\n{number},{number * 100}\n");
}

await using SurlServer server = await SurlServer.StartAsync(options);

// The job: one client for the whole series, one request at a time.
var missing = new List<int>();
int savedCount = 0;
Directory.CreateDirectory("reports");
await using (CurlClient client = CurlClient.Create())
{
    for (int number = 1; number <= lastNumber; number++)
    {
        bool wasSaved = await DownloadReportAsync(client, number);
        if (wasSaved)
        {
            savedCount++;
        }
        else
        {
            missing.Add(number);
        }
    }
}

Console.WriteLine($"saved: {savedCount}");
string missingList = missing.Count == 0 ? "none" : string.Join(", ", missing);
Console.WriteLine($"missing: {missingList}");

await WaitForExchangesToEndAsync();
Console.WriteLine($"connections: {server.Exchanges.Count}");
return missing.Count == 0 ? 0 : 1;

// Saves report-N.csv into reports/ and answers true, or answers false for a 404 and saves nothing.
async Task<bool> DownloadReportAsync(CurlClient client, int number)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}report-{number}.csv");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;

    if (response.StatusCode == 404)
    {
        await body.CopyToAsync(Stream.Null);
        return false;
    }

    await using FileStream file = File.Create(Path.Combine("reports", $"report-{number}.csv"));
    await body.CopyToAsync(file);
    return true;
}

// The server records an exchange a moment after the client has gone, so wait (at most 10 s) until
// every exchange it started has ended before reading the record.
async Task WaitForExchangesToEndAsync()
{
    var startedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeStarted };
    var endedQuery = new SurlEventQuery { Kind = SurlEventKind.ExchangeEnded };
    var waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        bool haveAllEnded = server.FindEvents(endedQuery).Count >= server.FindEvents(startedQuery).Count;
        if (haveAllEnded)
        {
            return;
        }

        await Task.Delay(100);
    }
}
