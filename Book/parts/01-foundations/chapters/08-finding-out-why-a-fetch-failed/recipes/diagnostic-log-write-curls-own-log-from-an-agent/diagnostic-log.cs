// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent turns on curl's own diagnostic log through curl-mcp and reads it to find why a fetch failed.
// Run: dotnet run diagnostic-log.cs -- <case>
//   missing        fetch a path the server does not have, log at info to curl.log (the default)
//   default-level  fetch a path it has with --log-file and no --log-level
//   verbose        the same at verbose
//   warning        stop the server, then fetch from it, log at warning
//   error          the same at error
//   to-stderr      the same at error, with no --log-file: the log comes back in standardError
//   none           log at none to none.log
//   unknown-level  ask for a level curl does not know, debug
//   outside-root   ask for a log file outside the folder curl-mcp is confined to
#:package ModelContextProtocol.Core@2.4.0

using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string scenario = args.Length > 0 ? args[0] : "missing";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await StartHostAsync("surl-mcp", "SURL_MCP_ROOT", workingFolder);
await using McpClient curl = await StartHostAsync("curl-mcp", "CURL_MCP_ROOT", workingFolder);

// surl-mcp: a server on a free port, holding one file in memory.
CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0" },
    ["files"] = new Dictionary<string, string> { ["report.txt"] = "the report\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string serverUrl = startedServer.GetProperty("bound_urls")[0].GetString()!;

bool shouldStopServerFirst = scenario is "warning" or "error" or "to-stderr";
if (shouldStopServerFirst)
{
    var stopArguments = new Dictionary<string, object?> { ["server_id"] = serverId };
    await surl.CallToolAsync("stop_server", stopArguments);
}

string reportUrl = serverUrl + "report.txt";
string[] curlArguments = scenario switch
{
    "missing" => ["-f", "-sS", "-o", "report.txt", "--log-level", "info", "--log-file", "curl.log", serverUrl + "missing.txt"],
    "default-level" => ["-s", "-o", "report.txt", "--log-file", "curl.log", reportUrl],
    "verbose" => ["-s", "-o", "report.txt", "--log-level", "verbose", "--log-file", "curl.log", reportUrl],
    "warning" => ["-s", "--log-level", "warning", "--log-file", "curl.log", reportUrl],
    "error" => ["-s", "--log-level", "error", "--log-file", "curl.log", reportUrl],
    "to-stderr" => ["-s", "--log-level", "error", reportUrl],
    "none" => ["-s", "-o", "report.txt", "--log-level", "none", "--log-file", "none.log", reportUrl],
    "unknown-level" => ["-s", "--log-level", "debug", "--log-file", "curl.log", reportUrl],
    "outside-root" => ["-s", "--log-file", "../curl.log", reportUrl],
    _ => throw new ArgumentException($"unknown case: {scenario}"),
};

// A log left by an earlier run would be read as this one's.
string logName = scenario == "none" ? "none.log" : "curl.log";
File.Delete(logName);

// curl-mcp: the curl tool runs the command line in-process, inside CURL_MCP_ROOT.
CallToolResult curlRun = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = curlArguments });
string answerText = curlRun.Content.OfType<TextContentBlock>().Single().Text;
JsonElement answer = JsonDocument.Parse(answerText).RootElement;
Console.WriteLine($"curl: exitCode {answer.GetProperty("exitCode").GetRawText()}, tool error {YesOrNo(curlRun.IsError == true)}");

JsonElement failure = answer.GetProperty("failure");
bool isPathRefused = failure is { ValueKind: JsonValueKind.Object } && failure.GetProperty("kind").GetString() == "PathRefused";
if (isPathRefused)
{
    // A refused path is refused before curl runs; the rest of the text names the folders, which vary.
    string failureText = failure.GetProperty("text").GetString()!;
    string refusal = failureText[..failureText.IndexOf(" resolves to", StringComparison.Ordinal)];
    Console.WriteLine($"failure: PathRefused, {refusal}");
    return 1;
}

// standardError: the one-line error, or, with no --log-file, the log itself.
string standardError = answer.GetProperty("standardError").GetProperty("content").GetString()!;
foreach (string line in SplitLines(standardError))
{
    Console.WriteLine($"standardError: {DescribeLine(line)}");
}

// The log file, written into the folder both hosts and this program share.
bool shouldReadLogFile = scenario != "to-stderr";
if (shouldReadLogFile)
{
    PrintLogFile(logName);
}

return curlRun.IsError == true ? 1 : 0;

static Task<McpClient> StartHostAsync(string command, string rootVariable, string rootFolder)
{
    var transportOptions = new StdioClientTransportOptions
    {
        Name = command,
        Command = command,
        EnvironmentVariables = new Dictionary<string, string?> { [rootVariable] = rootFolder },
    };
    return McpClient.CreateAsync(new StdioClientTransport(transportOptions));
}

static void PrintLogFile(string logName)
{
    if (!File.Exists(logName))
    {
        Console.WriteLine($"{logName}: no file");
        return;
    }

    foreach (string line in SplitLines(File.ReadAllText(logName)))
    {
        Console.WriteLine($"{logName}: {DescribeLine(line)}");
    }
}

static IEnumerable<string> SplitLines(string text) =>
    text.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries);

// A log line is [time stamp] [level] [part] message. The program keeps the level and the part of every
// line, and the message of a warning, an error or a reply, up to its first parenthesis: what follows it,
// and the port, change from run to run and from one operating system to another.
static string DescribeLine(string line)
{
    Match logLine = Regex.Match(line, @"^\[[0-9T:.Z-]+\] (\[[a-z]+\]) (\[[a-z]+\]) (.*)$");
    if (!logLine.Success)
    {
        return line;
    }

    string level = logLine.Groups[1].Value;
    string part = logLine.Groups[2].Value;
    string message = logLine.Groups[3].Value;
    bool isWorthReading = level is "[warning]" or "[error]" || message.StartsWith("reply ", StringComparison.Ordinal);
    if (!isWorthReading)
    {
        return $"{level} {part}";
    }

    int parenthesis = message.IndexOf(" (", StringComparison.Ordinal);
    string head = parenthesis < 0 ? message : message[..parenthesis];
    head = Regex.Replace(head, @"127\.0\.0\.1:\d+", "127.0.0.1:PORT");
    return $"{level} {part} {head}";
}

static string YesOrNo(bool answer) => answer ? "yes" : "no";
