// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent records a run through curl-mcp with --record, stops the server, and replays the run
// with --replay. Run: dotnet run program.cs [-- <case>]
//   offline   record one file, stop the server, replay it (the default)
//   key       name the recording's file and check it is the SHA-256 of the method and URL
//   missing   replay a URL that was never recorded
//   fill-in   replay and record on one folder, so what is missing is fetched and kept
//   failed    record a transfer that fails with -f
//   outside   record into a folder outside the one curl-mcp is confined to
#:package ModelContextProtocol.Core@2.4.0

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "offline";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
// Each run starts with no recordings.
string workingFolder = Directory.GetCurrentDirectory();
const string RecordingFolder = "rec";
if (Directory.Exists(RecordingFolder))
{
    Directory.Delete(RecordingFolder, true);
}

await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT");
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT");

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string>
    {
        ["hello.txt"] = "hello from surl\n",
        ["second.txt"] = "second file\n",
    },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
int port = new Uri(startedServer.GetProperty("bound_urls")[0].GetString()!).Port;

// Every URL names surl.test, a host that does not exist (RFC 6761). --connect-to sends the live
// requests to the server; the URL, and so the recording's key, stays the same.
string[] toTheServer = ["--connect-to", $"surl.test:80:127.0.0.1:{port}"];
const string HelloUrl = "http://surl.test/hello.txt";
const string SecondUrl = "http://surl.test/second.txt";

switch (scenario)
{
    case "offline":
        Report("recorded", await RunCurlAsync(["-s", "--record", RecordingFolder, .. toTheServer, HelloUrl]));
        Console.WriteLine($"files in {RecordingFolder}: {RecordingFileNames().Count}");
        await StopTheServerAsync();
        Report("live", await RunCurlAsync(["-s", .. toTheServer, HelloUrl]));
        Report("replayed", await RunCurlAsync(["-s", "--replay", RecordingFolder, HelloUrl]));
        break;
    case "key":
        await RunCurlAsync(["-s", "--record", RecordingFolder, .. toTheServer, HelloUrl]);
        string fileName = RecordingFileNames().Single();
        string expectedName = KeyOf("GET", HelloUrl) + ".exchange";
        Console.WriteLine($"file: {fileName}");
        bool isNamedByTheKey = fileName == expectedName;
        Console.WriteLine($"named by GET {HelloUrl}: {YesOrNo(isNamedByTheKey)}");
        break;
    case "missing":
        await RunCurlAsync(["-s", "--record", RecordingFolder, .. toTheServer, HelloUrl]);
        await StopTheServerAsync();
        // -S keeps curl's error message on standard error when -s silences the rest.
        Report("replayed", await RunCurlAsync(["-sS", "--replay", RecordingFolder, SecondUrl]));
        break;
    case "fill-in":
        await RunCurlAsync(["-s", "--record", RecordingFolder, .. toTheServer, HelloUrl]);
        Report("filled in", await RunCurlAsync(["-s", "--replay", RecordingFolder, "--record", RecordingFolder, .. toTheServer, SecondUrl]));
        Console.WriteLine($"files in {RecordingFolder}: {RecordingFileNames().Count}");
        await StopTheServerAsync();
        Report("replayed", await RunCurlAsync(["-s", "--replay", RecordingFolder, HelloUrl]));
        Report("replayed", await RunCurlAsync(["-s", "--replay", RecordingFolder, SecondUrl]));
        break;
    case "failed":
        Report("recorded", await RunCurlAsync(["-s", "-f", "--record", RecordingFolder, .. toTheServer, "http://surl.test/missing.txt"]));
        bool hasRecordingFolder = Directory.Exists(RecordingFolder);
        Console.WriteLine($"{RecordingFolder} exists: {YesOrNo(hasRecordingFolder)}");
        break;
    case "outside":
        Report("recorded", await RunCurlAsync(["-s", "--record", "../rec-outside", .. toTheServer, HelloUrl]));
        break;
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

async Task StopTheServerAsync()
{
    await surl.CallToolAsync("stop_server", new Dictionary<string, object?> { ["server_id"] = serverId });
    Console.WriteLine("server stopped");
}

// One curl-mcp call: curl with these arguments, bounded at 10 s. The answer is text, JSON.
async Task<JsonElement> RunCurlAsync(string[] curlArguments)
{
    string[] boundedArguments = ["--max-time", "10", .. curlArguments];
    CallToolResult result = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = boundedArguments });
    string answerText = result.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.Clone();
}

// The exit code and standard output; on a failure, its kind and the text curl-mcp gives for it,
// which begins with curl's own message when -S let curl write one.
static void Report(string label, JsonElement answer)
{
    JsonElement exitCode = answer.GetProperty("exitCode");
    string exitText = exitCode.ValueKind is JsonValueKind.Null ? "curl did not run" : $"exit {exitCode}";
    bool hasFailed = answer.TryGetProperty("failure", out JsonElement failure) && failure.ValueKind is not JsonValueKind.Null;
    if (!hasFailed)
    {
        Console.Write($"{label}: {exitText}: {StreamText(answer, "standardOutput")}");
        return;
    }

    string failureKind = failure.GetProperty("kind").GetString()!;
    string failureText = failure.GetProperty("text").GetString()!;
    Console.WriteLine($"{label}: {exitText}, {failureKind}: {failureText}");
}

static string StreamText(JsonElement answer, string streamName)
{
    bool hasStream = answer.TryGetProperty(streamName, out JsonElement stream) && stream.ValueKind is not JsonValueKind.Null;
    return hasStream ? stream.GetProperty("content").GetString()! : "";
}

static List<string> RecordingFileNames()
{
    return Directory.GetFiles(RecordingFolder)
        .Select(path => Path.GetFileName(path))
        .Order()
        .ToList();
}

// A recording's key: the SHA-256 of the method and URL on one line ended by a line feed, in lowercase hexadecimal.
static string KeyOf(string method, string url)
{
    byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{method} {url}\n"));
    return Convert.ToHexStringLower(hash);
}

static string YesOrNo(bool answer) => answer ? "yes" : "no";
