// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent makes a gRPC server fail calls with chosen statuses: surl-mcp starts the server, curl-mcp calls
// it and reports the status. Run: dotnet run fail-a-call.cs -- <case>
//   solution      a call that asks for NOT_FOUND with a message
//   statuses      INVALID_ARGUMENT, and UNAVAILABLE with no message
//   zero          status 0, which is a success
//   message       a message with a percent sign, and a status number that is not one
//   part-way      a stream that fails after its replies
//   deadlines     a status the server chooses, and a client that stops waiting
#:package ModelContextProtocol.Core@2.4.0

using System.Text.RegularExpressions;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const int CurlTimedOut = 28;

string scenario = args.Length > 0 ? args[0] : "solution";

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
string echoServiceUrl = serverUrl + "surl.test.Echo/";

switch (scenario)
{
    case "solution":
        await CallAndReportAsync("Echo", """{"message":"order 7","statusCode":5,"statusMessage":"no such order"}""");
        break;
    case "statuses":
        await CallAndReportAsync("Echo", """{"statusCode":3,"statusMessage":"quantity must be positive"}""");
        await CallAndReportAsync("Echo", """{"statusCode":14}""");
        break;
    case "zero":
        await CallAndReportAsync("Echo", """{"message":"order 7","statusCode":0}""");
        break;
    case "message":
        await CallAndReportAsync("Echo", """{"statusCode":9,"statusMessage":"disk 100% full"}""");
        await CallAndReportAsync("Echo", """{"statusCode":99,"statusMessage":"odd"}""");
        break;
    case "part-way":
        await CallAndReportAsync("Expand", """{"message":"s","count":3,"statusCode":13,"statusMessage":"boom"}""");
        break;
    case "deadlines":
        await CallAndReportAsync("Echo", """{"statusCode":4}""");
        // -m also goes to the server as grpc-timeout, and surl ends the call DEADLINE_EXCEEDED when it passes,
        // in a race with curl's own timer. An empty -H grpc-timeout: keeps it off the wire, so only curl stops.
        await CallAndReportAsync("Echo", """{"message":"x","delayMilliseconds":3000}""", "-m", "1", "-H", "grpc-timeout:");
        break;
    default:
        Console.Error.WriteLine($"unknown case {scenario}");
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

// The curl tool runs curl's own arguments, as the console would; the request is JSON given with -d, and the
// types come from the server's reflection. -sS keeps the progress meter out and the error message in. A
// call that ends in a status other than OK, or that curl gives up on, is a tool error with curl's exit code.
async Task CallAndReportAsync(string method, string request, params string[] extraArguments)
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
    Console.WriteLine($"curl exit {exitCode}, tool error {toolError}, output [{outputOnOneLine}]{outcomeShown}");
}

// The status is on the error's first line: "curl: (22) grpc-status 5 (NOT_FOUND): no such order".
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

    return errorText;
}
