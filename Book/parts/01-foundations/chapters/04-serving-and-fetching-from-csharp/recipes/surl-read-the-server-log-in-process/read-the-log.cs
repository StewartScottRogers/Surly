// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test captures everything its in-process Surl.Api server logs, start-up warnings included, in
// memory, and prints it only when the test fails.
// Run: dotnet run read-the-log.cs [-- <case>]
//   (no argument)  verbose log; the test fetches summary.csv, which the server does not have
//   pass           the test fetches report.csv, which it has
//   info           the failing test, with the log at LogLevel.Info
//   error          the failing test, with the log at LogLevel.Error
//   strict         the failing test, without AllowAnonymous
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using Curl.Api;
using Surl.Api;
using Surl.Output;

string mode = args.Length > 0 ? args[0] : "verbose";
string path = mode == "pass" ? "report.csv" : "summary.csv";

// The log goes to a StringWriter. The server writes from its own threads, so it is synchronized.
var capturedLog = new StringWriter();
TextWriter log = TextWriter.Synchronized(capturedLog);
LogLevel logLevel = mode switch
{
    "info" => LogLevel.Info,
    "error" => LogLevel.Error,
    _ => LogLevel.Verbose,
};
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    AllowAnonymous = mode != "strict",
    Log = log,
    LogLevel = logLevel,
};
options.Accounts.Add(new SurlAccount("alice", "secret"));
options.Files["report.csv"] = "id,total\n1,40\n"u8.ToArray();

string? failure = await RunTestAsync(options, path);

// The server has stopped, so the log is complete. A passing test prints nothing of it.
if (failure is null)
{
    Console.WriteLine($"PASS fetched {path}");
    return 0;
}

Console.WriteLine($"FAIL {failure}");
Console.WriteLine("server log:");
string[] logLines = capturedLog.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
foreach (string line in logLines)
{
    Console.WriteLine($"  {line.TrimEnd('\r')}");
}

return 1;

// The test: fetch a file with no login and expect 200. Returns why it failed, or null if it passed.
static async Task<string?> RunTestAsync(SurlServerOptions options, string path)
{
    await using SurlServer server = await SurlServer.StartAsync(options);
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await response.Body.DisposeAsync();
    if (response.StatusCode != 200)
    {
        return $"expected 200 for {path}, got {response.StatusCode}";
    }

    return null;
}
