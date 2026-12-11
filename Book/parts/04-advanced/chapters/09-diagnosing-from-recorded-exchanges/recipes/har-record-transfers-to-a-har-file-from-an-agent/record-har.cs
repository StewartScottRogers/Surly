// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent runs its transfers through curl-mcp's curl tool with --har, then reads the HAR file back
// and summarises each entry, leaving the file for a person to open in a HAR viewer.
// Run: dotnet run record-har.cs -- <scenario>
//   one       one fetch, recorded to transfers.har (the default)
//   several   two fetches in one call, the second held 700 ms by the server
//   refused   a fetch from a port nothing listens on
//   outside   a --har path outside the folder curl-mcp is confined to
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "one";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

// surl-mcp: two files in memory; every request for /slow.txt is held 700 ms before the answer.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["arguments"] = new[] { "--fault", "delay;stage=command;path=/slow.txt;ms=700" },
    ["files"] = new Dictionary<string, string>
    {
        ["hello.txt"] = "hello from surl\n",
        ["slow.txt"] = "slow but sure\n",
    },
});
string serverUrl = started.StructuredContent!.Value.GetProperty("bound_urls")[0].GetString()!;

string harFileName = scenario == "outside" ? "../transfers.har" : "transfers.har";

// -s keeps the progress meter out of the answer; -o with the null device, once per URL, drops the
// bodies, since the HAR file holds them.
List<string> curlArguments = scenario switch
{
    "several" => ["-s", "-o", NullDevice(), "-o", NullDevice(), "--har", harFileName, serverUrl + "hello.txt", serverUrl + "slow.txt"],
    "refused" => ["-s", "--har", harFileName, await UrlNothingListensOnAsync()],
    _ => ["-s", "-o", NullDevice(), "--har", harFileName, serverUrl + "hello.txt"],
};

CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
JsonElement answer = ParseToolAnswer(result);
Console.WriteLine($"curl tool: exitCode {DescribeValue(answer.GetProperty("exitCode"))}, failure {DescribeFailure(answer.GetProperty("failure"))}, tool error: {(result.IsError == true ? "yes" : "no")}");

if (!File.Exists(harFileName))
{
    Console.WriteLine($"no {harFileName}");
    return 1;
}

// The agent's part: read the file curl wrote and say what each entry holds.
using JsonDocument har = JsonDocument.Parse(File.ReadAllText(harFileName));
JsonElement log = har.RootElement.GetProperty("log");
List<JsonElement> entries = log.GetProperty("entries").EnumerateArray().ToList();
Console.WriteLine($"{harFileName}: HAR {log.GetProperty("version")} by {log.GetProperty("creator").GetProperty("name")}, {entries.Count} {(entries.Count == 1 ? "entry" : "entries")}");

for (int index = 0; index < entries.Count; index++)
{
    DescribeEntry(index + 1, entries[index]);
}

if (entries.Count > 1)
{
    JsonElement slowestEntry = entries.MaxBy(entry => TimingOf(entry, "wait"))!;
    Console.WriteLine($"longest wait: {PathOf(slowestEntry)}");
}

return result.IsError == true ? 1 : 0;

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

// A port that was free a moment ago: start a second server on it and stop it again.
async Task<string> UrlNothingListensOnAsync()
{
    CallToolResult spareStarted = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
    {
        ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    });
    JsonElement spareServer = spareStarted.StructuredContent!.Value;
    await surl.CallToolAsync("stop_server", new Dictionary<string, object?> { ["server_id"] = spareServer.GetProperty("server_id").GetString() });
    return spareServer.GetProperty("bound_urls")[0].GetString() + "hello.txt";
}

static void DescribeEntry(int entryNumber, JsonElement entry)
{
    JsonElement request = entry.GetProperty("request");
    JsonElement response = entry.GetProperty("response");
    JsonElement content = response.GetProperty("content");
    // A transfer that never reached a server has no HTTP version: the field is empty.
    string httpVersion = request.GetProperty("httpVersion").GetString()!;
    string versionShown = httpVersion == "" ? "(no version)" : httpVersion;
    Console.WriteLine($"entry {entryNumber}: {request.GetProperty("method")} {PathOf(entry)} {versionShown}, status {response.GetProperty("status")}");

    bool hasAnswer = response.GetProperty("status").GetInt32() != 0;
    if (hasAnswer)
    {
        string serverName = response.GetProperty("headers").EnumerateArray()
            .Where(header => header.GetProperty("name").GetString() == "Server")
            .Select(header => header.GetProperty("value").GetString())
            .FirstOrDefault() ?? "none";
        Console.WriteLine($"  Server: {serverName}, body: {content.GetProperty("size")} bytes {content.GetProperty("mimeType")}, {content.GetProperty("text").GetRawText()}");
    }

    // HAR writes -1 for a time that does not apply: no connection opened, no TLS handshake.
    bool hasConnectTime = TimingOf(entry, "connect") >= 0;
    Console.WriteLine($"  connect: {(hasConnectTime ? "timed" : "-1")}, ssl: {TimingOf(entry, "ssl")}, wait: {DescribeWait(TimingOf(entry, "wait"))}");
}

static string PathOf(JsonElement entry)
{
    string url = entry.GetProperty("request").GetProperty("url").GetString()!;
    return new Uri(url).AbsolutePath;
}

static double TimingOf(JsonElement entry, string timingName) =>
    entry.GetProperty("timings").GetProperty(timingName).GetDouble();

// In bands, so the output does not depend on the machine's speed.
static string DescribeWait(double milliseconds) => milliseconds switch
{
    < 500 => "under 500 ms",
    >= 700 and < 4_000 => "700 ms to 4 s",
    _ => $"{milliseconds:F0} ms",
};

static string DescribeValue(JsonElement value) =>
    value.ValueKind == JsonValueKind.Null ? "null" : value.ToString();

static string DescribeFailure(JsonElement failure)
{
    if (failure.ValueKind == JsonValueKind.Null)
    {
        return "null";
    }

    // The text up to its first colon: the rest of a refusal names this machine's folders.
    string failureText = failure.GetProperty("text").GetString()!.Split(':')[0];
    return $"{failure.GetProperty("kind").GetString()} ({failureText})";
}

static string NullDevice() => OperatingSystem.IsWindows() ? "NUL" : "/dev/null";

static JsonElement ParseToolAnswer(CallToolResult result)
{
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}
