// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent lists the jobs an app queued on an AMQP queue, in delivery order and without taking any, with
// surl-mcp's browse_queue, over the official MCP SDK. Run: dotnet run program.cs -- <case>
//   browse    the app queues three jobs; the agent browses twice (the default)
//   paging    the agent takes the queue two at a time
//   untouched a worker takes one job after the agent has browsed
//   empty     a queue nothing was sent to
//   no-queue  a queue the server does not have
//   closed    a server with no --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "browse";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// An AMQP broker with the queue jobs from the start. --allow-anonymous lets the app in with no account.
var serverArguments = new List<string> { "--queue", "jobs" };
bool shouldAllowAnonymous = scenario != "closed";
if (shouldAllowAnonymous)
{
    serverArguments.Add("--allow-anonymous");
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "amqp://127.0.0.1:0" },
    ["arguments"] = serverArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string amqpUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string jobsQueueUrl = amqpUrl + "%2F/jobs";
long lastSequence = 0;

bool doesAppQueueJobs = scenario is not ("empty" or "no-queue");
if (doesAppQueueJobs)
{
    await QueueThreeJobsAsync();
}

switch (scenario)
{
    case "paging":
        await BrowseTwoAtATimeAsync();
        break;
    case "no-queue":
        await BrowseMissingQueueAsync();
        break;
    default:
        PrintPage("browse", await BrowseJobsAsync(-1, 100));
        PrintPage("browse again", await BrowseJobsAsync(-1, 100));
        if (scenario == "untouched")
        {
            await TakeOneJobAsWorkerAsync();
        }

        break;
}

return 0;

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

// The app under test queues three jobs, in this order.
async Task QueueThreeJobsAsync()
{
    string[] jobs = ["resize cat.png", "resize dog.png", "mail ann"];
    foreach (string job in jobs)
    {
        CurlRun run = await RunCurlAsync("-d", job, jobsQueueUrl);
        if (run.ExitCode != 0)
        {
            Console.WriteLine($"app could not queue: exit {run.ExitCode} ({run.Error})");
            return;
        }

        await WaitForEnqueueAsync();
    }
}

async Task BrowseTwoAtATimeAsync()
{
    int afterPosition = -1;
    while (true)
    {
        JsonElement page = await BrowseJobsAsync(afterPosition, 2);
        JsonElement[] messages = page.GetProperty("messages").EnumerateArray().ToArray();
        IEnumerable<string> listed = messages
            .Select(message => $"{message.GetProperty("position")} {message.GetProperty("text").GetString()}");
        JsonElement hasMore = page.GetProperty("has_more");
        Console.WriteLine($"page after {afterPosition}: {string.Join(", ", listed)} (has_more {hasMore})");
        if (!hasMore.GetBoolean())
        {
            return;
        }

        afterPosition = messages[^1].GetProperty("position").GetInt32();
    }
}

async Task BrowseMissingQueueAsync()
{
    CallToolResult missing = await surl.CallToolAsync("browse_queue", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["queue"] = "nope",
    });
    Console.WriteLine($"browse of nope: tool error {missing.IsError}, {TextOf(missing)}");
}

// A worker takes a job with curl's get: the first one, because the browse took nothing.
async Task TakeOneJobAsWorkerAsync()
{
    CurlRun run = await RunCurlAsync(jobsQueueUrl);
    Console.WriteLine($"worker took: {run.Output}");
    PrintPage("browse after the worker", await BrowseJobsAsync(-1, 100));
}

// browse_queue lists messages from a position, in delivery order, and counts the ready and in-flight ones.
async Task<JsonElement> BrowseJobsAsync(int afterPosition, int limit)
{
    CallToolResult result = await surl.CallToolAsync("browse_queue", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["queue"] = "jobs",
        ["after_position"] = afterPosition,
        ["limit"] = limit,
    });
    return result.StructuredContent!.Value;
}

void PrintPage(string label, JsonElement page)
{
    Console.WriteLine($"{label}: ready {page.GetProperty("ready_count")}, in flight {page.GetProperty("in_flight_count")}");
    foreach (JsonElement message in page.GetProperty("messages").EnumerateArray())
    {
        Console.WriteLine($"  {message.GetProperty("position")} {message.GetProperty("text").GetString()}");
    }
}

// The curl tool runs curl's own arguments; -s keeps the progress meter out and -S puts an error message back.
async Task<CurlRun> RunCurlAsync(params string[] curlArguments)
{
    string[] allArguments = ["-s", "-S", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = allArguments,
    });
    JsonElement answer = JsonDocument.Parse(TextOf(result)).RootElement;
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string output = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string error = answer.GetProperty("standardError").GetProperty("content").GetString()!.TrimEnd();
    return new CurlRun(exitCode, output, error);
}

// A send is done when the broker has recorded the message as queued: wait for that event, at most ten seconds.
async Task WaitForEnqueueAsync()
{
    CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["after_sequence"] = lastSequence,
        ["kinds"] = new[] { "store_changed" },
        ["store"] = "bus",
        ["name"] = "$queue/jobs",
        ["timeout_ms"] = 10_000,
    });
    JsonElement found = waited.StructuredContent!.Value;
    if (!found.TryGetProperty("event", out JsonElement queuedEvent))
    {
        throw new TimeoutException("the broker did not record the job in 10 s");
    }

    lastSequence = queuedEvent.GetProperty("sequence").GetInt64();
}

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;

record CurlRun(int ExitCode, string Output, string Error);
