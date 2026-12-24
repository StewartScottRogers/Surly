// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of the timeout path, with no sleeping: the server runs on a clock the test moves, so the
// test's wait for an app's upload times out when the test says so, not after a minute of real time.
// Run: dotnet run wait.cs [-- case]
//   (no argument)  the app never uploads; the clock moves 59 s, then 1 s more
//   arrives        the app uploads the report; the wait ends with the clock where it was
//   wrong-path     the app uploads under another name; the wait for the report times out
//   longer-name    the app uploads a name that only starts like the report's; the wait times out
//   no-advance     the app never uploads and the clock is never moved; only the real-time guard ends the wait
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Diagnostics;
using Curl.Api;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "missing";

// The server runs on the test's clock. RecordExchanges keeps the events the wait looks for;
// the app logs in as export to upload, so uploads are allowed and export has an account.
var clock = new FakeClock();
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    TimeProvider = clock,
    RecordExchanges = true,
    AllowUploads = true,
};
options.Accounts.Add(new SurlAccount("export", "exportpass"));
options.Files["reports/README.txt"] = "Nightly reports land here.\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

// The wait: the report written, sixty seconds of the test's clock at most. The token is real time, a
// guard, so a wait the clock does not end fails after a few seconds instead of hanging the test.
// The stopwatch starts first, so the guard's 2 s can never read as less.
Stopwatch realTime = Stopwatch.StartNew();
TimeSpan guardBound = scenario == "no-advance" ? TimeSpan.FromSeconds(2) : TimeSpan.FromSeconds(20);
using var guard = new CancellationTokenSource(guardBound);
var reportWritten = new SurlEventQuery
{
    Kind = SurlEventKind.StoreChanged,
    Store = StoreKind.Content,
    Name = "/reports/daily.csv",
};
Task<SurlEvent> waitForReport = server.WaitForEventAsync(reportWritten, TimeSpan.FromSeconds(60), guard.Token);

string? uploadedFileName = scenario switch
{
    "arrives" => "daily.csv",
    "wrong-path" => "daily-old.csv",
    "longer-name" => "daily.csv.bak",
    _ => null,
};
if (uploadedFileName is not null)
{
    await RunAppAsync(uploadedFileName);
}

if (scenario == "arrives")
{
    return await ReportTheArrivalAsync();
}

if (scenario == "no-advance")
{
    return await WaitWithoutMovingTheClockAsync();
}

return await MoveTheClockPastTheBoundAsync();

// The app: the nightly export, which uploads its report with a Digest login.
async Task RunAppAsync(string fileName)
{
    var upload = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}reports/{fileName}")
    {
        Authentication = new CurlAuthenticationOptions
        {
            UserName = "export",
            Password = "exportpass",
            HttpAuthentication = HttpAuthenticationMethods.Digest,
        },
        Body = "region,total\nnorth,1200\n"u8.ToArray(),
    };

    await using CurlClient app = CurlClient.Create();
    CurlResponse response = await app.SendAsync(upload, CancellationToken.None);
    await response.Body.DisposeAsync();
    string serverDate = response.Headers.First(header => header.Key == "Date").Value;
    Console.WriteLine($"app uploaded /reports/{fileName}: {response.StatusCode}, Date {serverDate}");
}

async Task<int> ReportTheArrivalAsync()
{
    var written = (StoreChangedEvent)await waitForReport;
    TimeSpan fakeTimeSpent = clock.GetUtcNow() - FakeClock.Start;
    Console.WriteLine($"the wait ended: {written.Change} {written.Name}");
    Console.WriteLine($"fake time spent waiting: {fakeTimeSpent.TotalSeconds} s");
    return 0;
}

async Task<int> WaitWithoutMovingTheClockAsync()
{
    try
    {
        await waitForReport;
    }
    catch (OperationCanceledException)
    {
        double realSeconds = Math.Floor(realTime.Elapsed.TotalSeconds);
        Console.WriteLine($"no Advance: the wait was still open after {realSeconds} s of real time, and the guard cancelled it");
    }

    return 1;
}

// Nothing has come for the report, so the wait stays open however long real time runs.
async Task<int> MoveTheClockPastTheBoundAsync()
{
    await Task.Delay(300);
    Console.WriteLine($"after 0 s of fake time: {WaitState()}");
    clock.Advance(TimeSpan.FromSeconds(59));
    await Task.Delay(300);
    Console.WriteLine($"after 59 s of fake time: {WaitState()}");
    clock.Advance(TimeSpan.FromSeconds(1));

    try
    {
        await waitForReport;
        Console.WriteLine("the report arrived");
        return 0;
    }
    catch (TimeoutException timedOut)
    {
        Console.WriteLine($"after 60 s of fake time: TimeoutException: {timedOut.Message}");
    }

    // Half the minute of fake time: a wait the real clock ended could not finish in under that.
    bool wasQuickerThanRealWaiting = realTime.Elapsed < TimeSpan.FromSeconds(30);
    Console.WriteLine($"real time spent: under 30 seconds: {wasQuickerThanRealWaiting}");
    return 1;
}

string WaitState() => waitForReport.IsCompleted ? "ended" : "waiting";

// A clock the test moves. Advance sets the time forward and fires every timer that has come due,
// which is what ends a wait: the server asks its TimeProvider for the timer behind the timeout.
sealed class FakeClock : TimeProvider
{
    public static readonly DateTimeOffset Start = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly object gate = new();
    private readonly List<FakeTimer> armedTimers = [];
    private DateTimeOffset now = Start;

    public override DateTimeOffset GetUtcNow()
    {
        lock (gate)
        {
            return now;
        }
    }

    public override long GetTimestamp() => GetUtcNow().UtcTicks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new FakeTimer(this, callback, state);
        timer.Change(dueTime, period);
        return timer;
    }

    public void Advance(TimeSpan duration)
    {
        FakeTimer[] dueTimers;
        lock (gate)
        {
            now += duration;
            dueTimers = armedTimers
                .Where(timer => timer.Due <= now)
                .ToArray();
        }

        foreach (FakeTimer timer in dueTimers)
        {
            timer.Fire();
        }
    }

    internal void Arm(FakeTimer timer)
    {
        lock (gate)
        {
            if (armedTimers.Contains(timer))
            {
                return;
            }

            armedTimers.Add(timer);
        }
    }

    internal void Disarm(FakeTimer timer)
    {
        lock (gate)
        {
            armedTimers.Remove(timer);
        }
    }
}

sealed class FakeTimer(FakeClock clock, TimerCallback callback, object? state) : ITimer
{
    private TimeSpan period = Timeout.InfiniteTimeSpan;

    public DateTimeOffset Due { get; private set; }

    private bool IsOneShot => period == Timeout.InfiniteTimeSpan || period == TimeSpan.Zero;

    public bool Change(TimeSpan dueTime, TimeSpan newPeriod)
    {
        if (dueTime == Timeout.InfiniteTimeSpan)
        {
            clock.Disarm(this);
            return true;
        }

        period = newPeriod;
        Due = clock.GetUtcNow() + dueTime;
        clock.Arm(this);
        return true;
    }

    public void Fire()
    {
        if (IsOneShot)
        {
            clock.Disarm(this);
        }
        else
        {
            Due = clock.GetUtcNow() + period;
        }

        callback(state);
    }

    public void Dispose() => clock.Disarm(this);

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }
}
