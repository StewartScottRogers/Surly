// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent puts messages on a queue declared at start and lists them without taking any: surl-mcp runs a broker
// with --queue jobs, publish_message queues three jobs, and browse_queue lists them.
// Run: dotnet run browse.cs -- <case>
//   browse      queue three jobs, browse twice (the default)
//   page        the same, browsed two at a time
//   binary      queue a payload that is not text
//   topic       publish to the topic jobs instead of the queue
//   undeclared  queue to a broker started without --queue jobs
//   reset       queue three jobs, then reset the server
#:package ModelContextProtocol.Core@2.4.0

using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string JobsQueue = "jobs";

string caseName = args.Length > 0 ? args[0] : "browse";

// surl-mcp, confined to this folder by SURL_MCP_ROOT. This agent needs no client, so no curl-mcp.
string workingFolder = Directory.GetCurrentDirectory();
var transportOptions = new StdioClientTransportOptions
{
    Name = "surl-mcp",
    Command = "surl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["SURL_MCP_ROOT"] = workingFolder },
};
await using McpClient surl = await McpClient.CreateAsync(new StdioClientTransport(transportOptions));

// An MQTT broker whose message bus holds the queue jobs from the start.
string[] brokerArguments = caseName == "undeclared" ? [] : ["--queue", JobsQueue];
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "mqtt://127.0.0.1:0" },
    ["arguments"] = brokerArguments,
});
string serverId = started.StructuredContent!.Value.GetProperty("server_id").GetString()!;

switch (caseName)
{
    case "binary":
        await QueueAndBrowseBinaryJobAsync();
        return 0;
    case "topic":
        await PublishToTopicNamedJobsAsync();
        return 0;
    case "undeclared":
        await QueueOneJobAsync("resize cat.png");
        await BrowseJobsAsync("browse_queue");
        return 0;
}

// Three jobs, in order.
string[] jobs = ["resize cat.png", "resize dog.png", "mail ann"];
foreach (string job in jobs)
{
    await QueueOneJobAsync(job);
}

switch (caseName)
{
    case "page":
        await BrowseJobsInPagesOfTwoAsync();
        break;
    case "reset":
        await ShowToolAnswerAsync("reset_server", "reset_server", new());
        await BrowseJobsAsync("browse_queue");
        break;
    default:
        await BrowseJobsAsync("browse_queue");
        await BrowseJobsAsync("browse_queue again");
        break;
}

return 0;

async Task QueueAndBrowseBinaryJobAsync()
{
    await ShowToolAnswerAsync("publish_message", "publish_message", new()
    {
        ["queue"] = JobsQueue,
        ["payload_base64"] = "AP8QgA==",
    });
    await BrowseJobsAsync("browse_queue");
}

async Task PublishToTopicNamedJobsAsync()
{
    await ShowToolAnswerAsync("publish_message", "publish_message", new()
    {
        ["topic"] = JobsQueue,
        ["payload"] = "resize cat.png",
        ["retain"] = true,
    });
    await BrowseJobsAsync("browse_queue");
    await ShowToolAnswerAsync("read_retained_message", "read_retained_message", new() { ["topic"] = JobsQueue });
}

async Task BrowseJobsInPagesOfTwoAsync()
{
    await ShowToolAnswerAsync("browse_queue limit 2", "browse_queue", new()
    {
        ["queue"] = JobsQueue,
        ["limit"] = 2,
    });
    await ShowToolAnswerAsync("browse_queue after 1", "browse_queue", new()
    {
        ["queue"] = JobsQueue,
        ["after_position"] = 1,
        ["limit"] = 2,
    });
}

async Task QueueOneJobAsync(string job)
{
    await ShowToolAnswerAsync("publish_message", "publish_message", new()
    {
        ["queue"] = JobsQueue,
        ["payload"] = job,
    });
}

async Task BrowseJobsAsync(string label)
{
    await ShowToolAnswerAsync(label, "browse_queue", new() { ["queue"] = JobsQueue });
}

async Task ShowToolAnswerAsync(string label, string tool, Dictionary<string, object?> toolArguments)
{
    string answer = await CallOnThisServerAsync(tool, toolArguments);
    Console.WriteLine($"{label}: {answer}");
}

// A surl-mcp call on this server: its structured answer, or the text of a tool error.
async Task<string> CallOnThisServerAsync(string tool, Dictionary<string, object?> toolArguments)
{
    toolArguments["server_id"] = serverId;
    CallToolResult result = await surl.CallToolAsync(tool, toolArguments);
    if (result.IsError is true)
    {
        string errorText = result.Content.OfType<TextContentBlock>().First().Text;
        return "tool error: " + errorText;
    }

    return result.StructuredContent!.Value.GetRawText();
}
