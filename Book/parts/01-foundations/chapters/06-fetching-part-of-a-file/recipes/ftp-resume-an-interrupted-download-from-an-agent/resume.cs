// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent resumes a partial FTP download with curl-mcp and reads from surl-mcp the REST the server saw,
// over the official MCP SDK.
// Run: dotnet run resume.cs [-- fresh|restart|offset|wrong|verbose]
//   (no argument) a partial copy of 65,536 bytes is resumed with -C -
//   fresh         no local file at all
//   restart       the same partial copy, fetched again without -C
//   offset        -C 100000, whatever is on disk
//   wrong         a partial copy of 65,536 other bytes
//   verbose       the resume with -v, to read the REST from the client's side
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

const string LocalFileName = "update.iso";
const int CutOffLength = 65_536;
const int ExplicitOffset = 100_000;

string scenario = args.Length > 0 ? args[0] : "resume";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

string image = MakeImage();
(string serverId, string serverUrl) = await StartFtpServerAsync(surl, image);

PreparePartialCopy(scenario, image);

string[] curlArguments =
[
    "-s",
    .. ChooseResumeOptions(scenario),
    "-o", LocalFileName,
    "-w", "%{size_download}",
    serverUrl + "update.iso",
];
CurlOutcome outcome = await RunCurlAsync(curl, curlArguments);

// The commands the server received and the 350 it sent, from the one exchange.
JsonElement record = await WaitForRecordAsync(surl, serverId, EndsWithReply);
List<JsonElement> chunks = record
    .GetProperty("exchanges")
    .EnumerateArray()
    .Last()
    .GetProperty("chunks")
    .EnumerateArray()
    .ToList();
string[] commandsReceived = chunks
    .Where(chunk => DirectionOf(chunk) == "received")
    .Select(chunk => chunk.GetProperty("data").GetString()!.TrimEnd('\r', '\n'))
    .ToArray();
IEnumerable<string> repliesSent = chunks
    .Where(chunk => DirectionOf(chunk) == "sent")
    .Select(chunk => chunk.GetProperty("data").GetString()!);
string everythingSent = string.Concat(repliesSent);

string localCopy = File.ReadAllText(LocalFileName);
string expectedCopy = scenario == "offset" ? image[ExplicitOffset..] : image;
bool isIdentical = localCopy == expectedCopy;
Console.WriteLine($"{scenario}: exit {outcome.ExitCode}, {outcome.StandardOutput} bytes fetched");
Console.WriteLine($"{LocalFileName}: {localCopy.Length} bytes, {DescribeComparison(isIdentical, scenario)}");

IEnumerable<string> transferCommands = commandsReceived
    .Where(line => line.StartsWith("REST ") || line.StartsWith("RETR "));
Console.WriteLine($"server received: {string.Join(", ", transferCommands)}");

string restartReply = everythingSent.Split("\r\n").FirstOrDefault(line => line.StartsWith("350")) ?? "no 350";
Console.WriteLine($"server answered: {restartReply}");

if (scenario == "verbose")
{
    Console.WriteLine(FindRestInClientRecord(outcome.StandardError));
}

return isIdentical ? 0 : 1;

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

// The image: 200,000 characters of numbered lines, text so that it travels as a string.
static string MakeImage()
{
    IEnumerable<string> numberedLines = Enumerable
        .Range(0, 20_000)
        .Select(i => $"line {i:D5}\n");
    return string.Concat(numberedLines)[..200_000];
}

static async Task<(string ServerId, string ServerUrl)> StartFtpServerAsync(McpClient surl, string image)
{
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "ftp://127.0.0.1:0" },
        ["arguments"] = new[] { "--allow-anonymous" },
        ["files"] = new Dictionary<string, string> { ["update.iso"] = image },
    });
    JsonElement server = started.StructuredContent!.Value;
    string serverId = server.GetProperty("server_id").GetString()!;
    string serverUrl = server.GetProperty("bound_urls")[0].GetString()!;
    return (serverId, serverUrl);
}

// What a download cut off at 65,536 bytes leaves in the agent's root, or what this run starts from.
static void PreparePartialCopy(string scenario, string image)
{
    File.Delete(LocalFileName);

    bool startsWithoutPartialCopy = scenario is "fresh" or "offset";
    if (startsWithoutPartialCopy)
    {
        return;
    }

    string partialCopy = scenario == "wrong" ? new string('0', CutOffLength) : image[..CutOffLength];
    File.WriteAllText(LocalFileName, partialCopy);
}

static string[] ChooseResumeOptions(string scenario) => scenario switch
{
    "restart" => [],
    "offset" => ["-C", "100000"],
    "verbose" => ["-v", "-C", "-"],
    _ => ["-C", "-"],
};

// One curl-mcp call: the exit code, what curl wrote to standard output and to standard error.
static async Task<CurlOutcome> RunCurlAsync(McpClient curl, string[] curlArguments)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    JsonElement answer = JsonDocument.Parse(answerText).RootElement;
    return new CurlOutcome(
        answer.GetProperty("exitCode").GetInt32(),
        answer.GetProperty("standardOutput").GetProperty("content").GetString()!,
        answer.GetProperty("standardError").GetProperty("content").GetString()!);
}

// get_exchanges, asked again until the record holds what isReady looks for and two answers 100 ms apart
// agree: the server's record can trail curl by a moment. At most 10 s, then the last answer.
static async Task<JsonElement> WaitForRecordAsync(McpClient surl, string serverId, Func<JsonElement, bool> isReady)
{
    JsonElement previousAnswer = default;
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        CallToolResult result = await surl.CallToolAsync("get_exchanges", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["after_exchange_id"] = 0,
        });
        JsonElement answer = result.StructuredContent!.Value.Clone();
        bool hasPreviousAnswer = previousAnswer.ValueKind != JsonValueKind.Undefined;
        bool isUnchangedSincePrevious = hasPreviousAnswer && answer.GetRawText() == previousAnswer.GetRawText();
        if (isReady(answer) && isUnchangedSincePrevious)
        {
            return answer;
        }

        previousAnswer = answer;
        await Task.Delay(100);
    }

    return previousAnswer;
}

// True once the newest exchange ends with something the server sent, as every finished exchange here does.
static bool EndsWithReply(JsonElement answer)
{
    JsonElement newestExchange = answer.GetProperty("exchanges").EnumerateArray().LastOrDefault();
    if (newestExchange.ValueKind is not JsonValueKind.Object)
    {
        return false;
    }

    JsonElement finalChunk = newestExchange.GetProperty("chunks").EnumerateArray().LastOrDefault();
    if (finalChunk.ValueKind is not JsonValueKind.Object)
    {
        return false;
    }

    return DirectionOf(finalChunk) == "sent";
}

static string? DirectionOf(JsonElement chunk) => chunk.GetProperty("direction").GetString();

static string DescribeComparison(bool isIdentical, string scenario)
{
    if (!isIdentical)
    {
        return "DIFFERENT from the server's";
    }

    if (scenario == "offset")
    {
        return "identical to the last 100000 bytes of the server's";
    }

    return "identical to the server's";
}

static string FindRestInClientRecord(string standardError)
{
    return standardError
        .Split('\n')
        .Select(line => line.TrimEnd('\r'))
        .First(line => line.StartsWith("> REST", StringComparison.Ordinal));
}

record CurlOutcome(int ExitCode, string StandardOutput, string StandardError);
