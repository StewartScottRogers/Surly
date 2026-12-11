// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent makes three calls to an API that allows two in each window of three seconds, through
// curl-mcp, and keeps to the quota the API states in its RateLimit fields.
// The API is quota-server.py on the port given; surl-mcp's start_server shows a server with no quota.
// Run: dotnet run pace-the-quota.cs -- <case> <port of quota-server.py>
//   paced            the curl tool, --ratelimit-pace, all three URLs in one call
//   unpaced          the curl tool, the same three URLs without the option
//   paced-no-t       the curl tool, --ratelimit-pace, three URLs to /no-t, which sends no t
//   unpaced-fail     the curl tool, without the option, with -f
//   separate-calls   the curl tool, --ratelimit-pace, one URL in each of three calls
//   transfer         the transfer tool three times, at once
//   transfer-paced   the transfer tool three times, the agent waiting out a used-up quota itself
//   surl             the curl tool, --ratelimit-pace, two requests to a surl-mcp server
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args[0];
int quotaPort = int.Parse(args[1]);

// Each case asks with a query string of its own, so each has a fresh quota on the same server.
string apiUrl = $"http://127.0.0.1:{quotaPort}/api?{scenario}";

// /no-t leaves t out of RateLimit, so only the policy's window w says how long to wait.
string noTUrl = $"http://127.0.0.1:{quotaPort}/no-t?{scenario}";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

string[] threeCalls = [apiUrl, apiUrl, apiUrl];
bool isError = scenario switch
{
    "paced" => await RunCurlAsync(curl, ["--ratelimit-pace", "-s", .. threeCalls]),
    "unpaced" => await RunCurlAsync(curl, ["-s", .. threeCalls]),
    "paced-no-t" => await RunCurlAsync(curl, ["--ratelimit-pace", "-s", noTUrl, noTUrl, noTUrl]),
    "unpaced-fail" => await RunCurlAsync(curl, ["-s", "-f", .. threeCalls]),
    "separate-calls" => await RunCurlOncePerCallAsync(curl, apiUrl),
    "transfer" => await TransferThreeTimesAsync(curl, apiUrl, shouldWaitOutTheQuota: false),
    "transfer-paced" => await TransferThreeTimesAsync(curl, apiUrl, shouldWaitOutTheQuota: true),
    "surl" => await RunCurlAgainstSurlAsync(curl, workingFolder),
    _ => throw new ArgumentException($"no such case: {scenario}"),
};

return isError ? 1 : 0;

// curl-mcp's curl tool takes curl's own command line and answers exitCode, standardOutput and
// standardError; a nonzero exit is a tool error.
static async Task<bool> RunCurlAsync(McpClient curl, List<string> commandLine)
{
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = commandLine });
    using JsonDocument answer = JsonDocument.Parse(ReadAnswerText(result));
    JsonElement root = answer.RootElement;
    string toolError = result.IsError is true ? "yes" : "no";
    Console.WriteLine($"curl: exitCode {root.GetProperty("exitCode")}, tool error: {toolError}");
    string standardOutput = root.GetProperty("standardOutput").GetProperty("content").GetString() ?? "";
    foreach (string line in SplitLines(standardOutput))
    {
        Console.WriteLine($"  {line}");
    }

    return result.IsError is true;
}

// Each call is a curl command line of its own, so a hold one call sets is not there for the next.
static async Task<bool> RunCurlOncePerCallAsync(McpClient curl, string apiUrl)
{
    bool isAnyError = false;
    for (int call = 1; call <= 3; call++)
    {
        isAnyError |= await RunCurlAsync(curl, ["--ratelimit-pace", "-s", apiUrl]);
    }

    return isAnyError;
}

// transfer has no field for --ratelimit-pace and answers the response headers as the server wrote
// them, so an agent that wants to keep to the quota reads RateLimit and waits itself.
static async Task<bool> TransferThreeTimesAsync(McpClient curl, string apiUrl, bool shouldWaitOutTheQuota)
{
    for (int call = 1; call <= 3; call++)
    {
        CallToolResult result = await curl.CallToolAsync("transfer", new Dictionary<string, object?> { ["url"] = apiUrl });
        using JsonDocument answer = JsonDocument.Parse(ReadAnswerText(result));
        JsonElement root = answer.RootElement;
        string rateLimit = ReadHeader(root, "RateLimit");
        string body = root.GetProperty("body").GetProperty("content").GetString()!.TrimEnd('\n');
        string toolError = result.IsError is true ? "yes" : "no";
        Console.WriteLine($"transfer {call}: {root.GetProperty("statusCode")}, tool error: {toolError}, RateLimit {rateLimit}, {body}");

        TimeSpan waitForTheReset = SecondsUntilTheQuotaResets(rateLimit);
        bool isQuotaUsedUp = waitForTheReset > TimeSpan.Zero;
        bool isLastCall = call == 3;
        if (shouldWaitOutTheQuota && isQuotaUsedUp && !isLastCall)
        {
            Console.WriteLine($"  quota used up, waiting {waitForTheReset.TotalSeconds} s");
            await Task.Delay(waitForTheReset);
        }
    }

    return false;
}

// RateLimit is a Structured Fields List; this API sends one member, "default";r=<left>;t=<seconds>.
// A member with r=0 is a used-up quota, which resets in t seconds.
static TimeSpan SecondsUntilTheQuotaResets(string rateLimit)
{
    Match member = Regex.Match(rateLimit, @";r=(?<remaining>\d+);t=(?<seconds>\d+)");
    bool isUsedUp = member.Success && member.Groups["remaining"].Value == "0";
    if (!isUsedUp)
    {
        return TimeSpan.Zero;
    }

    return TimeSpan.FromSeconds(int.Parse(member.Groups["seconds"].Value));
}

// surl-mcp serves a page from memory; it keeps no quota and sends no RateLimit field.
static async Task<bool> RunCurlAgainstSurlAsync(McpClient curl, string workingFolder)
{
    await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
    CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
        ["files"] = new Dictionary<string, string> { ["page.txt"] = "The page you asked for. Nobody is counting.\n" },
    });
    string pageUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()! + "page.txt";
    return await RunCurlAsync(curl, ["--ratelimit-pace", "-s", pageUrl, pageUrl]);
}

static string ReadHeader(JsonElement transferAnswer, string headerName) =>
    transferAnswer
        .GetProperty("headers")
        .EnumerateArray()
        .Where(header => header.GetProperty("name").GetString()!.Equals(headerName, StringComparison.OrdinalIgnoreCase))
        .Select(header => header.GetProperty("value").GetString()!)
        .Single();

static string[] SplitLines(string text) =>
    text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);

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

static string ReadAnswerText(CallToolResult result) =>
    result.Content.OfType<TextContentBlock>().Single().Text;
