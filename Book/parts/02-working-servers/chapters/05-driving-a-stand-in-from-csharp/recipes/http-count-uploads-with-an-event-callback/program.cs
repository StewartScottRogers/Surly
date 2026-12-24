// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test counts the uploads a client makes as they happen, with a callback on the server's store
// changes, and not by querying afterwards. The server and the client are both in this process.
// Run: dotnet run program.cs [-- <case>]
//   (none)      three uploads, counted by the callback
//   folder      the callback narrowed to /reports
//   refused     an upload the server refuses, then one it accepts
//   overwrite   the same path uploaded twice
//   test-put    a file the test puts itself
//   dispose     an upload after the callback is disposed
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Collections.Concurrent;
using System.Text;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "count";

await using SurlServer server = await SurlServer.StartAsync(CreateServerOptions(scenario));
await using CurlClient client = CurlClient.Create();

// The callback: for each content change it records what happened and releases the test's wait.
// It runs on its own thread, one event at a time, so it only appends and signals.
var seenChanges = new ConcurrentQueue<string>();
var callbackCalls = new SemaphoreSlim(0);
string? narrowedToFolder = scenario == "folder" ? "/reports" : null;
var contentChanges = new SurlEventQuery
{
    Kind = SurlEventKind.StoreChanged,
    Store = StoreKind.Content,
    Name = narrowedToFolder,
};
IDisposable registration = server.OnEvent(contentChanges, (serverEvent, cancellation) =>
{
    var change = (StoreChangedEvent)serverEvent;
    seenChanges.Enqueue($"{change.Change} {change.Name} {change.ByteCount}");
    callbackCalls.Release();
    return ValueTask.CompletedTask;
});

switch (scenario)
{
    case "count":
        await UploadAsync("reports/a.txt", "alpha\n");
        await UploadAsync("reports/b.txt", "beta\n");
        await UploadAsync("notes.txt", "gamma\n");
        await WaitForCallbackCallsAsync(3);
        break;

    case "folder":
        await UploadAsync("reports/a.txt", "alpha\n");
        await UploadAsync("notes.txt", "gamma\n");
        await UploadAsync("reports/b.txt", "beta\n");
        await WaitForCallbackCallsAsync(2);
        await PrintWhetherAnotherCallCameAsync("a third within 1 s");
        break;

    case "refused":
        int tooBigStatus = await UploadAsync("big.txt", "this is more than ten bytes\n");
        Console.WriteLine($"too big: {tooBigStatus}");
        int smallStatus = await UploadAsync("small.txt", "ok\n");
        Console.WriteLine($"small: {smallStatus}");
        await WaitForCallbackCallsAsync(1);
        await PrintWhetherAnotherCallCameAsync("a second within 1 s");
        break;

    case "overwrite":
        await UploadAsync("a.txt", "first\n");
        await UploadAsync("a.txt", "second, longer\n");
        await WaitForCallbackCallsAsync(2);
        break;

    case "test-put":
        await server.Files.PutAsync("/seed.txt", "seeded\n"u8.ToArray());
        await UploadAsync("a.txt", "alpha\n");
        await WaitForCallbackCallsAsync(2);
        break;

    case "dispose":
        await UploadAsync("a.txt", "alpha\n");
        await WaitForCallbackCallsAsync(1);
        registration.Dispose();
        await UploadAsync("b.txt", "beta\n");
        // The server has the second file; the callback was not told. A witness query on the log finds it.
        var secondFileStored = new SurlEventQuery { Store = StoreKind.Content, Name = "/b.txt" };
        await server.WaitForEventAsync(secondFileStored, TimeSpan.FromSeconds(30));
        break;
}

Console.WriteLine($"callback calls: {seenChanges.Count}");
foreach (string change in seenChanges)
{
    Console.WriteLine($"  {change}");
}

return 0;

static SurlServerOptions CreateServerOptions(string scenario)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "http://127.0.0.1:0" },
        AllowAnonymous = true,
        AllowUploads = true,
        MaxFileSize = scenario == "refused" ? 10 : null,
        RecordExchanges = true,
    };
    // A client's upload needs its folder to exist.
    options.Files["reports/keep.txt"] = "already here\n"u8.ToArray();
    return options;
}

// Each call is waited for at most 30 seconds, so a missing one fails the test and does not hang it.
async Task WaitForCallbackCallsAsync(int expectedCallCount)
{
    for (int callNumber = 1; callNumber <= expectedCallCount; callNumber++)
    {
        bool hasCallCome = await callbackCalls.WaitAsync(TimeSpan.FromSeconds(30));
        if (!hasCallCome)
        {
            throw new TimeoutException($"call {callNumber} of {expectedCallCount} never came");
        }
    }
}

// Nothing more is due: look for one more call, for a second, and expect none.
async Task PrintWhetherAnotherCallCameAsync(string label)
{
    bool hasAnotherCallCome = await callbackCalls.WaitAsync(TimeSpan.FromSeconds(1));
    Console.WriteLine($"{label}: {hasAnotherCallCome}");
}

async Task<int> UploadAsync(string path, string text)
{
    var put = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}{path}")
    {
        Body = Encoding.UTF8.GetBytes(text),
    };
    CurlResponse response = await client.SendAsync(put, CancellationToken.None);
    await using Stream body = response.Body;
    await body.CopyToAsync(Stream.Null);
    return response.StatusCode;
}
