// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent reports what a job queue still holds after a worker ran: surl-mcp runs the broker,
// curl-mcp's curl tool plays the app and the worker, and browse_queue lists the jobs left, taking none.
// Run: dotnet run check-queue.cs -- <case>
//   report        the app queues five jobs over AMQP, the worker takes two (the default)
//   in-flight     a worker takes every job and acknowledges two, and is still busy when the agent looks
//   no-queue      the agent browses a queue the server does not have
//   no-plaintext  the server keeps its default: no password in clear without TLS
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "report";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// An AMQP 0-9-1 broker with one queue, jobs, and a STOMP listener on the same bus; one account.
string[] brokerArguments = ["--queue", "jobs", "--user", "worker:s3cret", "--allow-plaintext-auth"];
bool shouldKeepPlaintextDefault = scenario == "no-plaintext";
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "amqp://127.0.0.1:0", "stomp://127.0.0.1:0" },
    ["arguments"] = shouldKeepPlaintextDefault ? brokerArguments[..^1] : brokerArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string amqpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string stompUrl = startedServer.GetProperty("bound_urls")[1].GetString()!;
string jobsQueueUrl = amqpUrl + "%2F/jobs";

bool didTheAppQueueEveryJob = await AppQueuesFiveJobsAsync();
if (!didTheAppQueueEveryJob)
{
    return 1;
}

switch (scenario)
{
    case "in-flight":
        await WatchAWorkerThatHoldsJobsAsync();
        break;
    case "no-queue":
        await BrowseAQueueTheServerDoesNotHaveAsync();
        return 1;
    default:
        await WorkerTakesTwoJobsAsync();
        Report("after the worker", await BrowseAsync("jobs"));
        break;
}

await ReportTheBusEventsAsync();
return 0;

// The app queues five jobs through the default exchange, as curl -d does over AMQP.
async Task<bool> AppQueuesFiveJobsAsync()
{
    for (int jobNumber = 1; jobNumber <= 5; jobNumber++)
    {
        JsonElement queued = await CurlAsync("-S", "-u", "worker:s3cret", "-d", $"job-{jobNumber}", jobsQueueUrl);
        bool wasQueued = queued.GetProperty("exitCode").GetInt32() == 0;
        if (wasQueued)
        {
            continue;
        }

        string curlError = queued.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
        Console.WriteLine($"app could not queue job-{jobNumber}: curl exit {queued.GetProperty("exitCode")}, {curlError}");
        return false;
    }

    return true;
}

// A worker that holds jobs: over STOMP it subscribes with per-message acknowledgement,
// acknowledges the first two and stays connected for three seconds with the rest.
async Task WatchAWorkerThatHoldsJobsAsync()
{
    string stompAddress = stompUrl["stomp://".Length..];
    Task<JsonElement> worker = CurlAsync("-m", "3", "-T", "worker.stomp", "telnet://" + stompAddress);
    await WaitForAcknowledgedAsync(2);
    Report("while the worker runs", await BrowseAsync("jobs"));

    JsonElement workerResult = await worker;
    Console.WriteLine($"worker ended: curl exit {workerResult.GetProperty("exitCode")}");

    // The server requeues the three only once it notices the connection has gone, so the agent
    // browses until they are ready again, for at most 10 s.
    JsonElement pageAfterWorker = await BrowseUntilAsync("jobs", page => page.GetProperty("ready_count").GetInt32() >= 3);
    Report("after it ended", pageAfterWorker);
}

async Task BrowseAQueueTheServerDoesNotHaveAsync()
{
    CallToolResult missing = await surl.CallToolAsync("browse_queue", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["queue"] = "job",
    });
    string toolErrorAnswer = missing.IsError == true ? "yes" : "no";
    string errorText = missing.Content.OfType<TextContentBlock>().Single().Text;
    Console.WriteLine($"browse_queue job: tool error {toolErrorAnswer}, {errorText}");
}

// The worker under test takes two jobs, one get each.
async Task WorkerTakesTwoJobsAsync()
{
    for (int jobsTaken = 0; jobsTaken < 2; jobsTaken++)
    {
        JsonElement taken = await CurlAsync("-u", "worker:s3cret", jobsQueueUrl);
        string job = taken.GetProperty("standardOutput").GetProperty("content").GetString()!;
        Console.WriteLine($"worker took {job}");
    }
}

// The bus's own record: one delivered and one acknowledged event per job a worker took.
async Task ReportTheBusEventsAsync()
{
    CallToolResult events = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["store"] = "bus",
        ["kinds"] = new[] { "store_changed" },
    });
    IEnumerable<string> changeCounts = events.StructuredContent!.Value
        .GetProperty("events")
        .EnumerateArray()
        .GroupBy(storeEvent => storeEvent.GetProperty("change").GetString())
        .Select(changeGroup => $"{changeGroup.Key} {changeGroup.Count()}");
    Console.WriteLine($"get_events: {string.Join(", ", changeCounts)}");
}

// browse_queue lists a queue's ready messages without taking them, and counts those in flight.
async Task<JsonElement> BrowseAsync(string queue)
{
    CallToolResult result = await surl.CallToolAsync("browse_queue", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["queue"] = queue,
    });
    return result.StructuredContent!.Value.Clone();
}

// Polls browse_queue until the page is as expected or 10 s pass, then answers the last page.
async Task<JsonElement> BrowseUntilAsync(string queue, Func<JsonElement, bool> isAsExpected)
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(10);
    JsonElement page = await BrowseAsync(queue);
    while (!isAsExpected(page) && DateTime.UtcNow < deadline)
    {
        await Task.Delay(100);
        page = await BrowseAsync(queue);
    }

    return page;
}

void Report(string when, JsonElement page)
{
    IEnumerable<string?> readyJobs = page
        .GetProperty("messages")
        .EnumerateArray()
        .Select(message => message.GetProperty("text").GetString());
    string readyList = string.Join(", ", readyJobs);
    Console.WriteLine($"{when}: ready {page.GetProperty("ready_count")} [{readyList}], in flight {page.GetProperty("in_flight_count")}");
}

// wait_for_event returns the first matching event after a sequence number, so the agent waits
// on the worker's acknowledgements instead of sleeping.
async Task WaitForAcknowledgedAsync(int acknowledgementsWanted)
{
    long afterSequence = 0;
    int acknowledgementsLeft = acknowledgementsWanted;
    while (acknowledgementsLeft > 0)
    {
        JsonElement change = await WaitForNextBusChangeAsync(afterSequence);
        afterSequence = change.GetProperty("sequence").GetInt64();
        bool isAcknowledgement = change.GetProperty("change").GetString() == "acknowledged";
        if (isAcknowledgement)
        {
            acknowledgementsLeft--;
        }
    }
}

async Task<JsonElement> WaitForNextBusChangeAsync(long afterSequence)
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_sequence"] = afterSequence,
        ["store"] = "bus",
        ["kinds"] = new[] { "store_changed" },
        ["timeout_ms"] = 10000,
    });
    JsonElement answer = waited.StructuredContent!.Value;
    bool didTheWaitTimeOut = answer.TryGetProperty("timed_out", out _);
    if (didTheWaitTimeOut)
    {
        throw new TimeoutException("the worker acknowledged nothing in 10 s");
    }

    return answer.TryGetProperty("event", out JsonElement storeEvent) ? storeEvent : answer;
}

async Task<McpClient> StartHostAsync(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}

// The curl tool runs curl's own arguments and answers in text that is JSON; -s keeps the progress meter out.
async Task<JsonElement> CurlAsync(params string[] arguments)
{
    string[] quietArguments = arguments.Prepend("-s").ToArray();
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
