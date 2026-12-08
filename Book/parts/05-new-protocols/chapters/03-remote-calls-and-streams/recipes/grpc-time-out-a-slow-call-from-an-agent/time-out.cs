// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent gives gRPC calls a time limit: surl-mcp starts a server that can hold a reply back, curl-mcp calls it
// with -m and the program reads the tool's answer. Run: dotnet run time-out.cs -- MODE
//   gives-up         a call held back 3 s, a limit of 1 s
//   within-limit     a call held back 200 ms under a limit of 10 s
//   how-long         how long the tool call took
//   server-deadline  a grpc-timeout header of 300m
//   stream-deadline  a stream cut by a 1S grpc-timeout
//   either           -m 1 with nothing to keep it on the client
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const int CurlTimedOut = 28;
const int CurlHttpReturnedError = 22;

string mode = args.Length > 0 ? args[0] : "gives-up";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// A gRPC server on a free port. It serves surl.test.Echo, and takes anonymous callers.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "grpc://127.0.0.1:0" },
    ["arguments"] = new[] { "--allow-anonymous" },
});
if (started.IsError == true)
{
    Console.WriteLine(started.Content.OfType<TextContentBlock>().Single().Text);
    return 3;
}

string serverUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
string echoServiceUrl = serverUrl + "surl.test.Echo/";

// -m also goes to the server as grpc-timeout; an empty -H grpc-timeout: keeps it off the wire, so only curl stops.
string[] keepTheLimitOnTheClient = ["-H", "grpc-timeout:"];
string slowEchoRequest = """{"message":"x","delayMilliseconds":3000}""";

switch (mode)
{
    case "gives-up":
        await PrintTheCallAsync("Echo", slowEchoRequest, ["-m", "1", .. keepTheLimitOnTheClient]);
        break;
    case "within-limit":
        await PrintTheCallAsync("Echo", """{"message":"x","delayMilliseconds":200}""", ["-m", "10"]);
        break;
    case "how-long":
        await TimeTheToolCallAsync();
        break;
    case "server-deadline":
        await PrintTheCallAsync("Echo", slowEchoRequest, ["-m", "10", "-H", "grpc-timeout: 300m"]);
        break;
    case "stream-deadline":
        await CutAStreamWithTheServerDeadlineAsync();
        break;
    case "either":
        await LetTheTwoTimersRaceAsync();
        break;
    default:
        Console.Error.WriteLine($"unknown mode {mode}");
        return 2;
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

async Task PrintTheCallAsync(string method, string request, string[] extraArguments)
{
    GrpcCallOutcome outcome = await CallWithCurlAsync(method, request, extraArguments);
    Console.WriteLine(outcome.Summary);
}

async Task TimeTheToolCallAsync()
{
    // The first call in a process is not a fair measure of anything; make one before timing.
    await CallWithCurlAsync("Echo", """{"message":"warm-up"}""", []);
    Stopwatch clock = Stopwatch.StartNew();
    await CallWithCurlAsync("Echo", slowEchoRequest, ["-m", "1", .. keepTheLimitOnTheClient]);
    double secondsTaken = clock.Elapsed.TotalSeconds;
    bool endedAtTheLimit = secondsTaken is >= 1 and < 3;
    if (endedAtTheLimit)
    {
        Console.WriteLine("the tool call took between 1 and 3 s");
        return;
    }

    Console.WriteLine($"the tool call took {secondsTaken:F1} s");
}

async Task CutAStreamWithTheServerDeadlineAsync()
{
    GrpcCallOutcome outcome = await CallWithCurlAsync("Expand", """{"message":"s","count":10,"delayMilliseconds":300}""", ["-m", "10", "-H", "grpc-timeout: 1S"]);
    bool wasCutPartWay = outcome.ReplyCount is > 0 and < 10;
    string replyCountShown = wasCutPartWay ? "some" : outcome.ReplyCount.ToString();
    string grpcStatus = Regex.Match(outcome.Summary, "grpc-status.*").Value;
    Console.WriteLine($"{replyCountShown} of 10 replies, curl exit {outcome.ExitCode}, {grpcStatus}");
}

// curl also sends -m to the server as grpc-timeout, so the two timers race: curl gives up, exit 28, or the
// server ends the call DEADLINE_EXCEEDED, exit 22. Which comes first is not for a test to depend on.
async Task LetTheTwoTimersRaceAsync()
{
    GrpcCallOutcome outcome = await CallWithCurlAsync("Echo", slowEchoRequest, ["-m", "1"]);
    bool didTheServerDeadlinePass = outcome.ExitCode == CurlHttpReturnedError
        && outcome.Summary.Contains("DEADLINE_EXCEEDED");
    if (outcome.ExitCode == CurlTimedOut)
    {
        Console.WriteLine("ended at the limit: curl timed out");
        return;
    }

    if (didTheServerDeadlinePass)
    {
        Console.WriteLine("ended at the limit: the server's deadline");
        return;
    }

    Console.WriteLine($"did not end at the limit: {outcome.Summary}");
}

// The curl tool runs curl's own arguments, as the console would; the request is JSON given with -d, and the
// types come from the server's reflection. A call curl gives up on, or that ends in a status other than OK, is a
// tool error with curl's exit code; the answer carries the output and the error text.
async Task<GrpcCallOutcome> CallWithCurlAsync(string method, string request, string[] extraArguments)
{
    string[] curlArguments = ["-sS", .. extraArguments, "-d", request, echoServiceUrl + method];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?>
    {
        ["args"] = curlArguments,
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    JsonElement curlAnswer = answer.RootElement;
    int exitCode = curlAnswer.GetProperty("exitCode").GetInt32();
    string output = curlAnswer.GetProperty("standardOutput").GetProperty("content").GetString()!.Trim();
    string outputOnOneLine = Regex.Replace(output, @"\s+", " ");
    string errorText = curlAnswer.GetProperty("standardError").GetProperty("content").GetString()!.Trim();
    string toolError = result.IsError == true ? "yes" : "no";
    string outcome = DescribeTheOutcome(errorText, exitCode);
    string outcomeShown = outcome == "" ? "" : $", {outcome}";
    string summary = $"curl exit {exitCode}, tool error {toolError}, output [{outputOnOneLine}]{outcomeShown}";
    int replyCount = Regex.Matches(outputOnOneLine, "\"message\"").Count;
    return new GrpcCallOutcome(summary, replyCount, exitCode);
}

static string DescribeTheOutcome(string errorText, int exitCode)
{
    Match status = Regex.Match(errorText, @"grpc-status.*");
    if (status.Success)
    {
        return status.Value.Trim();
    }

    if (exitCode == CurlTimedOut)
    {
        return "timed out";
    }

    return "";
}

record GrpcCallOutcome(string Summary, int ReplyCount, int ExitCode);
