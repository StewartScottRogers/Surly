// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An agent summarises a test run from surl-mcp's events: logins, uploads, mail delivered and
// faults applied, read from what the server kept rather than from the clients' side.
// Run: dotnet run summarise.cs [-- wrong-ftp-password | no-plaintext]
#:package ModelContextProtocol.Core@2.4.0

using System.Diagnostics;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

string mode = args.Length > 0 ? args[0] : "pass";

// Both hosts are confined to this folder: SURL_MCP_ROOT and CURL_MCP_ROOT name it.
string workingFolder = Directory.GetCurrentDirectory();
await using McpClient surl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "surl-mcp",
    Command = "surl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["SURL_MCP_ROOT"] = workingFolder },
}));
await using McpClient curl = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "curl-mcp",
    Command = "curl-mcp",
    EnvironmentVariables = new Dictionary<string, string?> { ["CURL_MCP_ROOT"] = workingFolder },
}));

// The servers under test: HTTP, SMTP and FTP in one surl, one account, one mailbox, and a fault
// rule that answers the first request for /flaky.txt with 503.
string[] serverArguments =
[
    "--user", "alice:s3cret", "--allow-uploads", "--allow-plaintext-auth",
    "--mail-domain", "example.com", "--mailbox", "app@example.com:secret",
    "--fault", "error;scheme=http;reply=503;path=/flaky.txt;times=1",
];
if (mode == "no-plaintext")
{
    serverArguments = serverArguments
        .Where(argument => argument != "--allow-plaintext-auth")
        .ToArray();
}

CallToolResult started = await surl.CallToolAsync("start_server", new Dictionary<string, object?>
{
    ["listen_urls"] = new[] { "http://127.0.0.1:0", "smtp://127.0.0.1:0", "ftp://127.0.0.1:0" },
    ["arguments"] = serverArguments,
    ["files"] = new Dictionary<string, string> { ["report.txt"] = "monthly report\n", ["flaky.txt"] = "fine now\n" },
});
JsonElement startedServer = started.StructuredContent!.Value;
string serverId = startedServer.GetProperty("server_id").GetString()!;
string[] boundUrls = [.. startedServer.GetProperty("bound_urls").EnumerateArray().Select(url => url.GetString()!)];
string httpUrl = boundUrls[0];
string smtpUrl = boundUrls[1];
string ftpUrl = boundUrls[2];

// The test run, as the app's tests make it: two fetches (one with a wrong password), a fetch that
// meets the fault and retries, an FTP upload and a mail.
File.WriteAllText("upload.csv", "id,total\n1,42\n");
File.WriteAllText("mail.txt", "Subject: Run finished\r\n\r\nAll done.\r\n");
string ftpPassword = mode == "wrong-ftp-password" ? "wrong" : "s3cret";
int[] curlExitCodes =
[
    await RunCurlAsync("-s", "-o", "a.out", "--digest", "-u", "alice:s3cret", httpUrl + "report.txt"),
    await RunCurlAsync("-s", "-o", "b.out", "--digest", "-u", "alice:wrong", httpUrl + "report.txt"),
    await RunCurlAsync("-s", "-o", "c.out", "--digest", "-u", "alice:s3cret", "--retry", "1", httpUrl + "flaky.txt"),
    await RunCurlAsync("-s", "-u", $"alice:{ftpPassword}", "-T", "upload.csv", ftpUrl + "upload.csv"),
    await RunCurlAsync("-s", "-u", "app@example.com:secret", "--mail-from", "app@example.com", "--mail-rcpt", "app@example.com",
        "-T", "mail.txt", smtpUrl + "example.com"),
];
Console.WriteLine("curl exits: " + string.Join(" ", curlExitCodes));

// Every event the server kept, page by page, once every exchange has ended (for up to 10 s).
List<JsonElement> events = await ReadAllEventsAsync();
Stopwatch waited = Stopwatch.StartNew();
while (CountEvents("exchange_started") != CountEvents("exchange_ended") && waited.Elapsed.TotalSeconds < 10)
{
    await Task.Delay(100);
    events = await ReadAllEventsAsync();
}

// Which scheme each exchange came in on, to name it beside the events that carry only exchange_id.
Dictionary<long, string> schemeByExchangeId = events
    .Where(e => Kind(e) == "exchange_started")
    .ToDictionary(e => ExchangeId(e), e => Text(e, "scheme"));

// The summary.
Console.WriteLine($"exchanges: {CountEvents("exchange_started")}");
ReportLogins();
Report("uploads", DescribeStoreChanges("content", "written"));
Report("mail delivered", DescribeStoreChanges("mail", "delivered"));
Report("faults applied", DescribeFaultsApplied());
return 0;

void ReportLogins()
{
    List<JsonElement> logins = events
        .Where(e => Kind(e) == "login_judged")
        .ToList();
    List<JsonElement> refusedLogins = logins
        .Where(login => !login.GetProperty("is_accepted").GetBoolean())
        .ToList();
    int acceptedCount = logins.Count - refusedLogins.Count;
    Console.WriteLine($"logins: {acceptedCount} accepted, {refusedLogins.Count} refused");
    foreach (JsonElement refused in refusedLogins)
    {
        Console.WriteLine($"  refused: {refused.GetProperty("account")} over {refused.GetProperty("scheme")} ({refused.GetProperty("mechanism")})");
    }
}

IEnumerable<string> DescribeStoreChanges(string store, string change)
{
    return events
        .Where(e => Kind(e) == "store_changed")
        .Where(e => Text(e, "store") == store)
        .Where(e => Text(e, "change") == change)
        .Select(e => $"{Text(e, "name")}, {e.GetProperty("byte_count")} bytes over {schemeByExchangeId[ExchangeId(e)]}");
}

IEnumerable<string> DescribeFaultsApplied()
{
    return events
        .Where(e => Kind(e) == "fault_applied")
        .Select(e => $"{Text(e, "rule_id")} {Text(e, "fault_kind")} at {Text(e, "target")} over {schemeByExchangeId[ExchangeId(e)]}");
}

int CountEvents(string kind) => events.Count(e => Kind(e) == kind);

static string Kind(JsonElement surlEvent) => surlEvent.GetProperty("kind").GetString()!;

static long ExchangeId(JsonElement surlEvent) => surlEvent.GetProperty("exchange_id").GetInt64();

static string Text(JsonElement surlEvent, string propertyName) => surlEvent.GetProperty(propertyName).GetString()!;

static void Report(string heading, IEnumerable<string> lines)
{
    List<string> allLines = [.. lines];
    string countText = allLines.Count == 0 ? "none" : $"{allLines.Count}";
    Console.WriteLine($"{heading}: {countText}");
    foreach (string line in allLines)
    {
        Console.WriteLine($"  {line}");
    }
}

async Task<List<JsonElement>> ReadAllEventsAsync()
{
    var keptEvents = new List<JsonElement>();
    long afterSequence = 0;
    bool hasMore = true;
    while (hasMore)
    {
        CallToolResult result = await surl.CallToolAsync("get_events", new Dictionary<string, object?>
        {
            ["server_id"] = serverId,
            ["after_sequence"] = afterSequence,
            ["max_events"] = 500,
        });
        JsonElement page = result.StructuredContent!.Value;
        foreach (JsonElement surlEvent in page.GetProperty("events").EnumerateArray())
        {
            keptEvents.Add(surlEvent.Clone());
            afterSequence = surlEvent.GetProperty("sequence").GetInt64();
        }

        hasMore = page.GetProperty("has_more").GetBoolean();
    }

    return keptEvents;
}

// The curl tool with these arguments; answers curl's exit code.
async Task<int> RunCurlAsync(params string[] arguments)
{
    CallToolResult answer = await curl.CallToolAsync("curl", new Dictionary<string, object?> { ["args"] = arguments });
    string answerText = answer.Content.OfType<TextContentBlock>().Single().Text;
    return JsonDocument.Parse(answerText).RootElement.GetProperty("exitCode").GetInt32();
}
