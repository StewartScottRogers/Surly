// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that a durable AMQP queue survives a restart: an in-process Surl server keeps its queues in
// DataDirectory, the test queues jobs, a worker takes one, the server is stopped and another starts on
// the same folder, and the worker takes what is left.
// Run: dotnet run program.cs -- <scenario>
//   restart   queue three jobs, take one, restart, take the next
//   scratch   the same restart, and the plain queue scratch
//   disk      the folder's files, while the server runs and after it stops
//   twice     a job queued after the first restart, then a second and a third restart
//   memory    the same test with no DataDirectory
#:package Surly.Surl.Api@0.1.18
#:package Surly.Curl.Api@0.4.0-preview.13

using System.Text;
using Curl.Api;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "restart";
bool shouldKeepQueuesFirstTime = scenario != "memory";

// The folder the queues live in: it must exist before the server starts.
DirectoryInfo dataFolder = Directory.CreateTempSubdirectory("surl-queue-");
string lockFile = Path.Combine(dataFolder.FullName, ".surl", "lock");
string indexFile = Path.Combine(dataFolder.FullName, ".surl", "bus", "queues", "index");
await using CurlClient client = CurlClient.Create();

try
{
    SurlServer server = await StartServer(shouldKeepQueuesFirstTime);

    // Three jobs and one scratch message are put on the queues, then the worker takes job-1.
    foreach (string job in new[] { "job-1", "job-2", "job-3" })
    {
        await server.Messages.EnqueueAsync("jobs", Encoding.UTF8.GetBytes(job));
    }

    await server.Messages.EnqueueAsync("scratch", "tmp"u8.ToArray());
    Console.WriteLine($"worker took: {await Take(server, "jobs")}");

    switch (scenario)
    {
        case "disk":
            await PrintStateFilesWhileRunningAndStopped(server);
            break;
        case "memory":
            await CountJobsAcrossARestartWithoutADirectory(server);
            break;
        default:
            await TakeJobsAcrossRestarts(server);
            break;
    }

    return 0;
}
finally
{
    dataFolder.Delete(true);
}

async Task PrintStateFilesWhileRunningAndStopped(SurlServer server)
{
    Console.WriteLine($"running: lock {File.Exists(lockFile)}, index {File.Exists(indexFile)}");
    await server.DisposeAsync();
    Console.WriteLine($"stopped: lock {File.Exists(lockFile)}, index {File.Exists(indexFile)}");
}

async Task CountJobsAcrossARestartWithoutADirectory(SurlServer server)
{
    Console.WriteLine($"while it runs, jobs holds {await CountReady(server, "jobs")}");
    server = await Restart(server, shouldKeepQueues: false);
    Console.WriteLine($"after a restart, jobs holds {await CountReady(server, "jobs")}");
    await server.DisposeAsync();
}

// The restart: stop the server, start another on the same folder.
async Task TakeJobsAcrossRestarts(SurlServer server)
{
    server = await Restart(server, shouldKeepQueues: true);
    Console.WriteLine($"after the restart: {await Take(server, "jobs")}");
    if (scenario == "scratch")
    {
        Console.WriteLine($"scratch after the restart: [{await Take(server, "scratch")}]");
    }

    if (scenario == "twice")
    {
        server = await QueueAJobAndRestartTwice(server);
    }

    await server.DisposeAsync();
}

async Task<SurlServer> QueueAJobAndRestartTwice(SurlServer server)
{
    await server.Messages.EnqueueAsync("jobs", "job-4"u8.ToArray());
    server = await Restart(server, shouldKeepQueues: true);
    string firstJob = await Take(server, "jobs");
    string secondJob = await Take(server, "jobs");
    Console.WriteLine($"after the second restart: {firstJob} then {secondJob}");
    server = await Restart(server, shouldKeepQueues: true);
    Console.WriteLine($"after the third restart: [{await Take(server, "jobs")}]");
    return server;
}

async Task<SurlServer> Restart(SurlServer stoppingServer, bool shouldKeepQueues)
{
    await stoppingServer.DisposeAsync();
    return await StartServer(shouldKeepQueues);
}

// The same options every time; the directory is what is kept. jobs is durable, scratch is not.
async Task<SurlServer> StartServer(bool shouldKeepQueues)
{
    var serverOptions = new SurlServerOptions { ListenUrls = { "amqp://127.0.0.1:0" }, AllowAnonymous = true };
    serverOptions.Queues.Add("jobs;durable");
    serverOptions.Queues.Add("scratch");
    if (shouldKeepQueues)
    {
        serverOptions.DataDirectory = dataFolder.FullName;
    }

    return await SurlServer.StartAsync(serverOptions);
}

// A GET takes one message and answers its body; an empty queue answers an empty body.
async Task<string> Take(SurlServer runningServer, string queue)
{
    var takeRequest = new CurlRequest(HttpMethod.Get, $"{runningServer.BoundUrl}%2F/{queue}");
    CurlResponse response = await client.SendAsync(takeRequest, CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
}

// Browsing counts what is ready without taking anything.
async Task<int> CountReady(SurlServer runningServer, string queue)
{
    SurlQueuePage queuePage = await runningServer.Messages.BrowseQueueAsync(queue, -1, 100, CancellationToken.None);
    return queuePage.ReadyCount;
}
