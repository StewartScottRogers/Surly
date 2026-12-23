// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test waits for the mail an app sends, and the wait runs on a fake clock: the test moves the clock, so a mail
// that never comes fails at once and not after thirty real seconds. Run: dotnet run program.cs [-- case]
//   (no argument)    the app mails ann; the wait ends with the clock where it was
//   missing          the app mails no one; the clock moves 29 s, then 1 s more
//   wrong-recipient  the app mails bob; the wait for ann times out, and bob's mail is there
//   no-plaintext     the server keeps its default and refuses the app's password; the wait times out
#:package Surly.Surl.Api@0.4.0-preview.29

using System.Diagnostics;
using System.Net;
using System.Net.Mail;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "arrives";

// The server is built on the test's clock. RecordExchanges keeps the events the wait looks for.
var clock = new FakeClock();
var options = new SurlServerOptions
{
    ListenUrls = { "smtp://127.0.0.1:0" },
    TimeProvider = clock,
    RecordExchanges = true,
    AllowPlaintextAuthentication = scenario != "no-plaintext",
};
options.MailDomains.Add("example.com");
options.Mailboxes.Add("app@example.com:apppass");
options.Mailboxes.Add("ann@example.com:annpass");
options.Mailboxes.Add("bob@example.com:bobpass");
await using SurlServer server = await SurlServer.StartAsync(options);

// The wait: mail delivered to ann, thirty seconds of the test's clock at most. The token is real time, a
// guard so that a wait the clock does not govern fails after twenty seconds and does not hang the test.
using var realTimeGuard = new CancellationTokenSource(TimeSpan.FromSeconds(20));
var mailForAnn = new SurlEventQuery { Kind = SurlEventKind.StoreChanged, Store = StoreKind.Mail, Name = "ann@example.com" };
Stopwatch realTime = Stopwatch.StartNew();
Task<SurlEvent> wait = server.WaitForEventAsync(mailForAnn, TimeSpan.FromSeconds(30), realTimeGuard.Token);

if (scenario != "missing")
{
    string recipient = scenario == "wrong-recipient" ? "bob@example.com" : "ann@example.com";
    await Task.Run(() => SendWelcomeMailAsTheApp(server.BoundUrl, recipient));
}

if (scenario == "arrives")
{
    var delivered = (StoreChangedEvent)await wait;
    double fakeSecondsWaited = (clock.GetUtcNow() - FakeClock.Start).TotalSeconds;
    Console.WriteLine($"mail for ann: {delivered.Change}");
    Console.WriteLine($"fake time spent waiting: {fakeSecondsWaited} s");
    return 0;
}

// Nothing has arrived for ann, so the wait is still open however long real time runs.
await Task.Delay(300);
Console.WriteLine($"after 0 s of fake time: {WaitState()}");
clock.Advance(TimeSpan.FromSeconds(29));
await Task.Delay(300);
Console.WriteLine($"after 29 s of fake time: {WaitState()}");
clock.Advance(TimeSpan.FromSeconds(1));

try
{
    await wait;
    Console.WriteLine("mail arrived");
    return 0;
}
catch (TimeoutException)
{
    Console.WriteLine("after 30 s of fake time: TimeoutException");
}

bool tookUnderTenRealSeconds = realTime.Elapsed < TimeSpan.FromSeconds(10);
Console.WriteLine($"real time spent: under ten seconds: {tookUnderTenRealSeconds}");

if (scenario == "wrong-recipient")
{
    SurlMessagePage bobsInbox = await server.Mail.ListMessagesAsync("bob@example.com", "INBOX");
    Console.WriteLine($"bob's inbox: {bobsInbox.Messages.Count} message");
}

return 1;

string WaitState()
{
    return wait.IsCompleted ? "ended" : "waiting";
}

static void SendWelcomeMailAsTheApp(Uri smtpUrl, string recipient)
{
    try
    {
        using var app = new SmtpClient(smtpUrl.Host, smtpUrl.Port) { Credentials = new NetworkCredential("app@example.com", "apppass") };
        app.Send("app@example.com", recipient, "Welcome", "Thanks for signing up.");
    }
    catch (SmtpException refused)
    {
        Console.WriteLine($"app could not send: {refused.StatusCode}");
    }
}

// A clock the test moves. Advance sets the time forward and fires every timer that has come due, which is
// what ends a wait: the server asks TimeProvider for the timer behind its timeout.
sealed class FakeClock : TimeProvider
{
    public static readonly DateTimeOffset Start = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly object stateLock = new();
    private readonly List<FakeTimer> armedTimers = [];
    private DateTimeOffset now = Start;

    public override DateTimeOffset GetUtcNow()
    {
        lock (stateLock)
        {
            return now;
        }
    }

    public override long GetTimestamp()
    {
        return GetUtcNow().UtcTicks;
    }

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
        lock (stateLock)
        {
            now += duration;
            dueTimers = armedTimers
                .Where(timer => timer.Due <= now)
                .ToArray();
        }

        // Fired outside the lock: a callback runs the server's code, which may read the clock from another thread.
        foreach (FakeTimer timer in dueTimers)
        {
            timer.Fire();
        }
    }

    internal void Arm(FakeTimer timer)
    {
        lock (stateLock)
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
        lock (stateLock)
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

    public void Dispose()
    {
        clock.Disarm(this);
    }

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }
}
