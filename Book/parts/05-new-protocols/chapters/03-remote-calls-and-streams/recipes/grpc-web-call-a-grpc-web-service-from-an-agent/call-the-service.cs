// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent calls a gRPC-Web service through curl-mcp's curl tool with --grpc-web, reads the reply
// message, and reports the grpc-status and message when a call fails. The service is
// grpc-web-server.py on the port given; surl-mcp's start_server shows surl's gRPC server asking for a login.
// Run: dotnet run call-the-service.cs -- <case> <port of grpc-web-server.py>
//   call-the-service  call SayHello for Ada, then with no name, which the service refuses (the solution)
//   unknown-method    call Wave, which the service answers trailers-only with grpc-status 12
//   what-is-sent      send the call to /echo/Request, which answers with what it got
//   no-status         read a reply that has no grpc-status anywhere
//   surl              send the call to the gRPC server surl-mcp started
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];
int servicePort = int.Parse(args[1]);
string serviceUrl = $"http://127.0.0.1:{servicePort}";
string sayHelloUrl = serviceUrl + "/greet.v1.Greeter/SayHello";

// curl-mcp may read and write only inside this folder, which CURL_MCP_ROOT names; ada.bin is made here.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

switch (scenario)
{
    case "call-the-service":
        await CallAndReportAsync(curl, ["-sS", "--grpc-web", "--data-binary", "@ada.bin", sayHelloUrl]);
        await CallAndReportAsync(curl, ["-sS", "--grpc-web", sayHelloUrl]);
        break;
    case "unknown-method":
        await CallAndReportAsync(curl, ["-sS", "--grpc-web", serviceUrl + "/greet.v1.Greeter/Wave"]);
        break;
    case "what-is-sent":
        CurlAnswer echoed = await RunCurlAsync(curl, ["-sS", "--grpc-web", "--data-binary", "@ada.bin", serviceUrl + "/echo/Request"]);
        PrintExit(echoed);
        Console.WriteLine($"the service saw: {Encoding.UTF8.GetString(ReadReplyMessage(echoed.StandardOutput)).TrimEnd()}");
        break;
    case "no-status":
        await CallAndReportAsync(curl, ["-sS", "--grpc-web", serviceUrl + "/broken/NoStatus"]);
        break;
    case "surl":
        await CallSurlAsync(curl, workingFolder);
        break;
    default:
        Console.WriteLine($"unknown case {scenario}");
        return 2;
}

return 0;

// curl writes the reply message without its frame and fails the call when grpc-status is not 0, so the
// agent reads the greeting on success and the status and message from standardError on failure.
static async Task CallAndReportAsync(McpClient curl, List<string> commandLine)
{
    CurlAnswer answer = await RunCurlAsync(curl, commandLine);
    PrintExit(answer);

    if (answer.IsError)
    {
        Console.WriteLine(DescribeFailure(answer.StandardError));
        return;
    }

    Console.WriteLine($"greeting: {ReadGreeting(ReadReplyMessage(answer.StandardOutput))}");
}

// curl names the status and the percent-decoded message on standardError:
// "curl: (22) --grpc-web: the call failed with grpc-status 3: name is required".
static string DescribeFailure(string standardError)
{
    Match status = Regex.Match(standardError, @"grpc-status (\d+): (.*)");
    if (status.Success)
    {
        return $"call failed: grpc-status {status.Groups[1].Value}, message \"{status.Groups[2].Value.Trim()}\"";
    }

    string firstErrorLine = SplitLines(standardError).FirstOrDefault() ?? "";
    return $"call failed without a grpc-status: {firstErrorLine}";
}

// The reply message is protobuf: field 1 (tag 0A), a one-byte length, then the greeting's bytes.
static string ReadGreeting(byte[] replyMessage)
{
    bool isGreetingField = replyMessage.Length >= 2 && replyMessage[0] == 0x0A && replyMessage[1] == replyMessage.Length - 2;
    if (!isGreetingField)
    {
        return $"(not a greeting: {Convert.ToHexString(replyMessage)})";
    }

    return Encoding.UTF8.GetString(replyMessage, 2, replyMessage.Length - 2);
}

// surl's gRPC server refuses the gRPC-Web content type with a gRPC reply, not a gRPC-Web one, so curl
// exits 0 with an empty body; -i puts the response header fields in standardOutput, where the status is.
static async Task CallSurlAsync(McpClient curl, string workingFolder)
{
    await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "grpc://127.0.0.1:0" },
    });
    string boundUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;
    string surlSayHelloUrl = Regex.Replace(boundUrl, "^grpc://", "http://") + "greet.v1.Greeter/SayHello";

    CurlAnswer answer = await RunCurlAsync(curl,
        ["-sS", "-i", "--http2-prior-knowledge", "--grpc-web", "--data-binary", "@ada.bin", surlSayHelloUrl]);
    PrintExit(answer);

    string[] fieldsTheAgentReads = ["content-type:", "grpc-status:", "grpc-message:"];
    string headerFields = Encoding.UTF8.GetString(ReadReplyMessage(answer.StandardOutput));
    IEnumerable<string> statusFieldLines = SplitLines(headerFields)
        .Where(line => fieldsTheAgentReads.Any(field => line.StartsWith(field, StringComparison.OrdinalIgnoreCase)));
    foreach (string fieldLine in statusFieldLines)
    {
        Console.WriteLine($"header field: {fieldLine}");
    }
}

static void PrintExit(CurlAnswer answer) =>
    Console.WriteLine($"exitCode {answer.ExitCode}, tool error {YesOrNo(answer.IsError)}");

// standardOutput holds bytes; the tool marks it isBase64 when they are not text.
static byte[] ReadReplyMessage(JsonElement standardOutput)
{
    string content = standardOutput.GetProperty("content").GetString() ?? "";
    bool isBase64 = standardOutput.GetProperty("isBase64").GetBoolean();
    return isBase64 ? Convert.FromBase64String(content) : Encoding.UTF8.GetBytes(content);
}

static string[] SplitLines(string text) => text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);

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

// curl-mcp's curl tool takes curl's own command line and answers exitCode, standardOutput and
// standardError; a nonzero exit code makes the call a tool error.
static async Task<CurlAnswer> RunCurlAsync(McpClient curl, List<string> commandLine)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    JsonElement root = answer.RootElement;
    return new CurlAnswer(
        root.GetProperty("exitCode").GetInt32(),
        root.GetProperty("standardOutput").Clone(),
        root.GetProperty("standardError").GetProperty("content").GetString() ?? "",
        result.IsError is true);
}

static string YesOrNo(bool isTrue) => isTrue ? "yes" : "no";

record CurlAnswer(int ExitCode, JsonElement StandardOutput, string StandardError, bool IsError);
