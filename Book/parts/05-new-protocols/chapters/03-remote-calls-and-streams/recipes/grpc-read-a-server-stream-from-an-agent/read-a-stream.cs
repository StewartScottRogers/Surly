// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent reads a server-streaming gRPC method: surl-mcp starts the server, curl-mcp calls Expand and the program
// reads the replies from the tool's answer. Run: dotnet run read-a-stream.cs -- MODE
//   stream      Expand with a count of 3
//   empty       a count of 0, and no count
//   limit       a count above 1000
//   arrival     each reply held back 300 ms, read for one second
//   part-way    a stream that ends in a status after its replies
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args.Length > 0 ? args[0] : "stream";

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
string serverUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
string expandMethodUrl = serverUrl + "surl.test.Echo/Expand";

switch (mode)
{
    case "stream":
        await PrintTheCallAsync("""{"message":"s","count":3}""");
        break;
    case "empty":
        await PrintTheCallAsync("""{"message":"s","count":0}""");
        await PrintTheCallAsync("""{"message":"s"}""");
        break;
    case "limit":
        await PrintTheCallAsync("""{"message":"s","count":1001}""");
        break;
    case "part-way":
        await PrintTheCallAsync("""{"message":"s","count":3,"statusCode":13,"statusMessage":"boom"}""");
        break;
    case "arrival":
        await ReadForOneSecondAsync();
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

async Task PrintTheCallAsync(string request)
{
    StreamCallOutcome outcome = await CallExpandAsync(request);
    Console.WriteLine(outcome.Summary);
}

async Task ReadForOneSecondAsync()
{
    // -m also goes to the server as grpc-timeout; an empty -H grpc-timeout: keeps it off, so only curl stops.
    StreamCallOutcome outcome = await CallExpandAsync("""{"message":"s","count":10,"delayMilliseconds":300}""", "-m", "1", "-H", "grpc-timeout:");
    bool wasCutPartWay = outcome.ReplyCount is > 0 and < 10;
    string replyCountShown = wasCutPartWay ? "some" : outcome.ReplyCount.ToString();
    Console.WriteLine($"curl exit {outcome.ExitCode}, {replyCountShown} of 10 replies");
}

// The curl tool runs curl's own arguments, as the console would; the request is JSON given with -d, and the
// types come from the server's reflection. The answer carries the replies, the exit code and curl's error.
async Task<StreamCallOutcome> CallExpandAsync(string request, params string[] extraArguments)
{
    string[] curlArguments = ["-sS", .. extraArguments, "-d", request, expandMethodUrl];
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
    int replyCount = Regex.Matches(outputOnOneLine, "\"message\"").Count;
    string summary = $"exit {exitCode}, output [{outputOnOneLine}]{GrpcStatusIn(errorText)}";
    return new StreamCallOutcome(summary, replyCount, exitCode);
}

// curl names the status the stream ended with on standard error, from "grpc-status" to the end of the line.
static string GrpcStatusIn(string errorText)
{
    Match status = Regex.Match(errorText, @"grpc-status.*");
    if (!status.Success)
    {
        return "";
    }

    return ", " + status.Value.Trim();
}

record StreamCallOutcome(string Summary, int ReplyCount, int ExitCode);
