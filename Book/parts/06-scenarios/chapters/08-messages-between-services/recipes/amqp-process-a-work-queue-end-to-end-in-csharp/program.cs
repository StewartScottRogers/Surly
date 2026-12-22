// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of a work queue end to end with Surl.Api and Curl.Api in one process: jobs are queued on a durable
// queue, a worker receives and acknowledges them over STOMP, and the test checks what is left and what the
// server recorded.
// Run: dotnet run program.cs -- <scenario>
//   solution   three jobs, a worker that acknowledges all three
//   restart    two jobs queued, the server restarted on the same folder, a worker takes them
//   fails      three jobs, a worker that acknowledges two of them
//   refused    a server with no AllowAnonymous
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "solution";

DirectoryInfo dataFolder = Directory.CreateTempSubdirectory("surl-work-");
await using CurlClient client = CurlClient.Create();
SurlServer server = null!;
try
{
    bool shouldAllowAnonymous = scenario != "refused";
    server = await StartServerAsync(shouldAllowAnonymous);

    switch (scenario)
    {
        case "solution":
            await QueueJobsAsync(server, "job-1", "job-2", "job-3");
            Console.WriteLine($"worker received: {await RunWorkerAsync(server, acknowledgedCount: 3)}");
            await CheckQueueAndRecordAsync(server);
            break;
        case "restart":
            await QueueJobsAsync(server, "job-4", "job-5");
            await server.DisposeAsync();
            server = await StartServerAsync(shouldAllowAnonymous: true);
            Console.WriteLine($"after the restart the worker received: {await RunWorkerAsync(server, acknowledgedCount: 2)}");
            await CheckQueueAndRecordAsync(server);
            break;
        case "fails":
            await QueueJobsAsync(server, "job-6", "job-7", "job-8");
            Console.WriteLine($"worker received: {await RunWorkerAsync(server, acknowledgedCount: 2)}");
            Console.WriteLine($"after the worker: ready {await BrowseJobsAsync(server)}");
            Console.WriteLine($"second receive: [{await ReceiveOneJobAsync(server)}]");
            await CheckQueueAndRecordAsync(server);
            break;
        case "refused":
            await PrintRefusedReceiveAsync(server);
            string workerAnswer = await RunWorkerAsync(server, acknowledgedCount: 3);
            Console.WriteLine($"worker: {workerAnswer.Split('\n')[0]}");
            break;
    }

    return 0;
}
finally
{
    await server.DisposeAsync();
    dataFolder.Delete(true);
}

// AMQP for the app, STOMP for the worker, one durable queue on a folder. AllowAnonymous is --allow-anonymous.
async Task<SurlServer> StartServerAsync(bool shouldAllowAnonymous)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "amqp://127.0.0.1:0", "stomp://127.0.0.1:0" },
        AllowAnonymous = shouldAllowAnonymous,
        DataDirectory = dataFolder.FullName,
        RecordExchanges = true,
    };
    options.Queues.Add("jobs;durable");
    return await SurlServer.StartAsync(options);
}

// The app: Curl.Api cannot publish over AMQP, so the jobs are put on the queue from the server's side.
static async Task QueueJobsAsync(SurlServer server, params string[] jobs)
{
    foreach (string job in jobs)
    {
        await server.Messages.EnqueueAsync("jobs", Encoding.UTF8.GetBytes(job));
    }
}

// The worker: a STOMP session sent as the body of a telnet:// request, which writes back what the server answered.
async Task<string> RunWorkerAsync(SurlServer server, int acknowledgedCount)
{
    string frames = BuildWorkerFrames(acknowledgedCount);
    Uri stompUrl = server.BoundUrls[1];
    using var timeLimit = new CancellationTokenSource(TimeSpan.FromSeconds(20));
    var request = new CurlRequest(HttpMethod.Put, $"telnet://{stompUrl.Host}:{stompUrl.Port}/")
    {
        Body = Encoding.UTF8.GetBytes(frames),
    };
    CurlResponse response = await client.SendAsync(request, timeLimit.Token);
    string answer = await ReadBodyAsTextAsync(response, timeLimit.Token);
    return DescribeWorkerAnswer(answer);
}

// It subscribes with per-message acknowledgement, acknowledges the first acknowledgedCount messages and disconnects
// with a receipt.
static string BuildWorkerFrames(int acknowledgedCount)
{
    const string connectAndSubscribe =
        "CONNECT\naccept-version:1.2\nhost:/\n\n\0SUBSCRIBE\nid:0\ndestination:/queue/jobs\nack:client-individual\n\n\0";
    const string disconnect = "DISCONNECT\nreceipt:bye\n\n\0";
    IEnumerable<string> acknowledgements = Enumerable
        .Range(1, acknowledgedCount)
        .Select(messageId => $"ACK\nid:{messageId}\n\n\0");
    return connectAndSubscribe + string.Concat(acknowledgements) + disconnect;
}

static string DescribeWorkerAnswer(string answer)
{
    if (answer.StartsWith("ERROR", StringComparison.Ordinal))
    {
        return answer.Replace("\0", "");
    }

    IEnumerable<string> jobsReceived = Regex.Matches(answer, @"job-\d+").Select(match => match.Value);
    string jobs = string.Join(", ", jobsReceived);
    bool hasReceipt = answer.Contains("RECEIPT", StringComparison.Ordinal);
    if (!hasReceipt)
    {
        return jobs;
    }

    return $"{jobs}, then the receipt";
}

// The test's own receive: Curl.Api takes one message over AMQP; an empty queue gives an empty body.
async Task<string> ReceiveOneJobAsync(SurlServer server)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrls[0]}%2F/jobs");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    return await ReadBodyAsTextAsync(response, CancellationToken.None);
}

async Task PrintRefusedReceiveAsync(SurlServer server)
{
    try
    {
        await ReceiveOneJobAsync(server);
    }
    catch (CurlException refused)
    {
        Console.WriteLine($"receive: CurlException {(int)refused.Code} {refused.Code}: {refused.Message}");
    }
}

static async Task<string> ReadBodyAsTextAsync(CurlResponse response, CancellationToken cancellationToken)
{
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync(cancellationToken);
}

// Browsing counts what is ready, and what a consumer holds, without taking anything. The server puts back
// what a consumer held only once it notices the consumer has gone, so browse until nothing is in flight,
// for at most 10 s.
static async Task<string> BrowseJobsAsync(SurlServer server)
{
    SurlQueuePage page = await BrowseQueueOnceAsync(server);
    Stopwatch waited = Stopwatch.StartNew();
    while (page.InFlightCount > 0 && waited.Elapsed.TotalSeconds < 10)
    {
        await Task.Delay(100);
        page = await BrowseQueueOnceAsync(server);
    }

    return DescribeQueuePage(page);
}

static Task<SurlQueuePage> BrowseQueueOnceAsync(SurlServer server) =>
    server.Messages.BrowseQueueAsync("jobs", -1, 100, CancellationToken.None);

static string DescribeQueuePage(SurlQueuePage page)
{
    IEnumerable<string> readyTexts = page.Messages.Select(message => Encoding.UTF8.GetString(message.Payload.Span));
    string ready = string.Join(", ", readyTexts);
    return $"{page.ReadyCount} [{ready}], in flight {page.InFlightCount}";
}

// What the test checks afterwards: the queue, and the server's own record of what happened to the messages.
static async Task CheckQueueAndRecordAsync(SurlServer server)
{
    Console.WriteLine($"queue: ready {await BrowseJobsAsync(server)}");
    List<StoreChangedEvent> changes = server
        .FindEvents(new SurlEventQuery { Store = StoreKind.Bus })
        .OfType<StoreChangedEvent>()
        .ToList();
    int CountChanges(StoreChangeName change) => changes.Count(storeChange => storeChange.Change == change);
    int enqueued = CountChanges(StoreChangeName.Enqueued);
    int delivered = CountChanges(StoreChangeName.Delivered);
    int acknowledged = CountChanges(StoreChangeName.Acknowledged);
    Console.WriteLine($"events: enqueued {enqueued}, delivered {delivered}, acknowledged {acknowledged}");
}
