// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent checks that a durable AMQP queue survives a restart: surl-mcp starts a server that keeps its queues
// in a folder, curl-mcp queues jobs and takes them, stop_server and a second start_server on the same
// folder are the restart.
// Run: dotnet run program.cs -- <scenario>
//   restart   queue three jobs, take one, restart, take the next
//   scratch   the same restart, and the plain queue scratch
//   disk      the folder's files, while the server runs and after it stops
//   twice     a job queued after the first restart, then a second and a third restart
//   memory    the same test with no --directory
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "restart";
bool shouldKeepQueuesFirstTime = scenario != "memory";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it. The queues go in a
// folder of their own under it, made for this scenario and removed at the end.
string workingFolder = Directory.GetCurrentDirectory();
string stateFolder = Path.Combine(workingFolder, "state-" + scenario);
Directory.CreateDirectory(stateFolder);

try
{
    await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
    await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

    string serverId = "";
    string baseUrl = "";
    long lastSequence = 0;
    await StartServerAsync(shouldKeepQueuesFirstTime);

    // Three jobs and one scratch message are queued, then the worker takes job-1.
    foreach (string job in new[] { "job-1", "job-2", "job-3" })
    {
        await SendAsync("jobs", job);
    }

    await SendAsync("scratch", "tmp");
    Console.WriteLine($"worker took: {await TakeAsync("jobs")}");

    switch (scenario)
    {
        case "disk":
            await PrintStateFilesWhileRunningAndStoppedAsync();
            break;
        case "memory":
            await CountJobsAcrossARestartWithoutADirectoryAsync();
            break;
        default:
            await TakeJobsAcrossRestartsAsync();
            break;
    }

    return 0;

    async Task PrintStateFilesWhileRunningAndStoppedAsync()
    {
        Console.WriteLine($"running: lock {IsStateFileThere("lock")}, index {IsStateFileThere("bus", "queues", "index")}");
        await StopServerAsync();
        Console.WriteLine($"stopped: lock {IsStateFileThere("lock")}, index {IsStateFileThere("bus", "queues", "index")}");
    }

    async Task CountJobsAcrossARestartWithoutADirectoryAsync()
    {
        Console.WriteLine($"while it runs, jobs holds {await CountReadyAsync("jobs")}");
        await RestartAsync(shouldKeepQueues: false);
        Console.WriteLine($"after a restart, jobs holds {await CountReadyAsync("jobs")}");
        await StopServerAsync();
    }

    // The restart: stop the server, start another on the same folder.
    async Task TakeJobsAcrossRestartsAsync()
    {
        await RestartAsync(shouldKeepQueues: true);
        Console.WriteLine($"after the restart: {await TakeAsync("jobs")}");
        if (scenario == "scratch")
        {
            Console.WriteLine($"scratch after the restart: [{await TakeAsync("scratch")}]");
        }

        if (scenario == "twice")
        {
            await QueueAJobAndRestartTwiceAsync();
        }

        await StopServerAsync();
    }

    async Task QueueAJobAndRestartTwiceAsync()
    {
        await SendAsync("jobs", "job-4");
        await RestartAsync(shouldKeepQueues: true);
        string firstJob = await TakeAsync("jobs");
        string secondJob = await TakeAsync("jobs");
        Console.WriteLine($"after the second restart: {firstJob} then {secondJob}");
        await RestartAsync(shouldKeepQueues: true);
        Console.WriteLine($"after the third restart: [{await TakeAsync("jobs")}]");
    }

    bool IsStateFileThere(params string[] pathParts) => File.Exists(Path.Combine([stateFolder, ".surl", .. pathParts]));

    async Task RestartAsync(bool shouldKeepQueues)
    {
        await StopServerAsync();
        await StartServerAsync(shouldKeepQueues);
    }

    // The same options every time; --directory is what is kept. jobs is durable, scratch is not.
    async Task StartServerAsync(bool shouldKeepQueues)
    {
        var serverArguments = new List<string> { "--allow-anonymous", "--queue", "jobs;durable", "--queue", "scratch" };
        if (shouldKeepQueues)
        {
            serverArguments.AddRange(["--directory", stateFolder]);
        }

        CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
        {
            ["listen_urls"] = new[] { "amqp://127.0.0.1:0" },
            ["arguments"] = serverArguments,
        });
        JsonElement startedServer = started.StructuredContent!.Value;
        lastSequence = 0;
        serverId = startedServer.GetProperty("server_id").GetString()!;
        baseUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
    }

    Task StopServerAsync() =>
        surl.CallToolAsync("stop_server", new Dictionary<string, object?> { ["server_id"] = serverId }).AsTask();

    // AMQP 0-9-1 names the virtual host first; %2F is the virtual host /.
    string QueueUrl(string queue) => $"{baseUrl}%2F/{queue}";

    // curl-mcp's curl tool: -d sends to the queue, no -d takes one message.
    async Task<string> RunCurlAsync(params string[] curlArguments)
    {
        string[] quietArguments = ["-sS", .. curlArguments];
        CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
        string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
        using JsonDocument answer = JsonDocument.Parse(answerText);
        return answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;
    }

    Task<string> TakeAsync(string queue) => RunCurlAsync(QueueUrl(queue));

    async Task SendAsync(string queue, string text)
    {
        await RunCurlAsync("-d", text, QueueUrl(queue));
        await WaitUntilEnqueuedAsync();
    }

    // A send is asynchronous: wait, with a bound, for the bus to report the message on the queue.
    async Task WaitUntilEnqueuedAsync()
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            JsonElement busChange = await WaitForNextBusChangeAsync();
            lastSequence = busChange.GetProperty("sequence").GetInt64();
            bool isEnqueued = busChange.GetProperty("change").GetString() == "enqueued";
            if (isEnqueued)
            {
                return;
            }
        }

        throw new TimeoutException("no enqueued event");
    }

    async Task<JsonElement> WaitForNextBusChangeAsync()
    {
        CallToolResult waited = await surl.CallToolAsync("wait_for_event", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["kinds"] = new[] { "store_changed" },
            ["store"] = "bus",
            ["after_sequence"] = lastSequence,
            ["timeout_ms"] = 10000,
        });
        JsonElement waitResult = waited.StructuredContent!.Value;
        if (!waitResult.TryGetProperty("event", out JsonElement busChange))
        {
            throw new TimeoutException("the bus did not report the message in 10 s");
        }

        return busChange;
    }

    // browse_queue counts what is ready without taking anything.
    async Task<int> CountReadyAsync(string queue)
    {
        CallToolResult browsed = await surl.CallToolAsync("browse_queue", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["queue"] = queue,
        });
        return browsed.StructuredContent!.Value.GetProperty("ready_count").GetInt32();
    }
}
finally
{
    Directory.Delete(stateFolder, true);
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
