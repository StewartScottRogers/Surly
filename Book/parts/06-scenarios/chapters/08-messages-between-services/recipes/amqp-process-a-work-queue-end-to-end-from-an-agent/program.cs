// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs a work queue end to end on surl-mcp: curl-mcp queues jobs over AMQP and runs a STOMP worker,
// surl-mcp browses the queue and reports what the bus recorded.
// Run: dotnet run program.cs -- <scenario>
//   solution   three jobs, a worker that acknowledges all three
//   restart    two jobs queued, the server stopped and started on the same folder, a worker takes them
//   fails      three jobs, a worker that acknowledges two of them
//   refused    a server started without --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "solution";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. The durable queue goes in a
// folder of its own under it, made for this scenario and removed at the end. The STOMP frames of the worker are
// in worker.stomp and two.stomp beside the program: a NUL ends each frame.
string here = Directory.GetCurrentDirectory();
string stateFolder = Path.Combine(here, "state-" + scenario);
Directory.CreateDirectory(stateFolder);

try
{
    await using McpClient surlHost = await StartHost("surl-mcp", "SURL_MCP_ROOT", here);
    await using McpClient curlHost = await StartHost("curl-mcp", "CURL_MCP_ROOT", here);

    long lastSequence = 0;
    bool shouldAllowAnonymous = scenario != "refused";
    (string serverId, string amqpUrl, string stompUrl) = await StartServer(shouldAllowAnonymous);

    switch (scenario)
    {
        case "solution":
            await QueueJobs("job-1", "job-2", "job-3");
            Console.WriteLine($"worker received: {await RunWorker("worker.stomp")}");
            await CheckQueueAndRecord(expectedAcknowledgements: 3);
            break;
        case "restart":
            await QueueJobs("job-4", "job-5");
            await StopServer();
            (serverId, amqpUrl, stompUrl) = await StartServer(shouldAllowAnonymous: true);
            Console.WriteLine($"after the restart the worker received: {await RunWorker("two.stomp")}");
            await CheckQueueAndRecord(expectedAcknowledgements: 2);
            break;
        case "fails":
            await QueueJobs("job-6", "job-7", "job-8");
            Console.WriteLine($"worker received: {await RunWorker("two.stomp")}");
            Console.WriteLine($"after the worker: ready {await BrowseJobs()}");
            (_, _, string secondReceive, _) = await RunCurl("-sS", "-m", "5", $"{amqpUrl}%2F/jobs");
            Console.WriteLine($"second receive: [{secondReceive}]");
            await CheckQueueAndRecord(expectedAcknowledgements: 3);
            break;
        case "refused":
            (int exitCode, bool isToolError, _, string error) = await RunCurl("-sS", "-m", "5", $"{amqpUrl}%2F/jobs");
            string toolErrorAnswer = isToolError ? "yes" : "no";
            Console.WriteLine($"receive: exit {exitCode}, tool error {toolErrorAnswer}, error {error}");
            string workerAnswer = await RunWorker("worker.stomp");
            Console.WriteLine($"worker: {workerAnswer.Split('\n')[0]}");
            break;
    }

    await StopServer();
    return 0;

    // The same options every time; --directory is what keeps the durable queue.
    async Task<(string ServerId, string AmqpUrl, string StompUrl)> StartServer(bool shouldAllowAnonymous)
    {
        var arguments = new List<string> { "--directory", stateFolder, "--queue", "jobs;durable" };
        if (shouldAllowAnonymous)
        {
            arguments.Add("--allow-anonymous");
        }

        CallToolResult started = await surlHost.CallToolAsync("start_server", new Dictionary<string, object?>
        {
            ["listen_urls"] = new[] { "amqp://127.0.0.1:0", "stomp://127.0.0.1:0" },
            ["arguments"] = arguments,
        });
        JsonElement server = started.StructuredContent!.Value;
        JsonElement boundUrls = server.GetProperty("bound_urls");
        lastSequence = 0;
        return (server.GetProperty("server_id").GetString()!, boundUrls[0].GetString()!, boundUrls[1].GetString()!);
    }

    Task StopServer() =>
        surlHost.CallToolAsync("stop_server", new Dictionary<string, object?> { ["server_id"] = serverId }).AsTask();

    // curl-mcp's curl tool runs curl with the arguments given; its answer is text, as JSON.
    async Task<CurlAnswer> RunCurl(params string[] curlArguments)
    {
        CallToolResult result = await curlHost.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
        string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
        JsonElement answer = JsonDocument.Parse(answerText).RootElement;

        string output = DecodeOutput(answer.GetProperty("standardOutput"));
        int exitCode = answer.GetProperty("exitCode").GetInt32();
        bool isToolError = result.IsError == true;
        string error = answer.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
        return new CurlAnswer(exitCode, isToolError, output, error);
    }

    // The app: curl -d queues one job over AMQP, and a send is asynchronous, so wait, with a bound, for the bus
    // to report it before the next.
    async Task QueueJobs(params string[] jobs)
    {
        foreach (string job in jobs)
        {
            await RunCurl("-sS", "-m", "5", "-d", job, $"{amqpUrl}%2F/jobs");
            await WaitUntilEnqueued(job);
        }
    }

    async Task WaitUntilEnqueued(string job)
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            (long sequence, string? change) = await WaitForNextBusChange(job);
            lastSequence = sequence;
            if (change == "enqueued")
            {
                return;
            }
        }
    }

    async Task<(long Sequence, string? Change)> WaitForNextBusChange(string job)
    {
        CallToolResult waited = await surlHost.CallToolAsync("wait_for_event", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["kinds"] = new[] { "store_changed" },
            ["store"] = "bus",
            ["after_sequence"] = lastSequence,
            ["timeout_ms"] = 10000,
        });
        bool hasEvent = waited.StructuredContent!.Value.TryGetProperty("event", out JsonElement busChange);
        if (!hasEvent)
        {
            throw new TimeoutException($"the bus did not report {job} in 10 s");
        }

        return (busChange.GetProperty("sequence").GetInt64(), busChange.GetProperty("change").GetString());
    }

    // The worker: curl -T sends a file of STOMP frames to a telnet:// URL and writes what the server answers.
    async Task<string> RunWorker(string framesFile)
    {
        Uri stompAddress = new(stompUrl);
        string telnetUrl = $"telnet://{stompAddress.Host}:{stompAddress.Port}/";
        (_, _, string answer, _) = await RunCurl("-sS", "-m", "10", "-T", framesFile, telnetUrl);
        return DescribeWorkerAnswer(answer);
    }

    // browse_queue counts what is ready and what a consumer holds, and lists the ready messages, without taking any.
    // The server puts back what a consumer held only once it notices the consumer has gone, so browse until
    // nothing is in flight, for at most 10 s.
    async Task<string> BrowseJobs()
    {
        JsonElement page = default;
        Stopwatch waited = Stopwatch.StartNew();
        while (waited.Elapsed.TotalSeconds < 10)
        {
            page = await BrowseQueueOnce();
            if (page.GetProperty("in_flight_count").GetInt32() == 0)
            {
                break;
            }

            await Task.Delay(100);
        }

        return DescribeQueuePage(page);
    }

    async Task<JsonElement> BrowseQueueOnce()
    {
        CallToolResult browsed = await surlHost.CallToolAsync("browse_queue", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["queue"] = "jobs",
        });
        return browsed.StructuredContent!.Value.Clone();
    }

    // What the test checks afterwards: the queue, and the bus record of what happened to the messages. The record
    // is written as the server works, so poll get_events, with a bound, until the last acknowledgement is in.
    async Task CheckQueueAndRecord(int expectedAcknowledgements)
    {
        Console.WriteLine($"queue: ready {await BrowseJobs()}");
        Dictionary<string, int> counts = await WaitForAcknowledgements(expectedAcknowledgements);
        int enqueued = counts.GetValueOrDefault("enqueued");
        int delivered = counts.GetValueOrDefault("delivered");
        int acknowledged = counts.GetValueOrDefault("acknowledged");
        Console.WriteLine($"events: enqueued {enqueued}, delivered {delivered}, acknowledged {acknowledged}");
    }

    async Task<Dictionary<string, int>> WaitForAcknowledgements(int expectedAcknowledgements)
    {
        var counts = new Dictionary<string, int>();
        for (int attempt = 0; attempt < 50; attempt++)
        {
            counts = await CountBusChanges();
            if (counts.GetValueOrDefault("acknowledged") >= expectedAcknowledgements)
            {
                break;
            }

            await Task.Delay(100);
        }

        return counts;
    }

    async Task<Dictionary<string, int>> CountBusChanges()
    {
        CallToolResult events = await surlHost.CallToolAsync("get_events", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["kinds"] = new[] { "store_changed" },
            ["store"] = "bus",
            ["max_events"] = 200,
        });
        return events.StructuredContent!.Value
            .GetProperty("events")
            .EnumerateArray()
            .GroupBy(busEvent => busEvent.GetProperty("change").GetString()!)
            .ToDictionary(group => group.Key, group => group.Count());
    }
}
finally
{
    Directory.Delete(stateFolder, true);
}

static async Task<McpClient> StartHost(string command, string rootVariable, string root)
{
    var options = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = root },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(options));
}

// The tool's standard output comes as Base64 when it is not text.
static string DecodeOutput(JsonElement standardOutput)
{
    string content = standardOutput.GetProperty("content").GetString()!;
    bool isBase64 = standardOutput.GetProperty("isBase64").GetBoolean();
    if (!isBase64)
    {
        return content;
    }

    return Encoding.UTF8.GetString(Convert.FromBase64String(content));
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

static string DescribeQueuePage(JsonElement page)
{
    IEnumerable<string?> readyTexts = page
        .GetProperty("messages")
        .EnumerateArray()
        .Select(message => message.GetProperty("text").GetString());
    string ready = string.Join(", ", readyTexts);
    int readyCount = page.GetProperty("ready_count").GetInt32();
    int inFlightCount = page.GetProperty("in_flight_count").GetInt32();
    return $"{readyCount} [{ready}], in flight {inFlightCount}";
}

record CurlAnswer(int ExitCode, bool IsToolError, string Output, string Error);
