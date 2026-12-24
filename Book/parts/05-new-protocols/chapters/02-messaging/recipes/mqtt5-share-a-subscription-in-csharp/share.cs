// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of workers that share one MQTT 5 subscription: two Curl.Api subscriptions to $share/workers/jobs and a
// monitor on jobs, an app that publishes six jobs, and a check that each job went to one worker only.
// Run: dotnet run share.cs [-- <case>]
//   (no argument)  two workers share the jobs; the monitor is sent them all
//   late           the same, then a worker and a plain subscriber that come late
//   no-share-topic a worker subscribes to $share/workers, with no topic filter
//   no-anonymous   a worker with no login, on a broker without AllowAnonymous
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

const string SharedJobsFilter = "%24share/workers/jobs";
const string JobsFilter = "jobs";
const int JobCount = 6;

string scenario = args.Length > 0 ? args[0] : "share";

// An MQTT 5 broker for the workers and an MQTT 3.1.1 listener for the app, on one bus; the last job on jobs is kept.
var options = new SurlServerOptions
{
    ListenUrls = { "mqtt5://127.0.0.1:0", "mqtt://127.0.0.1:0" },
    AllowAnonymous = scenario != "no-anonymous",
    Topics = { "jobs;retain" },
};
await using SurlServer server = await SurlServer.StartAsync(options);
string subscriberUrl = server.BoundUrls[0].ToString();
await using CurlClient client = CurlClient.Create();

if (scenario is "no-share-topic" or "no-anonymous")
{
    await ShowRefusedSubscriptionAsync();
    return 0;
}

// Two workers in the group, and a monitor outside it; each keeps the lines it is sent until stopped.
using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(60));
var firstWorkerLines = new List<string>();
var secondWorkerLines = new List<string>();
var monitorLines = new List<string>();
Task[] subscribers =
[
    SubscribeAsync(SharedJobsFilter, firstWorkerLines),
    SubscribeAsync(SharedJobsFilter, secondWorkerLines),
    SubscribeAsync(JobsFilter, monitorLines),
];

bool isEverySubscriberReady = await WaitUntilEverySubscriberHoldsAPingAsync();
if (!isEverySubscriberReady)
{
    Console.WriteLine("FAIL: not all subscribed within 20 s");
    return 1;
}

await PublishJobsAsync();
await WaitForEveryJobToArriveAsync();

stop.Cancel();
await Task.WhenAll(subscribers);
List<string> firstWorkerJobs = JobsIn(firstWorkerLines);
List<string> secondWorkerJobs = JobsIn(secondWorkerLines);
List<string> jobsBetweenWorkers = [.. firstWorkerJobs, .. secondWorkerJobs];
Console.WriteLine($"monitor: {JobsIn(monitorLines).Count} jobs");

bool hasEveryJobOnce = jobsBetweenWorkers.Count == JobCount && jobsBetweenWorkers.Distinct().Count() == JobCount;
bool hasEachWorkerSomeJobs = firstWorkerJobs.Count > 0 && secondWorkerJobs.Count > 0;
bool isPassing = hasEveryJobOnce && hasEachWorkerSomeJobs;
if (isPassing)
{
    Console.WriteLine("PASS: each job went to one worker, and both workers had some");
}
else
{
    Console.WriteLine($"FAIL: {string.Join(" ", firstWorkerLines)} / {string.Join(" ", secondWorkerLines)}");
}

Console.WriteLine($"between them: {string.Join(" ", jobsBetweenWorkers.Order())}");

if (scenario == "late")
{
    await ShowLateSubscribersAsync();
}

return isPassing ? 0 : 1;

// A subscription the broker refuses: a share filter with no topic, or a worker with no login.
async Task ShowRefusedSubscriptionAsync()
{
    string filter = scenario == "no-share-topic" ? "%24share/workers" : SharedJobsFilter;
    try
    {
        using var bound = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await client.SendAsync(new CurlRequest(HttpMethod.Get, subscriberUrl + filter), bound.Token);
    }
    catch (CurlException refused)
    {
        Console.WriteLine($"refused: {(int)refused.Code} {refused.Code}: {refused.Message}");
    }
}

// They are subscribed once each holds a ping; the group hands each ping to one worker. At most 20 s.
async Task<bool> WaitUntilEverySubscriberHoldsAPingAsync()
{
    for (int attempt = 0; attempt < 100; attempt++)
    {
        if (IsEverySubscriberHoldingALine())
        {
            return true;
        }

        await server.Messages.PublishAsync("jobs", "ping\n"u8.ToArray(), false);
        await Task.Delay(200);
    }

    return IsEverySubscriberHoldingALine();
}

bool IsEverySubscriberHoldingALine()
{
    return LineCount(firstWorkerLines) > 0
        && LineCount(secondWorkerLines) > 0
        && LineCount(monitorLines) > 0;
}

// The app publishes six jobs over mqtt://.
async Task PublishJobsAsync()
{
    string publishUrl = $"{server.BoundUrls[1]}jobs";
    for (int jobNumber = 1; jobNumber <= JobCount; jobNumber++)
    {
        var request = new CurlRequest(HttpMethod.Post, publishUrl)
        {
            Body = CurlContent.FromBytes(Encoding.UTF8.GetBytes($"job-{jobNumber}\n")),
        };
        CurlResponse published = await client.SendAsync(request, CancellationToken.None);
        await published.Body.DisposeAsync();
    }
}

// The test: within 10 s the workers hold six jobs between them, none twice, and each at least one; the monitor all six.
async Task WaitForEveryJobToArriveAsync()
{
    for (int attempt = 0; attempt < 100; attempt++)
    {
        int workerJobCount = JobsIn(firstWorkerLines).Count + JobsIn(secondWorkerLines).Count;
        bool hasEveryJobArrived = workerJobCount >= JobCount && JobsIn(monitorLines).Count >= JobCount;
        if (hasEveryJobArrived)
        {
            return;
        }

        await Task.Delay(100);
    }
}

// After the run: a worker joining the group, and a plain subscriber to jobs, each for 3 s.
async Task ShowLateSubscribersAsync()
{
    using var late = new CancellationTokenSource(TimeSpan.FromSeconds(3));
    var lateWorkerLines = new List<string>();
    var latePlainSubscriberLines = new List<string>();
    await Task.WhenAll(
        SubscribeAsync(SharedJobsFilter, lateWorkerLines, late.Token),
        SubscribeAsync(JobsFilter, latePlainSubscriberLines, late.Token));
    Console.WriteLine($"late worker: [{string.Join(" ", lateWorkerLines)}]");
    Console.WriteLine($"late plain subscriber: [{string.Join(" ", latePlainSubscriberLines)}]");
}

// A subscription: Curl.Api's GET of an mqtt5:// URL subscribes to the topic filter in its path, and its body is
// each payload as it arrives, here a line each. It returns once the first payload comes, and ends when stopped.
async Task SubscribeAsync(string filter, List<string> lines, CancellationToken? until = null)
{
    CancellationToken token = until ?? stop.Token;
    try
    {
        CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, subscriberUrl + filter), token);
        await using Stream body = response.Body;
        using var reader = new StreamReader(body);
        while (await reader.ReadLineAsync(token) is string line)
        {
            AddLine(lines, line);
        }
    }
    catch (OperationCanceledException)
    {
        // Being stopped is how every subscription ends.
    }
}

// The subscriptions add lines while the program reads them, so every touch of a list takes its lock.
void AddLine(List<string> lines, string line)
{
    lock (lines)
    {
        lines.Add(line);
    }
}

int LineCount(List<string> lines)
{
    lock (lines)
    {
        return lines.Count;
    }
}

List<string> JobsIn(List<string> lines)
{
    lock (lines)
    {
        return lines
            .Where(line => line.StartsWith("job-"))
            .ToList();
    }
}
