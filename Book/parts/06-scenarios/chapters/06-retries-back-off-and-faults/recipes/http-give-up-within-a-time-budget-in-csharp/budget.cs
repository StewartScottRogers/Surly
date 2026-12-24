// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves a file with Surl.Api that is slow and always fails, and fetches it with Curl.Api under a
// retry loop with a time budget. Run: dotnet run budget.cs -- [scenario]
//   budget     every try held 1.5 s then 503; up to 10 retries, 1 s apart, 5 s budget (the default)
//   no-budget  the same server; up to 3 retries and no budget
//   hang       every request held 5 s; each try limited to 1 s, up to 10 retries, 3 s budget
// A second argument, such as "retries", prints only the lines that start with it.
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using System.Diagnostics;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "budget";

// A second argument, a label, prints only that label's lines, so each case checks one claim.
if (args.Length > 1)
{
    Console.SetOut(new LineFilter(Console.Out, args[1]));
}

bool isHanging = scenario == "hang";
int retriesAllowed = scenario == "no-budget" ? 3 : 10;
TimeSpan? timeBudget = TimeBudgetFor(scenario);

var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
options.Files["report.txt"] = "report ready\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
string reportUrl = $"{server.BoundUrl}report.txt";

await WarmUpAsync();
AddFaults();

// The retry loop. Each try gets a new client, so a new connection; "hang" limits each try to 1 s.
// After a failed try: stop if no retries are left or the budget has passed, else wait 1 s.
CurlClientOptions clientOptions = isHanging
    ? new CurlClientOptions { Timeout = TimeSpan.FromSeconds(1) }
    : new CurlClientOptions();
Stopwatch clock = Stopwatch.StartNew();
int retries = 0;
string outcome = await TryOnceAsync();
while (!ShouldGiveUp(outcome))
{
    await Task.Delay(TimeSpan.FromSeconds(1));
    retries++;
    outcome = await TryOnceAsync();
}

double seconds = clock.Elapsed.TotalSeconds;
Console.WriteLine($"gave up: {outcome} after {retries} retries");
Console.WriteLine(DescribeLoopTime(seconds));
ReportWhatTheServerSaw();
return outcome == "200" ? 0 : 22;

// The first Curl.Api request in a process pays a one-time set-up; make it before any rule and any clock.
async Task WarmUpAsync()
{
    await using CurlClient warmUpClient = CurlClient.Create();
    CurlResponse response = await warmUpClient.SendAsync(new CurlRequest(HttpMethod.Get, reportUrl), CancellationToken.None);
    await response.Body.DisposeAsync();
}

// Now the faults: hold each connection 1.5 s and answer every request 503, or hold every request 5 s.
void AddFaults()
{
    if (isHanging)
    {
        server.Faults.Add(SurlFault.Delay(TimeSpan.FromSeconds(5)) with { Stage = FaultStage.Command });
        return;
    }

    server.Faults.Add(SurlFault.Delay(TimeSpan.FromMilliseconds(1500)));
    server.Faults.Add(SurlFault.ProtocolError("503") with { Scheme = "http" });
}

// One try on a new client: the status it was answered with, or the curl error it failed with.
async Task<string> TryOnceAsync()
{
    await using CurlClient client = CurlClient.Create(clientOptions);
    try
    {
        CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, reportUrl), CancellationToken.None);
        await response.Body.DisposeAsync();
        return $"{response.StatusCode}";
    }
    catch (CurlException failure)
    {
        return $"{failure.Code} ({(int)failure.Code})";
    }
}

bool ShouldGiveUp(string lastOutcome)
{
    bool isServed = lastOutcome == "200";
    bool hasNoRetriesLeft = retries == retriesAllowed;
    bool hasBudgetPassed = timeBudget is { } budget && clock.Elapsed >= budget;
    return isServed || hasNoRetriesLeft || hasBudgetPassed;
}

string DescribeLoopTime(double elapsedSeconds) => scenario switch
{
    "budget" => $"loop took 5 to 10 s: {Verdict(elapsedSeconds >= 5 && elapsedSeconds < 10, elapsedSeconds)}",
    "hang" => $"loop took 3 to 8 s: {Verdict(elapsedSeconds >= 3 && elapsedSeconds < 8, elapsedSeconds)}",
    _ => $"loop took at least 9 s: {Verdict(elapsedSeconds >= 9, elapsedSeconds)}",
};

// What the server saw: one use of each rule per try, so tries = retries + 1.
void ReportWhatTheServerSaw()
{
    List<FaultAppliedEvent> appliedFaults = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.FaultApplied })
        .Cast<FaultAppliedEvent>()
        .ToList();
    int tries = retries + 1;
    bool isOncePerTry = appliedFaults
        .GroupBy(applied => applied.RuleId)
        .All(rule => rule.Count() == tries);
    IEnumerable<string> ruleIds = appliedFaults
        .Select(applied => applied.RuleId)
        .Distinct();
    string agreement = isOncePerTry ? "yes" : "no";
    Console.WriteLine($"server agrees: {agreement}, rules {string.Join(" ", ruleIds)}");
}

static TimeSpan? TimeBudgetFor(string scenario) => scenario switch
{
    "budget" => TimeSpan.FromSeconds(5),
    "hang" => TimeSpan.FromSeconds(3),
    _ => null,
};

static string Verdict(bool isWithinRange, double elapsedSeconds) =>
    isWithinRange ? "yes" : $"no, {elapsedSeconds:0.0} s";

// Shows only the lines that start with one label, and the indented lines under them.
sealed class LineFilter(TextWriter inner, string label) : TextWriter
{
    private readonly StringBuilder line = new();
    private bool isKeeping;

    public override Encoding Encoding => inner.Encoding;

    public override void Write(char value)
    {
        if (value == '\r')
        {
            return;
        }

        if (value != '\n')
        {
            line.Append(value);
            return;
        }

        string text = line.ToString();
        line.Clear();
        isKeeping = text.StartsWith(label) || (isKeeping && text.StartsWith(' '));
        if (isKeeping)
        {
            inner.Write(text + "\n");
            inner.Flush();
        }
    }
}
