// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves four paths with Surl.Api, each failing in its own way, and fetches each with Curl.Api
// under one retry policy, then counts what the server saw. Run: dotnet run retry-policy.cs -- [policy]
//   transient  retry 408, 429, 500, 502, 503 and 504, twice at most (the default)
//   all        retry every error status, twice at most
//   none       never retry
// A second argument, such as "retries", prints only the lines that start with it.
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

string policy = args.Length > 0 ? args[0] : "transient";

// A second argument, a label, prints only that label's lines, so each case checks one claim.
if (args.Length > 1)
{
    Console.SetOut(new LineFilter(Console.Out, args[1]));
}

// The server: /report.txt is busy (503) for one request; /broken.txt is always 500 and /locked.txt
// always 403; /missing.txt is not there, a plain 404. Its verbose log is kept to count requests.
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    RecordExchanges = true,
    Log = TextWriter.Synchronized(serverLog),
    LogLevel = LogLevel.Verbose,
};
options.Files["report.txt"] = "report ready\n"u8.ToArray();
options.Files["broken.txt"] = "never served\n"u8.ToArray();
options.Files["locked.txt"] = "never served\n"u8.ToArray();
options.Faults.Add(SurlFault.ProtocolError("503") with { Scheme = "http", Path = "/report.txt", Times = 1 });
options.Faults.Add(SurlFault.ProtocolError("500") with { Scheme = "http", Path = "/broken.txt" });
options.Faults.Add(SurlFault.ProtocolError("403") with { Scheme = "http", Path = "/locked.txt" });
await using SurlServer server = await SurlServer.StartAsync(options);

// The policy under test: which statuses are worth another try.
int[] transientStatuses = [408, 429, 500, 502, 503, 504];
Func<int, bool> isWorthRetrying = policy switch
{
    "all" => status => status >= 400,
    "none" => _ => false,
    _ => status => transientStatuses.Contains(status),
};

string[] paths = ["report.txt", "missing.txt", "locked.txt", "broken.txt"];
int failedPathCount = 0;
await using CurlClient client = CurlClient.Create();
foreach (string path in paths)
{
    (int status, int retries) = await GetWithRetriesAsync(path, maxRetries: 2);
    Console.WriteLine($"{path}: {status}, retries {retries}");
    if (status >= 400)
    {
        failedPathCount++;
    }
}

// What the server saw: requests per path in its log, and how often each rule answered.
await server.StopAsync();
string[] logLines = serverLog.ToString().Split('\n');
IEnumerable<string> requestCounts = paths.Select(path => $"{path} {CountRequests(logLines, path)}");
Console.WriteLine($"requests: {string.Join(", ", requestCounts)}");

IEnumerable<string> ruleCounts = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.FaultApplied })
    .Cast<FaultAppliedEvent>()
    .GroupBy(applied => applied.RuleId)
    .Select(rule => $"{rule.Key} {rule.Count()}");
Console.WriteLine($"rules applied: {string.Join(", ", ruleCounts)}");
return failedPathCount == 0 ? 0 : 22;

// One GET, retried one second apart while the policy says so; the last status and the retries made.
async Task<(int Status, int Retries)> GetWithRetriesAsync(string path, int maxRetries)
{
    for (int retries = 0; ; retries++)
    {
        CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}"), CancellationToken.None);
        await using (Stream body = response.Body)
        {
            await body.CopyToAsync(Stream.Null);
        }

        int status = response.StatusCode;
        bool isSuccess = status < 400;
        bool hasRetriesLeft = retries < maxRetries;
        if (isSuccess || !hasRetriesLeft || !isWorthRetrying(status))
        {
            return (status, retries);
        }

        await Task.Delay(TimeSpan.FromSeconds(1));
    }
}

// The verbose log, as surl -v writes it, has one GET /path HTTP/1.1 line per request.
static int CountRequests(string[] logLines, string path) =>
    logLines.Count(line => line.Contains($" < GET /{path} HTTP/1.1"));

// Shows only the lines that start with one label, and the indented lines under them.
sealed class LineFilter(TextWriter inner, string label) : TextWriter
{
    private readonly StringBuilder pendingLine = new();
    private bool isKeepingLines;

    public override Encoding Encoding => inner.Encoding;

    public override void Write(char value)
    {
        if (value is '\r')
        {
            return;
        }

        if (value is not '\n')
        {
            pendingLine.Append(value);
            return;
        }

        string text = pendingLine.ToString();
        pendingLine.Clear();
        bool isIndentedUnderKeptLine = isKeepingLines && text.StartsWith(' ');
        isKeepingLines = text.StartsWith(label) || isIndentedUnderKeptLine;
        if (isKeepingLines)
        {
            inner.Write(text + "\n");
            inner.Flush();
        }
    }
}
