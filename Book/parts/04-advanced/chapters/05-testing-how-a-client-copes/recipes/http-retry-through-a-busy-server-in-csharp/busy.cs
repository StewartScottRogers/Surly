// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves a report that is busy (503) for its first two requests, and fetches it with Curl.Api,
// retrying with one second between tries. Run: dotnet run busy.cs -- [retries] [path] [again]
//   retries   how many retries the client may make (2 if not given; 0 for none)
//   path      the file to fetch (report.txt if not given; health.txt is never busy)
//   again     as a third argument: after the loop, fetch the same path once more, with no retries
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Diagnostics;
using Curl.Api;
using Surl.Api;
using Surl.Output;

int allowedRetries = args.Length > 0 ? int.Parse(args[0]) : 2;
string wantedFile = args.Length > 1 ? args[1] : "report.txt";
bool shouldFetchAgain = args.Length > 2 && args[2] == "again";

// The server: two files in memory, a rule that answers the first two requests for /report.txt 503,
// a verbose log it keeps in a StringWriter, and a record of every event.
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    RecordExchanges = true,
    Log = serverLog,
    LogLevel = LogLevel.Verbose,
};
options.Files["report.txt"] = "report ready\n"u8.ToArray();
options.Files["health.txt"] = "up\n"u8.ToArray();
options.Faults.Add(SurlFault.ProtocolError("503") with { Scheme = "http", Path = "/report.txt", Times = 2 });
await using SurlServer server = await SurlServer.StartAsync(options);

// The first request in a process has one-time set-up costs: make one, to a path that is never busy,
// before anything is timed.
await using CurlClient client = CurlClient.Create();
await FetchAsync("health.txt");

// A busy answer is a response, not an exception; these are the statuses curl --retry counts as transient.
int[] transientStatuses = [408, 429, 500, 502, 503, 504, 522, 524];
var clock = Stopwatch.StartNew();
int retriesMade = 0;
int lastStatus;
for (int attempt = 1; ; attempt++)
{
    (lastStatus, string text) = await FetchAsync(wantedFile);
    Console.Write($"attempt {attempt}: {lastStatus}");

    bool isTransient = transientStatuses.Contains(lastStatus);
    bool hasRetriesLeft = retriesMade < allowedRetries;
    if (!isTransient || !hasRetriesLeft)
    {
        string ending = lastStatus == 200 ? $", {text.TrimEnd()}" : "";
        Console.WriteLine(ending);
        break;
    }

    Console.WriteLine(", waiting 1 s");
    await Task.Delay(TimeSpan.FromSeconds(1));
    retriesMade++;
}

// Timing as a range that holds on a loaded machine: two waits of one second, nowhere near twenty.
Console.WriteLine($"retries: {retriesMade}");
if (retriesMade == 2)
{
    bool hasWaitedAboutTwoSeconds = clock.Elapsed.TotalSeconds is >= 2 and < 20;
    Console.WriteLine($"waited between 2 and 20 s: {hasWaitedAboutTwoSeconds}");
}
else
{
    Console.WriteLine("waited: n/a");
}

if (shouldFetchAgain)
{
    (int laterStatus, _) = await FetchAsync(wantedFile);
    Console.WriteLine($"again: {laterStatus}");
}

// What the server counted: the requests it logged for the path, the times the rule answered, what is left of it.
string loggedText = serverLog.ToString();
int loggedRequests = CountOccurrences(loggedText, $" < GET /{wantedFile} HTTP/1.1");
Console.WriteLine($"server logged GET /{wantedFile}: {loggedRequests}");
int faultsApplied = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.FaultApplied }).Count;
Console.WriteLine($"fault applied: {faultsApplied}");
SurlFaultRule rule = server.Faults.List().Single();
Console.WriteLine($"{rule.Id} remaining: {rule.Remaining}");

// Like curl -f: 22 for an error status, 0 otherwise.
bool isErrorStatus = lastStatus >= 400;
return isErrorStatus ? 22 : 0;

async Task<(int Status, string Text)> FetchAsync(string fileName)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{fileName}");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();
    return (response.StatusCode, text);
}

static int CountOccurrences(string text, string part) => text.Split(part).Length - 1;
