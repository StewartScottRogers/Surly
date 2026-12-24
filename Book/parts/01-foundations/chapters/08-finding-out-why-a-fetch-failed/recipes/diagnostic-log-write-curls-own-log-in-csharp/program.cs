// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Turns on Curl.Api's own diagnostic log and keeps the file when a transfer fails.
// The exit code is 22 for an error status, as curl -f gives, or the libcurl code of a failure.
// Run: dotnet run program.cs -- <case>
//   missing        fetch a path the server does not have, log at info to curl.log (the default)
//   default-level  fetch a path it has with LogFile and no LogLevel
//   verbose        the same at Verbose
//   warning        stop the server, then fetch from it, log at Warning
//   error          the same at Error
//   to-stderr      the same at Error, with no LogFile: the log goes to standard error
//   none           log at None to none.log
//   unopenable     a LogFile in a folder that does not exist
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

const int HttpReturnedErrorExitCode = 22;

string scenario = args.Length > 0 ? args[0] : "missing";

var serverOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
serverOptions.Files["report.txt"] = "the report\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(serverOptions);

bool shouldStopServerFirst = scenario is "warning" or "error" or "to-stderr";
if (shouldStopServerFirst)
{
    await server.StopAsync();
}

string url = scenario == "missing" ? $"{server.BoundUrl}missing.txt" : $"{server.BoundUrl}report.txt";

string logName = scenario == "none" ? "none.log" : "curl.log";
File.Delete(logName);

var clientOptions = scenario switch
{
    "missing" => new CurlClientOptions { LogLevel = CurlLogLevel.Info, LogFile = logName },
    "default-level" => new CurlClientOptions { LogFile = logName },
    "verbose" => new CurlClientOptions { LogLevel = CurlLogLevel.Verbose, LogFile = logName },
    "warning" => new CurlClientOptions { LogLevel = CurlLogLevel.Warning, LogFile = logName },
    "error" => new CurlClientOptions { LogLevel = CurlLogLevel.Error, LogFile = logName },
    "to-stderr" => new CurlClientOptions { LogLevel = CurlLogLevel.Error },
    "none" => new CurlClientOptions { LogLevel = CurlLogLevel.None, LogFile = logName },
    "unopenable" => new CurlClientOptions { LogFile = "no-such-folder/curl.log" },
    _ => throw new ArgumentException($"unknown case: {scenario}"),
};

// The client writes the log; disposing it closes the file, so the file is read after the block ends.
int exitCode = 0;
await using (CurlClient client = CurlClient.Create(clientOptions))
{
    try
    {
        CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, url), CancellationToken.None);
        await using Stream body = response.Body;
        await new StreamReader(body).ReadToEndAsync();
        Console.WriteLine($"fetch: {(int)response.StatusCode} {response.ReasonPhrase}");
        if ((int)response.StatusCode >= 400)
        {
            exitCode = HttpReturnedErrorExitCode;
        }
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"fetch: CurlException {failure.Code} ({(int)failure.Code})");
        exitCode = (int)failure.Code;
    }

    if (scenario == "unopenable")
    {
        Console.WriteLine($"LogFileOpenFailed: {client.LogFileOpenFailed}");
    }
}

if (scenario is not ("to-stderr" or "unopenable"))
{
    PrintLogFile(logName);
}

return exitCode;

static void PrintLogFile(string logName)
{
    if (!File.Exists(logName))
    {
        Console.WriteLine($"{logName}: no file");
        return;
    }

    foreach (string line in File.ReadAllText(logName).Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries))
    {
        Console.WriteLine($"{logName}: {DescribeLine(line)}");
    }
}

// A log line is [time stamp] [level] [part] message. The program keeps the level and the part of every
// line, and the message of a reply, a warning or an error up to its first parenthesis: the port and what follows
// change from run to run and from one operating system to another.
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
    return $"{level} {part} {Regex.Replace(head, @"127\.0\.0\.1:\d+", "127.0.0.1:PORT")}";
}
