// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A durable queue across a restart, in process: a Surl server with a data directory and the queue
// jobs;durable is seeded with three jobs, stopped, started again on the same folder, and the queue is
// browsed to see what came back.
// Run: dotnet run keep-queue.cs [-- <case>]
//   (no argument)  three jobs enqueued, a restart, then a browse of jobs
//   scratch        the same restart for a queue declared without ;durable
//   nodir          jobs;durable with no DataDirectory
//   disk           the files the queue is kept in
//   unknown        EnqueueAsync to a queue the server was not started with
//   inuse          a second server on the folder while the first runs
//   nocreate       a browse of the unknown queue after its EnqueueAsync was refused
#:package Surly.Surl.Api@0.4.0-preview.33

using System.Text;
using Surl.Api;

const string UndeclaredQueue = "job";

string caseName = args.Length > 0 ? args[0] : "durable";
string queueName = caseName == "scratch" ? "scratch" : "jobs";
string queueToEnqueueTo = caseName == "unknown" ? UndeclaredQueue : queueName;
string dataFolder = Path.Combine(Path.GetTempPath(), "keep-queue-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(dataFolder);
try
{
    return await RunCaseAsync();
}
finally
{
    // Only after every server on it is stopped: a server holds the folder's lock file while it runs.
    Directory.Delete(dataFolder, recursive: true);
}

async Task<int> RunCaseAsync()
{
    await using (SurlServer firstServer = await SurlServer.StartAsync(BrokerOptions()))
    {
        if (caseName == "nocreate")
        {
            return await ShowRefusedEnqueueCreatesNoQueueAsync(firstServer);
        }

        bool wereJobsEnqueued = await TryEnqueueThreeJobsAsync(firstServer);
        if (!wereJobsEnqueued)
        {
            return 1;
        }

        SurlQueuePage pageBeforeRestart = await BrowseAsync(firstServer, queueName);
        Console.WriteLine($"before the restart, {queueName} holds {pageBeforeRestart.ReadyCount}");

        bool wasSecondServerRefused = caseName == "inuse" && await IsSecondServerRefusedAsync();
        if (wasSecondServerRefused)
        {
            return 1;
        }
    }

    if (caseName == "disk")
    {
        ListQueueFiles();
        return 0;
    }

    // The restart: a new server on the same folder, with the same queues.
    await using SurlServer restartedServer = await SurlServer.StartAsync(BrokerOptions());
    SurlQueuePage pageAfterRestart = await BrowseAsync(restartedServer, queueName);
    Console.WriteLine($"after the restart, {queueName} holds {pageAfterRestart.ReadyCount}");
    foreach (SurlQueueMessage message in pageAfterRestart.Messages)
    {
        Console.WriteLine($"{message.Position}: {Encoding.UTF8.GetString(message.Payload.Span)}");
    }

    return 0;
}

// An MQTT broker whose bus is kept in the data folder, with the durable queue jobs and the plain queue scratch.
SurlServerOptions BrokerOptions() => new()
{
    ListenUrls = { "mqtt://127.0.0.1:0" },
    DataDirectory = caseName == "nodir" ? null : dataFolder,
    Queues = { "jobs;durable", "scratch" },
};

async Task<bool> TryEnqueueThreeJobsAsync(SurlServer server)
{
    string[] jobs = ["resize photo 1", "resize photo 2", "resize photo 3"];
    try
    {
        foreach (string job in jobs)
        {
            await server.Messages.EnqueueAsync(queueToEnqueueTo, Encoding.UTF8.GetBytes(job), CancellationToken.None);
        }

        return true;
    }
    catch (SurlSeedRefusedException refusal)
    {
        Console.WriteLine($"refused: {refusal.Message}");
        return false;
    }
}

async Task<bool> IsSecondServerRefusedAsync()
{
    try
    {
        await using SurlServer secondServer = await SurlServer.StartAsync(BrokerOptions());
        return false;
    }
    catch (SurlServerStartException refusal)
    {
        string firstLine = refusal.Lines[0].Replace(dataFolder, "<folder>");
        Console.WriteLine($"second server refused, exit {(int)refusal.ExitCode}: {firstLine}");
        return true;
    }
}

async Task<int> ShowRefusedEnqueueCreatesNoQueueAsync(SurlServer server)
{
    bool wasEnqueueRefused = await IsEnqueueRefusedAsync(server, UndeclaredQueue);
    if (!wasEnqueueRefused)
    {
        return 1;
    }

    bool isQueueMissing = await IsQueueMissingAsync(server, UndeclaredQueue);
    if (!isQueueMissing)
    {
        return 1;
    }

    Console.WriteLine("after the refusal, there is no queue job");
    return 0;
}

// Relative paths, sorted, with / between folders on every platform.
void ListQueueFiles()
{
    string queuesFolder = Path.Combine(dataFolder, ".surl", "bus", "queues");
    IEnumerable<string> queueFiles = Directory
        .GetFiles(queuesFolder, "*", SearchOption.AllDirectories)
        .Order()
        .Select(file => Path.GetRelativePath(dataFolder, file))
        .Select(relativePath => relativePath.Replace('\\', '/'));
    foreach (string queueFile in queueFiles)
    {
        Console.WriteLine(queueFile);
    }
}

static async Task<SurlQueuePage> BrowseAsync(SurlServer server, string queue) =>
    await server.Messages.BrowseQueueAsync(queue, -1, 100, CancellationToken.None);

static async Task<bool> IsEnqueueRefusedAsync(SurlServer server, string queue)
{
    try
    {
        await server.Messages.EnqueueAsync(queue, Encoding.UTF8.GetBytes("resize photo 1"), CancellationToken.None);
        return false;
    }
    catch (SurlSeedRefusedException)
    {
        return true;
    }
}

static async Task<bool> IsQueueMissingAsync(SurlServer server, string queue)
{
    try
    {
        await BrowseAsync(server, queue);
        return false;
    }
    catch (SurlNotFoundException)
    {
        return true;
    }
}
