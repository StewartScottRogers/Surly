// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A response override that counts requests and fails exactly the third, so a test sees one failure
// in the middle of a sequence. The server and the client are both in this process.
// Run: dotnet run program.cs [-- <case>]
//   (none)    five fetches with no retry
//   retry     five fetches, each tried up to three times
//   stop      a client that gives up at the first failure
//   record    what the server recorded about the failure
//   path      the override scoped to /report.txt, with fetches of two files mixed
#:package Surly.Surl.Api@0.1.18
#:package Surly.Curl.Api@0.4.0-preview.15

using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "plain";

var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    RecordExchanges = true,
};
options.Files["report.txt"] = "totals\n"u8.ToArray();
options.Files["other.txt"] = "other\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();

// One untimed fetch first: the first one in a process takes seconds to set up.
await FetchStatus("other.txt");

// The override: it counts the requests it is asked about and fails the third with 503.
// Interlocked, because the server calls it on its own threads.
int overrideAskedCount = 0;
string? scopedPath = scenario == "path" ? "/report.txt" : null;
var scope = new SurlFaultScope { Scheme = "http", Stage = FaultStage.Command, Path = scopedPath };
server.Faults.AddOverride(scope, (faultPoint, cancellationToken) =>
{
    int requestNumber = Interlocked.Increment(ref overrideAskedCount);
    bool isThirdRequest = requestNumber == 3;
    SurlFault? decision = isThirdRequest ? SurlFault.ProtocolError("503") : null;
    return ValueTask.FromResult(decision!);
});

switch (scenario)
{
    case "plain":
        await FetchFiveTimes();
        break;

    case "record":
        await FetchFiveTimes();
        await PrintFaultRecord();
        break;

    case "retry":
        await FetchFiveTimesRetrying();
        break;

    case "stop":
        await FetchUntilTheFirstFailure();
        break;

    case "path":
        await FetchTwoFilesMixed();
        break;
}

return 0;

async Task FetchFiveTimes()
{
    for (int requestNumber = 1; requestNumber <= 5; requestNumber++)
    {
        Console.WriteLine($"request {requestNumber}: {await FetchStatus("report.txt")}");
    }
}

async Task PrintFaultRecord()
{
    var faultApplied = new SurlEventQuery { Kind = SurlEventKind.FaultApplied };
    var applied = (FaultAppliedEvent)await server.WaitForEventAsync(faultApplied, TimeSpan.FromSeconds(30));
    int faultEventCount = server.FindEvents(faultApplied).Count;
    Console.WriteLine($"fault events: {faultEventCount}; {applied.Kind} on {applied.Target}");
}

async Task FetchFiveTimesRetrying()
{
    for (int fetchNumber = 1; fetchNumber <= 5; fetchNumber++)
    {
        (int status, int attempts) = await FetchReportRetryingServerErrors();
        Console.WriteLine($"fetch {fetchNumber}: {status} after {attempts} attempt(s)");
    }

    Console.WriteLine($"the override was asked {overrideAskedCount} times");
}

async Task<(int Status, int Attempts)> FetchReportRetryingServerErrors()
{
    const int maximumAttempts = 3;
    int attempts = 0;
    int status;
    do
    {
        attempts++;
        status = await FetchStatus("report.txt");
    }
    while (status >= 500 && attempts < maximumAttempts);

    return (status, attempts);
}

async Task FetchUntilTheFirstFailure()
{
    for (int fetchNumber = 1; fetchNumber <= 5; fetchNumber++)
    {
        int status = await FetchStatus("report.txt");
        bool isServerError = status >= 500;
        if (isServerError)
        {
            Console.WriteLine($"fetch {fetchNumber} failed with {status}; stopping");
            break;
        }

        Console.WriteLine($"fetch {fetchNumber}: {status}");
    }

    Console.WriteLine($"the override was asked {overrideAskedCount} times");
}

async Task FetchTwoFilesMixed()
{
    string[] files = ["other.txt", "report.txt", "other.txt", "report.txt", "report.txt", "other.txt"];
    foreach (string file in files)
    {
        Console.WriteLine($"{file}: {await FetchStatus(file)}");
    }

    Console.WriteLine($"the override was asked {overrideAskedCount} times");
}

async Task<int> FetchStatus(string path)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
    return response.StatusCode;
}
