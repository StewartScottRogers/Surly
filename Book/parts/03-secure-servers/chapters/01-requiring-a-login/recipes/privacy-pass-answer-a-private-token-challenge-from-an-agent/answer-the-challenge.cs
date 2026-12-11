// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent fetches a file from an origin that answers 401 with a Privacy Pass challenge, through
// curl-mcp's curl tool with --privacy-pass naming the issuer that vouches for it. The origin and
// the issuer are privacy-pass-stand-in.py, on the two ports given; the origin passes the requests
// it lets through to a surl server the agent starts through surl-mcp, whose address the agent
// writes into upstream.txt.
// Run: dotnet run answer-the-challenge.cs -- <case> <origin port> <issuer port>
//   fetch          fetch the file with a token from the issuer (the solution)
//   challenge      the origin's and the issuer's logs of one fetch
//   surl-saw       what surl-mcp's get_exchanges shows surl received in one fetch
//   token          what the origin read in the token
//   discover       --privacy-pass naming the issuer's origin, not its request URL
//   verbose        what -v shows of the fetch, in standardError
//   two-urls       two URLs in one curl call
//   open           a path the origin serves with no challenge
//   without        the same fetch without --privacy-pass
//   refusing       an issuer that answers 403
//   forging        an issuer that answers random bytes
//   not-a-url      --privacy-pass with a value that is not a URL
//   transfer       curl-mcp's transfer tool, which has no Privacy Pass field
#:package ModelContextProtocol.Core@2.4.0

using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];
string originUrl = $"http://127.0.0.1:{args[1]}";
string issuerUrl = $"http://127.0.0.1:{args[2]}";
string tokenRequestUrl = $"{issuerUrl}/token-request";
string fileUrl = $"{originUrl}/hello.txt";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// The surl server behind the origin, holding one file in memory.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["hello.txt"] = "hello from surl\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string surlUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;
File.WriteAllText("upstream.txt", surlUrl + "\n");

// Empty both logs, so each scenario sees only its own requests.
await ReadStandInAsync($"{originUrl}/gate/log");
await ReadStandInAsync($"{issuerUrl}/issuer/log");

switch (scenario)
{
    case "fetch":
        PrintAnswer(await FetchAsync(tokenRequestUrl, fileUrl));
        break;
    case "challenge":
        await FetchAsync(tokenRequestUrl, fileUrl);
        Console.Write(await ReadStandInAsync($"{originUrl}/gate/log"));
        Console.Write(await ReadStandInAsync($"{issuerUrl}/issuer/log"));
        break;
    case "surl-saw":
        await FetchAsync(tokenRequestUrl, fileUrl);
        await ShowWhatSurlReceivedAsync();
        break;
    case "token":
        await FetchAsync(tokenRequestUrl, fileUrl);
        Console.Write(await ReadStandInAsync($"{originUrl}/gate/token"));
        break;
    case "discover":
        PrintAnswer(await FetchAsync($"{issuerUrl}/", fileUrl));
        Console.Write(await ReadStandInAsync($"{issuerUrl}/issuer/log"));
        break;
    case "verbose":
        await ShowVerboseLinesAsync();
        break;
    case "two-urls":
        PrintAnswer(await FetchAsync(tokenRequestUrl, fileUrl, fileUrl));
        Console.Write(await ReadStandInAsync($"{originUrl}/gate/log"));
        Console.Write(await ReadStandInAsync($"{issuerUrl}/issuer/log"));
        break;
    case "open":
        PrintAnswer(await FetchAsync(tokenRequestUrl, $"{originUrl}/open/hello.txt"));
        Console.Write(await ReadStandInAsync($"{issuerUrl}/issuer/log"));
        break;
    case "without":
        PrintAnswer(await RunCurlAsync(["-sS", "-f", fileUrl]));
        break;
    case "refusing":
        PrintAnswer(await FetchAsync($"{issuerUrl}/refusing", fileUrl));
        break;
    case "forging":
        PrintAnswer(await FetchAsync($"{issuerUrl}/forging", fileUrl));
        break;
    case "not-a-url":
        PrintAnswer(await FetchAsync("issuer", fileUrl));
        break;
    case "transfer":
        await ShowTransferAsync();
        break;
    default:
        Console.WriteLine($"unknown case {scenario}");
        return 2;
}

return 0;

// The call the recipe is about: --privacy-pass naming the issuer, then the URLs to fetch.
async Task<CurlAnswer> FetchAsync(string issuer, params string[] urls)
{
    List<string> commandLine = ["-sS", "--privacy-pass", issuer, .. urls];
    return await RunCurlAsync(commandLine);
}

// get_exchanges lists every request surl received: here only the one the origin let through.
async Task ShowWhatSurlReceivedAsync()
{
    CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
    {
        ["server_id"] = serverId,
    });
    JsonElement exchanges = result.StructuredContent!.Value.GetProperty("exchanges");
    Console.WriteLine($"requests surl received: {exchanges.GetArrayLength()}");
    foreach (JsonElement exchange in exchanges.EnumerateArray())
    {
        string request = ReadRequestText(exchange);
        string requestLine = request.Split("\r\n")[0];
        bool carriesToken = request.Contains("\r\nAuthorization:", StringComparison.OrdinalIgnoreCase);
        Console.WriteLine(requestLine);
        Console.WriteLine($"Authorization field: {YesOrNo(carriesToken)}");
    }
}

static string ReadRequestText(JsonElement exchange)
{
    var request = new StringBuilder();
    IEnumerable<JsonElement> chunksReceived = exchange.GetProperty("chunks")
        .EnumerateArray()
        .Where(chunk => chunk.GetProperty("direction").GetString() == "received");
    foreach (JsonElement chunk in chunksReceived)
    {
        request.Append(chunk.GetProperty("data").GetString());
    }

    return request.ToString();
}

// -v writes both requests to the origin to standardError; the challenge and the token change
// every run, so their lines are shown by shape.
async Task ShowVerboseLinesAsync()
{
    List<string> commandLine = ["-sS", "-v", "-o", "hello.out", "--privacy-pass", tokenRequestUrl, fileUrl];
    CurlAnswer answer = await RunCurlAsync(commandLine);
    Console.WriteLine($"exitCode {answer.ExitCode}");

    IEnumerable<string> linesOfInterest = answer.StandardError
        .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
        .Where(line => line.StartsWith("> GET ")
            || line.StartsWith("> POST ")
            || line.StartsWith("> Authorization:")
            || line.StartsWith("< HTTP/")
            || line.StartsWith("< WWW-Authenticate:"))
        .Select(ShowByShape);
    foreach (string line in linesOfInterest)
    {
        Console.WriteLine(line);
    }
}

static string ShowByShape(string verboseLine)
{
    const string Base64Url = "[A-Za-z0-9_-]+";
    if (Regex.IsMatch(verboseLine, $"^> Authorization: PrivateToken token=\"{Base64Url}\"$"))
    {
        return "> Authorization: PrivateToken token=\"(a token)\"";
    }

    if (Regex.IsMatch(verboseLine, $"^< WWW-Authenticate: PrivateToken challenge=\"{Base64Url}\", token-key=\"{Base64Url}\"$"))
    {
        return "< WWW-Authenticate: PrivateToken challenge=\"(a challenge)\", token-key=\"(the issuer's key)\"";
    }

    return verboseLine;
}

// transfer has no Privacy Pass field: the origin's 401 and its challenge come back as an answer.
async Task ShowTransferAsync()
{
    CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?>
    {
        ["url"] = fileUrl,
    });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    if (!answer.RootElement.TryGetProperty("statusCode", out JsonElement statusCode))
    {
        Console.WriteLine($"tool error {YesOrNo(result.IsError is true)}: {answerText}");
        return;
    }

    IEnumerable<string> challenges = answer.RootElement
        .GetProperty("headers")
        .EnumerateArray()
        .Where(header => header.GetProperty("name").GetString()!.Equals("WWW-Authenticate", StringComparison.OrdinalIgnoreCase))
        .Select(header => ShowChallengeByShape(header.GetProperty("value").GetString()!));
    Console.WriteLine($"{statusCode.GetInt32()}, tool error {YesOrNo(result.IsError is true)}");
    foreach (string challenge in challenges)
    {
        Console.WriteLine(challenge);
    }
}

// The same shape as -v shows, without the "< " that marks a received line.
static string ShowChallengeByShape(string challengeValue)
{
    const string ReceivedMark = "< ";
    string verboseLine = $"{ReceivedMark}WWW-Authenticate: {challengeValue}";
    return ShowByShape(verboseLine).Substring(ReceivedMark.Length);
}

// The stand-in's own addresses, through the curl tool: its logs and what the last token held.
async Task<string> ReadStandInAsync(string url)
{
    CurlAnswer answer = await RunCurlAsync(["-s", url]);
    return answer.StandardOutput;
}

static void PrintAnswer(CurlAnswer answer)
{
    if (answer.ExitCode is null)
    {
        Console.WriteLine($"curl not run, tool error {YesOrNo(answer.IsError)}, failure {answer.FailureKind}");
        Console.WriteLine(answer.FailureText);
        return;
    }

    Console.WriteLine($"exitCode {answer.ExitCode}, tool error {YesOrNo(answer.IsError)}");
    Console.Write(answer.StandardOutput);
    foreach (string errorLine in answer.StandardError.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
    {
        Console.WriteLine($"standardError: {errorLine}");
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

// curl-mcp's curl tool takes curl's own command line and answers exitCode, standardOutput and
// standardError; a nonzero exit code is a tool error. A call refused before curl runs answers
// no exit code, only failure, with its kind and text.
async Task<CurlAnswer> RunCurlAsync(List<string> commandLine)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    using JsonDocument answer = JsonDocument.Parse(answerText);
    JsonElement root = answer.RootElement;
    JsonElement exitCode = root.GetProperty("exitCode");
    bool hasFailure = root.TryGetProperty("failure", out JsonElement failure) && failure.ValueKind == JsonValueKind.Object;
    return new CurlAnswer(
        exitCode.ValueKind == JsonValueKind.Number ? exitCode.GetInt32() : null,
        ReadStreamText(root, "standardOutput"),
        ReadStreamText(root, "standardError"),
        result.IsError is true,
        hasFailure ? failure.GetProperty("kind").GetString() : null,
        hasFailure ? failure.GetProperty("text").GetString() : null);
}

static string ReadStreamText(JsonElement root, string streamName) =>
    root.TryGetProperty(streamName, out JsonElement stream) && stream.ValueKind == JsonValueKind.Object
        ? stream.GetProperty("content").GetString() ?? ""
        : "";

static string YesOrNo(bool isTrue) => isTrue ? "yes" : "no";

record CurlAnswer(int? ExitCode, string StandardOutput, string StandardError, bool IsError, string? FailureKind, string? FailureText);
