// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent checks a shared MQTT 5 subscription: surl-mcp runs the broker, three curl tool calls subscribe (two
// workers in the group $share/workers/jobs and a monitor on jobs), and once get_exchanges shows all three
// subscribed, six jobs are published and the agent counts what each was sent.
// Run: dotnet run share.cs -- <case>
//   share         two workers share the jobs; the monitor is sent them all (the default)
//   late          the same, then a worker and a plain subscriber that come late
//   no-anonymous  a worker with no login, on a broker without --allow-anonymous
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "share";
bool isAnonymousRefused = scenario == "no-anonymous";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// An MQTT 5 broker that keeps the last message on jobs.
string[] brokerArguments = isAnonymousRefused
    ? ["--topic", "jobs;retain"]
    : ["--allow-anonymous", "--topic", "jobs;retain"];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "mqtt5://127.0.0.1:0" },
    ["arguments"] = brokerArguments,
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string brokerUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
string sharedJobsUrl = brokerUrl + "%24share/workers/jobs";
string jobsUrl = brokerUrl + "jobs";

if (isAnonymousRefused)
{
    await ShowAnonymousWorkerRefusedAsync();
    return 0;
}

// Three subscriptions, each a curl call that listens for at most 8 seconds. They run while the agent goes on.
Task<JsonElement> firstWorker = RunCurlAsync("-s", "-m", "8", sharedJobsUrl);
Task<JsonElement> secondWorker = RunCurlAsync("-s", "-m", "8", sharedJobsUrl);
Task<JsonElement> monitor = RunCurlAsync("-s", "-m", "8", jobsUrl);

await WaitUntilSubscribedAsync(3);
await PublishJobsAsync(6);

// When the subscriptions end, each one's output is what it was sent.
string[] firstWorkerJobs = JobsIn(await firstWorker);
string[] secondWorkerJobs = JobsIn(await secondWorker);
string[] monitorJobs = JobsIn(await monitor);
IEnumerable<string> jobsBetweenWorkers = firstWorkerJobs
    .Concat(secondWorkerJobs)
    .Order();
Console.WriteLine($"worker 1: {firstWorkerJobs.Length} jobs");
Console.WriteLine($"worker 2: {secondWorkerJobs.Length} jobs");
Console.WriteLine($"monitor: {monitorJobs.Length} jobs");
Console.WriteLine($"between them: {string.Join(" ", jobsBetweenWorkers)}");

if (scenario == "late")
{
    await ShowLateSubscribersAsync();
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

async Task ShowAnonymousWorkerRefusedAsync()
{
    JsonElement refused = await RunCurlAsync("-s", "-S", "-m", "5", sharedJobsUrl);
    int exitCode = refused.GetProperty("exitCode").GetInt32();
    string errorMessage = refused.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    Console.WriteLine($"worker exit {exitCode}: {errorMessage}");
}

// All three are subscribed once the broker has sent three SUBACKs; ask a tenth of a second apart, at most 5 s.
async Task WaitUntilSubscribedAsync(int expectedSubscriptionCount)
{
    for (int attempt = 0; await SubscribedCountAsync() < expectedSubscriptionCount && attempt < 50; attempt++)
    {
        await Task.Delay(100);
    }
}

// The app publishes the jobs, a line each.
async Task PublishJobsAsync(int jobCount)
{
    for (int jobNumber = 1; jobNumber <= jobCount; jobNumber++)
    {
        await RunCurlAsync("-s", "-S", "-d", $"job-{jobNumber}\n", jobsUrl);
    }
}

async Task ShowLateSubscribersAsync()
{
    JsonElement lateWorker = await RunCurlAsync("-s", "-m", "3", sharedJobsUrl);
    JsonElement latePlainSubscriber = await RunCurlAsync("-s", "-m", "3", jobsUrl);
    Console.WriteLine($"late worker: {DescribeLateAnswer(lateWorker)}");
    Console.WriteLine($"late plain subscriber: {DescribeLateAnswer(latePlainSubscriber)}");
}

string DescribeLateAnswer(JsonElement answer)
{
    int exitCode = answer.GetProperty("exitCode").GetInt32();
    string jobs = string.Join(" ", JobsIn(answer));
    return $"exit {exitCode}, [{jobs}]";
}

// curl-mcp answers in text, as JSON, also when curl's exit is not 0.
async Task<JsonElement> RunCurlAsync(params string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerJson = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerJson).RootElement;
}

static string[] JobsIn(JsonElement answer)
{
    string output = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    return output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
}

async Task<int> SubscribedCountAsync()
{
    CallToolResult recorded = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
        ["scheme"] = "mqtt5",
    });
    return recorded.StructuredContent!.Value
        .GetProperty("exchanges")
        .EnumerateArray()
        .Count(exchange => exchange.GetProperty("chunks").EnumerateArray().Any(IsSubscribeAcknowledgement));
}

// get_exchanges records the bytes each way; a SUBACK is a sent packet whose first byte is 0x90.
static bool IsSubscribeAcknowledgement(JsonElement chunk)
{
    string data = chunk.GetProperty("data").GetString()!;
    bool isBase64 = chunk.GetProperty("encoding").GetString() == "base64";
    byte[] bytes = isBase64 ? Convert.FromBase64String(data) : Encoding.UTF8.GetBytes(data);
    bool wasSent = chunk.GetProperty("direction").GetString() == "sent";
    return wasSent && bytes is [0x90, ..];
}
