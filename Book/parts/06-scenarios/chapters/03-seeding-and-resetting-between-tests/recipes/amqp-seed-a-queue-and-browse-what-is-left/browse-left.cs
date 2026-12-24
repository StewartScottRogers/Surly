// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that seeds jobs into an AMQP queue, lets the worker take some, and browses the queue for
// exactly the jobs left, all against an in-process Surl server.
// Run: dotnet run browse-left.cs [-- <case>]
//   (no argument)  five jobs seeded, the worker takes two; job-3 to job-5 are left
//   greedy         the worker takes three; the test expects three left and fails
//   unknown-queue  the seed names a queue the server does not have
//   no-plaintext   the server keeps its default: no password in clear without TLS
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "right";

// The server: AMQP on a free port, one queue, one account for the worker.
var options = new SurlServerOptions
{
    ListenUrls = { "amqp://127.0.0.1:0" },
    AllowPlaintextAuthentication = scenario != "no-plaintext",
};
options.Queues.Add("jobs");
options.Accounts.Add(new SurlAccount("worker", "s3cret"));
await using SurlServer server = await SurlServer.StartAsync(options);

bool wasTheSeedAccepted = await SeedFiveJobsAsync();
if (!wasTheSeedAccepted)
{
    return 1;
}

int jobsToTake = scenario == "greedy" ? 3 : 2;
bool didTheWorkerSucceed = await WorkerTakesJobsAsync(jobsToTake);
if (!didTheWorkerSucceed)
{
    return 1;
}

// The check: browse what is left, without taking anything, and compare with what the test expects.
SurlQueuePage page = await BrowseJobsAsync();
string[] jobsLeft = [.. page.Messages.Select(message => Encoding.UTF8.GetString(message.Payload.Span))];
string[] expectedJobsLeft = ["job-3", "job-4", "job-5"];
Console.WriteLine($"left: {string.Join(", ", jobsLeft)} (ready {page.ReadyCount}, in flight {page.InFlightCount})");
if (!jobsLeft.SequenceEqual(expectedJobsLeft))
{
    Console.WriteLine($"FAIL: want {string.Join(", ", expectedJobsLeft)}");
    return 1;
}

// Browsing took nothing: a second look finds the same three.
SurlQueuePage secondLook = await BrowseJobsAsync();
Console.WriteLine($"browsed again: ready {secondLook.ReadyCount}");

// Between tests: reset returns the queue to its state at start, empty.
await server.ResetAsync();
SurlQueuePage afterReset = await BrowseJobsAsync();
Console.WriteLine($"after reset: ready {afterReset.ReadyCount}");
return 0;

// The seed: five jobs, put straight into the queue, before the worker runs.
async Task<bool> SeedFiveJobsAsync()
{
    string seedQueue = scenario == "unknown-queue" ? "job" : "jobs";
    try
    {
        for (int jobNumber = 1; jobNumber <= 5; jobNumber++)
        {
            await server.Messages.EnqueueAsync(seedQueue, Encoding.UTF8.GetBytes($"job-{jobNumber}"));
        }
    }
    catch (SurlSeedRefusedException refused)
    {
        Console.WriteLine($"seed refused: {refused.Store}, {refused.Refusal}: {refused.Message}");
        return false;
    }

    return true;
}

// The worker under test: here it takes jobs over AMQP with Curl.Api, as curl amqp://... does.
async Task<bool> WorkerTakesJobsAsync(int count)
{
    await using CurlClient client = CurlClient.Create();
    for (int jobsTaken = 0; jobsTaken < count; jobsTaken++)
    {
        try
        {
            string job = await TakeOneJobAsync(client);
            Console.WriteLine($"worker took {job}");
        }
        catch (CurlException failed)
        {
            Console.WriteLine($"worker failed: curl error {(int)failed.Code}: {failed.Message}");
            return false;
        }
    }

    return true;
}

async Task<string> TakeOneJobAsync(CurlClient client)
{
    var getJob = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}%2F/jobs")
    {
        Authentication = new CurlAuthenticationOptions { UserName = "worker", Password = "s3cret" },
    };
    CurlResponse response = await client.SendAsync(getJob, CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
}

Task<SurlQueuePage> BrowseJobsAsync()
{
    return server.Messages.BrowseQueueAsync("jobs", -1, 100, CancellationToken.None);
}
