// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A response override that counts requests and fails exactly the third, so a test sees one failure
// in the middle of a sequence. The server and the client are both in this process.
// Run: dotnet run program.cs [-- <case>]
//   (none)    five fetches with no retry
//   retry     five fetches, each tried up to three times
//   stop      a client that gives up at the first failure
//   record    what the server recorded about the failure
//   path      the override scoped to /report.txt, with fetches of two files mixed
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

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
await FetchStatusAsync("other.txt");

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
        await FetchFiveTimesAsync();
        break;

    case "record":
        await FetchFiveTimesAsync();
        await PrintFaultRecordAsync();
        break;

    case "retry":
        await FetchFiveTimesRetryingAsync();
        break;

    case "stop":
        await FetchUntilTheFirstFailureAsync();
        break;

    case "path":
        await FetchTwoFilesMixedAsync();
        break;
}

return 0;

async Task FetchFiveTimesAsync()
{
    for (int requestNumber = 1; requestNumber <= 5; requestNumber++)
    {
        Console.WriteLine($"request {requestNumber}: {await FetchStatusAsync("report.txt")}");
    }
}

async Task PrintFaultRecordAsync()
{
    var faultApplied = new SurlEventQuery { Kind = SurlEventKind.FaultApplied };
    var applied = (FaultAppliedEvent)await server.WaitForEventAsync(faultApplied, TimeSpan.FromSeconds(30));
    int faultEventCount = server.FindEvents(faultApplied).Count;
    Console.WriteLine($"fault events: {faultEventCount}; {applied.Kind} on {applied.Target}");
}

async Task FetchFiveTimesRetryingAsync()
{
    for (int fetchNumber = 1; fetchNumber <= 5; fetchNumber++)
    {
        (int status, int attempts) = await FetchReportRetryingServerErrorsAsync();
        Console.WriteLine($"fetch {fetchNumber}: {status} after {attempts} attempt(s)");
    }

    Console.WriteLine($"the override was asked {overrideAskedCount} times");
}

async Task<(int Status, int Attempts)> FetchReportRetryingServerErrorsAsync()
{
    const int maximumAttempts = 3;
    int attempts = 0;
    int status;
    do
    {
        attempts++;
        status = await FetchStatusAsync("report.txt");
    }
    while (status >= 500 && attempts < maximumAttempts);

    return (status, attempts);
}

async Task FetchUntilTheFirstFailureAsync()
{
    for (int fetchNumber = 1; fetchNumber <= 5; fetchNumber++)
    {
        int status = await FetchStatusAsync("report.txt");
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

async Task FetchTwoFilesMixedAsync()
{
    string[] files = ["other.txt", "report.txt", "other.txt", "report.txt", "report.txt", "other.txt"];
    foreach (string file in files)
    {
        Console.WriteLine($"{file}: {await FetchStatusAsync(file)}");
    }

    Console.WriteLine($"the override was asked {overrideAskedCount} times");
}

async Task<int> FetchStatusAsync(string path)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
    return response.StatusCode;
}
