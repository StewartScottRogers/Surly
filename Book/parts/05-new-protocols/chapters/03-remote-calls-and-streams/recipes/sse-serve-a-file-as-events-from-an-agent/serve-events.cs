// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent serves a file of events with surl-mcp, has curl-mcp read them as a client would, and
// checks on the server's side what the client asked for.
// Run: dotnet run serve-events.cs -- <case>
//   serve     serve orders.txt with --sse and read it (the solution)
//   resume    cut the first answer off inside event 2, then read what the client asked for next
//   live      add events to an open stream while a client waits, then end it
//   login     the same stream behind an account, without a login and with one
//   refused   a file whose last event has no blank line after it
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "serve";

// Both hosts may read and write only inside this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

switch (scenario)
{
    case "serve":
        await ServeTheFileAsync();
        return 0;
    case "resume":
        await ResumeAfterACutAsync();
        return 0;
    case "live":
        await AddEventsWhileAClientWaitsAsync();
        return 0;
    case "login":
        await AskForALoginAsync();
        return 0;
    case "refused":
        await ServeAnUnfinishedEventAsync();
        return 0;
    default:
        Console.WriteLine($"unknown case {scenario}");
        return 2;
}

async Task ServeTheFileAsync()
{
    RunningServer server = await StartServerAsync("--sse", "/orders=orders.txt");
    PrintEvents(await RunCurlAsync("-s", "-m", "30", "--sse", $"{server.Url}orders"));
}

async Task ResumeAfterACutAsync()
{
    RunningServer server = await StartServerAsync(
        "--sse", "/orders=orders.txt",
        "--fault", "drop;after-bytes=300;close=graceful;times=1");
    PrintEvents(await RunCurlAsync("-s", "-m", "30", "--sse", $"{server.Url}orders"));

    JsonElement record = await RunEventStreamOperationAsync(server, "read_connections", []);
    foreach (JsonElement connection in record.GetProperty("connections").EnumerateArray())
    {
        string lastEventId = connection.GetProperty("last_event_id").GetString() ?? "none";
        Console.WriteLine($"stream begun, Last-Event-ID {lastEventId}");
    }
}

async Task AddEventsWhileAClientWaitsAsync()
{
    RunningServer server = await StartServerAsync("--seed", "sse:add_stream;path=/live;open=true;retry_ms=100");
    Task<CurlAnswer> watching = RunCurlAsync("-s", "-m", "60", "--sse", $"{server.Url}live");
    await WaitForAReaderAsync(server);

    await RunEventStreamOperationAsync(server, "add_event", new()
    {
        ["path"] = "/live", ["id"] = "1", ["event"] = "notice", ["data"] = "the soup is off",
    });
    await RunEventStreamOperationAsync(server, "end_stream", new() { ["path"] = "/live" });

    PrintEvents(await watching);
}

async Task AskForALoginAsync()
{
    RunningServer server = await StartServerAsync("--sse", "/orders=orders.txt", "--user", "alice:wonder");
    PrintEvents(await RunCurlAsync("-sS", "-f", "-m", "30", "--sse", $"{server.Url}orders"));
    PrintEvents(await RunCurlAsync("-sS", "-f", "-m", "30", "--sse", "--digest", "-u", "alice:wonder", $"{server.Url}orders"));
}

async Task ServeAnUnfinishedEventAsync()
{
    await File.WriteAllTextAsync("unfinished.txt", "id: 1\ndata: placed\n");
    CallToolResult refusal = await CallStartServerAsync("--sse", "/orders=unfinished.txt");
    Console.WriteLine($"tool error {refusal.IsError is true}");
    Console.WriteLine(TextOf(refusal));
}

// The agent's test needs the client to be reading before it adds an event: list_streams counts readers.
async Task WaitForAReaderAsync(RunningServer server)
{
    for (int attempt = 0; attempt < 100; attempt++)
    {
        JsonElement listed = await RunEventStreamOperationAsync(server, "list_streams", []);
        int readerCount = listed.GetProperty("streams")[0].GetProperty("readers").GetInt32();
        if (readerCount > 0)
        {
            return;
        }

        await Task.Delay(200);
    }

    throw new TimeoutException("no client read the stream");
}

async Task<RunningServer> StartServerAsync(params string[] surlArguments)
{
    CallToolResult started = await CallStartServerAsync(surlArguments);
    JsonElement server = started.StructuredContent!.Value;
    return new RunningServer(
        server.GetProperty("server_id").GetString()!,
        server.GetProperty("bound_urls")[0].GetString()!);
}

async Task<CallToolResult> CallStartServerAsync(params string[] surlArguments) =>
    await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["arguments"] = surlArguments,
    });

// run_store_operation runs one operation of a running server's store; events are in the store named sse.
async Task<JsonElement> RunEventStreamOperationAsync(RunningServer server, string operation, Dictionary<string, object?> arguments)
{
    CallToolResult result = await surl.CallToolAsync("run_store_operation", new Dictionary<string, object?>
    {
        ["server_id"] = server.Id,
        ["store"] = "sse",
        ["operation"] = operation,
        ["arguments"] = arguments,
    });
    return result.StructuredContent!.Value.GetProperty("result");
}

// curl-mcp's curl tool takes curl's own command line and answers when curl has ended.
async Task<CurlAnswer> RunCurlAsync(params string[] commandLine)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    using JsonDocument answer = JsonDocument.Parse(TextOf(result));
    return new CurlAnswer(
        answer.RootElement.GetProperty("exitCode").GetInt32(),
        answer.RootElement.GetProperty("standardOutput").GetProperty("content").GetString()!);
}

// curl --sse writes each event as event, id and data lines, then an empty line.
static void PrintEvents(CurlAnswer answer)
{
    Console.WriteLine($"curl exit code {answer.ExitCode}");
    foreach (string eventText in answer.StandardOutput.Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
    {
        Console.WriteLine(eventText.Replace("\n", " | "));
    }
}

static async Task<McpClient> StartHostAsync(string command, string rootVariable, string rootFolder)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    };
    return await McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

static string TextOf(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;

record RunningServer(string Id, string Url);

record CurlAnswer(int ExitCode, string StandardOutput);
