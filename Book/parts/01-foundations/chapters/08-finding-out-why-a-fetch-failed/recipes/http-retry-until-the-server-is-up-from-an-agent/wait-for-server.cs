// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent's first transfer is refused because no server is up; it starts one with surl-mcp on
// that port and retries, a bounded number of times. Run: dotnet run wait-for-server.cs -- <case> [tries]
//   start   start the server after the first refusal (the default)
//   never   never start it, and give up after the tries
//   curl    the curl tool with --retry 5 --retry-connrefused --retry-delay 1, the server started
//           two seconds into it
//   alone   the curl tool with --retry 5 --retry-delay 1 only, and no server
//   tries   how many transfers the agent may make in all (3 if not given)
#:package ModelContextProtocol.Core@2.4.0

using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const int CouldntConnectExitCode = 7;

string scenario = args.Length > 0 ? args[0] : "start";
int maximumTransfers = args.Length > 1 ? int.Parse(args[1]) : 3;

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The URL the agent was told to fetch: a free port, where nothing listens yet.
int port = FindFreePort();
string fileUrl = $"http://127.0.0.1:{port}/hello.txt";

if (scenario == "alone")
{
    // Without --retry-connrefused, and with nothing ever listening.
    await RunCurlToolAsync(curl, "-s", "--retry", "5", "--retry-delay", "1", "-w", "%{num_retries}\n", fileUrl);
    return 0;
}

if (scenario == "curl")
{
    // The curl tool runs a curl command line in-process, retrying on its own while the agent starts the server.
    Task curlRetrying = RunCurlToolAsync(curl, "-s", "--retry", "5", "--retry-connrefused", "--retry-delay", "1", "-w", "%{num_retries}\n", fileUrl);
    await Task.Delay(TimeSpan.FromSeconds(2));
    await StartServerAsync(surl, port);
    await curlRetrying;
    return 0;
}

for (int attempt = 1; attempt <= maximumTransfers; attempt++)
{
    TransferOutcome outcome = await TransferAsync(curl, fileUrl, attempt);
    if (outcome is TransferOutcome.Fetched)
    {
        return 0;
    }

    if (outcome is TransferOutcome.FailedOtherwise)
    {
        return 1;   // not a refused connection: starting a server would not help
    }

    bool shouldStartServerNow = attempt == 1 && scenario == "start";
    if (shouldStartServerNow)
    {
        // Refused: nothing listens there. Start the server on that very port.
        await StartServerAsync(surl, port);
        continue;
    }

    bool hasTransfersLeft = attempt < maximumTransfers;
    if (hasTransfersLeft)
    {
        await Task.Delay(TimeSpan.FromSeconds(1));
    }
}

Console.WriteLine($"gave up after {maximumTransfers} transfers");
return CouldntConnectExitCode;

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

// A port the system has just handed out and nothing holds.
static int FindFreePort()
{
    var probe = new TcpListener(IPAddress.Loopback, 0);
    probe.Start();
    int port = ((IPEndPoint)probe.LocalEndpoint).Port;
    probe.Stop();
    return port;
}

// transfer answers in text, as JSON: a status, or a failure carrying curl's exit code.
static async Task<TransferOutcome> TransferAsync(McpClient curl, string fileUrl, int attempt)
{
    var transferArguments = new Dictionary<string, object?> { ["url"] = fileUrl };
    CallToolResult fetched = await curl.CallToolAsync("transfer", transferArguments);
    JsonElement answer = ReadJsonAnswer(fetched);
    JsonElement failure = answer.GetProperty("failure");

    if (failure.ValueKind is JsonValueKind.Null)
    {
        string body = answer.GetProperty("body").GetProperty("content").GetString()!;
        Console.Write($"transfer {attempt}: {answer.GetProperty("statusCode")}, {body}");
        return TransferOutcome.Fetched;
    }

    JsonElement exitCode = failure.GetProperty("exitCode");
    bool isToolError = fetched.IsError == true;
    Console.WriteLine($"transfer {attempt}: curl exit {exitCode}, tool error: {(isToolError ? "yes" : "no")}");

    bool wasRefused = exitCode.GetInt32() == CouldntConnectExitCode;
    return wasRefused ? TransferOutcome.Refused : TransferOutcome.FailedOtherwise;
}

// The curl tool answers the command line's exit code and what it wrote, as JSON in text.
static async Task RunCurlToolAsync(McpClient curl, params string[] commandLine)
{
    var curlArguments = new Dictionary<string, object?> { ["args"] = commandLine };
    CallToolResult result = await curl.CallToolAsync("curl", curlArguments);
    JsonElement answer = ReadJsonAnswer(result);

    string standardOutput = answer.GetProperty("standardOutput").GetProperty("content").GetString()!;
    string retryCounts = standardOutput
        .Replace("\r", "")
        .Replace("\n", " | ")
        .TrimEnd(' ', '|');
    Console.WriteLine($"curl: exit {answer.GetProperty("exitCode")}, {retryCounts} retries");
}

// start_server on the agreed port, with the file in memory; it answers the URL it bound.
static async Task StartServerAsync(McpClient surl, int port)
{
    string agreedUrl = $"http://127.0.0.1:{port}";
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { agreedUrl },
        ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
    });

    string boundUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
    bool isOnAgreedPort = boundUrl == $"{agreedUrl}/";
    string whereItBound = isOnAgreedPort ? "the same port" : boundUrl;
    bool isToolError = started.IsError == true;
    Console.WriteLine($"start_server: {whereItBound}, tool error: {(isToolError ? "yes" : "no")}");
}

static JsonElement ReadJsonAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement;
}

enum TransferOutcome
{
    Fetched,
    Refused,
    FailedOtherwise,
}
