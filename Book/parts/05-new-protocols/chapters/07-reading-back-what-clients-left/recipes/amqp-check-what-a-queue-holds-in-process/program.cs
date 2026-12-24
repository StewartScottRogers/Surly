// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test checks what an app queued without taking it off the queue: the app puts jobs on the queue over STOMP,
// and the test browses the queue from the Surl.Api server it runs in. Run: dotnet run program.cs [-- case]
//   (no argument)  the app queues three jobs; the browse finds them in order, twice
//   paging         the browse takes the queue two at a time
//   taken          a worker takes one job over AMQP; the browse finds the other two
//   wrong-queue    the app queues to a name the server does not have
//   no-anonymous   the server keeps its default and refuses the app, which has no login
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "queued";

// One server, one bus: the app queues over STOMP, a worker reads over AMQP, and both reach the queue jobs.
var options = new SurlServerOptions
{
    ListenUrls = { "stomp://127.0.0.1:0", "amqp://127.0.0.1:0" },
    AllowAnonymous = scenario != "no-anonymous",
};
options.Queues.Add("jobs");
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();
Uri stompUrl = server.BoundUrls[0];
Uri amqpUrl = server.BoundUrls[1];

string[] queuedJobs = ["resize cat.png", "resize dog.png", "mail ann"];
string appQueueName = scenario == "wrong-queue" ? "job" : "jobs";
await QueueJobsAsAppAsync(appQueueName, queuedJobs);

string[] expectedJobs = queuedJobs;
if (scenario == "taken")
{
    await TakeOneJobAsWorkerAsync();
    expectedJobs = queuedJobs[1..];
}

if (scenario == "paging")
{
    await BrowseTwoAtATimeAsync();
    return 0;
}

// The check: what the queue holds, in order, without taking anything.
SurlQueuePage held = await BrowseJobsAsync(-1, 100);
Console.WriteLine($"browse: ready {held.ReadyCount}, in flight {held.InFlightCount}");
foreach (SurlQueueMessage message in held.Messages)
{
    Console.WriteLine($"  {message.Position} {TextOf(message)}");
}

SurlQueuePage browsedAgain = await BrowseJobsAsync(-1, 100);
Console.WriteLine($"browse again: ready {browsedAgain.ReadyCount}");

bool holdsExactlyWhatIsExpected = held.Messages
    .Select(TextOf)
    .SequenceEqual(expectedJobs);
Console.WriteLine($"queue holds exactly what the test expects: {holdsExactlyWhatIsExpected}");
if (scenario == "wrong-queue")
{
    await ShowStrayQueueAsync();
}

return holdsExactlyWhatIsExpected ? 0 : 1;

// The app under test queues three jobs, in this order.
async Task QueueJobsAsAppAsync(string queueName, string[] jobs)
{
    try
    {
        foreach (string job in jobs)
        {
            await SendOverStompAsync(queueName, job);
        }

        Console.WriteLine($"app queued {jobs.Length} jobs");
    }
    catch (CurlException refused)
    {
        Console.WriteLine($"app could not queue: curl error {(int)refused.Code}");
    }
}

// The app's side: one STOMP SEND to /queue/<name>. The URL path is the destination, the body is the message.
async Task SendOverStompAsync(string queueName, string text)
{
    var send = new CurlRequest(HttpMethod.Post, $"{stompUrl}queue/{queueName}")
    {
        Body = CurlContent.FromBytes(Encoding.UTF8.GetBytes(text)),
    };
    CurlResponse response = await client.SendAsync(send, CancellationToken.None);
    await response.Body.DisposeAsync();
}

// A worker takes the first job off the queue, as curl does with amqp://.
async Task TakeOneJobAsWorkerAsync()
{
    var take = new CurlRequest(HttpMethod.Get, $"{amqpUrl}%2F/jobs");
    CurlResponse took = await client.SendAsync(take, CancellationToken.None);
    await using Stream body = took.Body;
    string job = await new StreamReader(body).ReadToEndAsync();
    Console.WriteLine($"worker took {job}");
}

// Two at a time: after_position -1 is the start, and each page names the position to go on from.
async Task BrowseTwoAtATimeAsync()
{
    int afterPosition = -1;
    while (true)
    {
        SurlQueuePage page = await BrowseJobsAsync(afterPosition, 2);
        IEnumerable<string> listed = page.Messages
            .Select(message => $"{message.Position} {TextOf(message)}");
        Console.WriteLine($"page after {afterPosition}: {string.Join(", ", listed)} (more: {page.HasMore})");
        if (!page.HasMore)
        {
            return;
        }

        afterPosition = page.Messages[^1].Position;
    }
}

// The server made a queue of the app's name: the three jobs are there, in a queue nobody reads.
async Task ShowStrayQueueAsync()
{
    SurlQueuePage strayed = await server.Messages.BrowseQueueAsync("job", -1, 100, CancellationToken.None);
    Console.WriteLine($"queue job: ready {strayed.ReadyCount}");
}

// Browsing reads the queue and takes nothing; the page is a snapshot, in delivery order.
Task<SurlQueuePage> BrowseJobsAsync(int afterPosition, int limit) =>
    server.Messages.BrowseQueueAsync("jobs", afterPosition, limit, CancellationToken.None);

static string TextOf(SurlQueueMessage message) => Encoding.UTF8.GetString(message.Payload.Span);
