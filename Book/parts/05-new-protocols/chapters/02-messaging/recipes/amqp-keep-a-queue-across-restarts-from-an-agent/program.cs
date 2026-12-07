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
    await using McpClient surl = await StartHost("surl-mcp", "SURL_MCP_ROOT");
    await using McpClient curl = await StartHost("curl-mcp", "CURL_MCP_ROOT");

    string serverId = "";
    string baseUrl = "";
    long lastSequence = 0;
    await StartServer(shouldKeepQueuesFirstTime);

    // Three jobs and one scratch message are queued, then the worker takes job-1.
    foreach (string job in new[] { "job-1", "job-2", "job-3" })
    {
        await Send("jobs", job);
    }

    await Send("scratch", "tmp");
    Console.WriteLine($"worker took: {await Take("jobs")}");

    switch (scenario)
    {
        case "disk":
            await PrintStateFilesWhileRunningAndStopped();
            break;
        case "memory":
            await CountJobsAcrossARestartWithoutADirectory();
            break;
        default:
            await TakeJobsAcrossRestarts();
            break;
    }

    return 0;

    async Task PrintStateFilesWhileRunningAndStopped()
    {
        Console.WriteLine($"running: lock {IsStateFileThere("lock")}, index {IsStateFileThere("bus", "queues", "index")}");
        await StopServer();
        Console.WriteLine($"stopped: lock {IsStateFileThere("lock")}, index {IsStateFileThere("bus", "queues", "index")}");
    }

    async Task CountJobsAcrossARestartWithoutADirectory()
    {
        Console.WriteLine($"while it runs, jobs holds {await CountReady("jobs")}");
        await Restart(shouldKeepQueues: false);
        Console.WriteLine($"after a restart, jobs holds {await CountReady("jobs")}");
        await StopServer();
    }

    // The restart: stop the server, start another on the same folder.
    async Task TakeJobsAcrossRestarts()
    {
        await Restart(shouldKeepQueues: true);
        Console.WriteLine($"after the restart: {await Take("jobs")}");
        if (scenario == "scratch")
        {
            Console.WriteLine($"scratch after the restart: [{await Take("scratch")}]");
        }

        if (scenario == "twice")
        {
            await QueueAJobAndRestartTwice();
        }

        await StopServer();
    }

    async Task QueueAJobAndRestartTwice()
    {
        await Send("jobs", "job-4");
        await Restart(shouldKeepQueues: true);
        string firstJob = await Take("jobs");
        string secondJob = await Take("jobs");
        Console.WriteLine($"after the second restart: {firstJob} then {secondJob}");
        await Restart(shouldKeepQueues: true);
        Console.WriteLine($"after the third restart: [{await Take("jobs")}]");
    }

    bool IsStateFileThere(params string[] pathParts) => File.Exists(Path.Combine([stateFolder, ".surl", .. pathParts]));

    async Task Restart(bool shouldKeepQueues)
    {
        await StopServer();
        await StartServer(shouldKeepQueues);
    }

    // The same options every time; --directory is what is kept. jobs is durable, scratch is not.
    async Task StartServer(bool shouldKeepQueues)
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

    Task StopServer() =>
        surl.CallToolAsync("stop_server", new Dictionary<string, object?> { ["server_id"] = serverId }).AsTask();

    // AMQP 0-9-1 names the virtual host first; %2F is the virtual host /.
    string QueueUrl(string queue) => $"{baseUrl}%2F/{queue}";

    // curl-mcp's curl tool: -d sends to the queue, no -d takes one message.
    async Task<string> RunCurl(params string[] curlArguments)
    {
        string[] quietArguments = ["-sS", .. curlArguments];
        CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = quietArguments });
        string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
        using JsonDocument answer = JsonDocument.Parse(answerText);
        return answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!;
    }

    Task<string> Take(string queue) => RunCurl(QueueUrl(queue));

    async Task Send(string queue, string text)
    {
        await RunCurl("-d", text, QueueUrl(queue));
        await WaitUntilEnqueued();
    }

    // A send is asynchronous: wait, with a bound, for the bus to report the message on the queue.
    async Task WaitUntilEnqueued()
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            JsonElement busChange = await WaitForNextBusChange();
            lastSequence = busChange.GetProperty("sequence").GetInt64();
            bool isEnqueued = busChange.GetProperty("change").GetString() == "enqueued";
            if (isEnqueued)
            {
                return;
            }
        }

        throw new TimeoutException("no enqueued event");
    }

    async Task<JsonElement> WaitForNextBusChange()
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
    async Task<int> CountReady(string queue)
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

async Task<McpClient> StartHost(string command, string rootVariable)
{
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = workingFolder },
    });
    return await McpClient.CreateAsync(transport);
}
