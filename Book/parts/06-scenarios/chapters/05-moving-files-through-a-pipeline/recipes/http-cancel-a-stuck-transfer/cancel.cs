// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Cancels a request to a server that stalls, then checks the next request on the same client works.
// Run: dotnet run cancel.cs -- <case>
//   cancel     cancel the stuck request after one second with a CancellationToken (the default)
//   timeout    let the client's own Timeout of one second end it instead
//   one-slot   cancel as above, against a server that takes one connection per address
//   freed      as one-slot, then send again until the server has a place and answers 200
#:package Surly.Surl.Api@1.0.1
#:package Surly.Curl.Api@1.0.3

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string chosenCase = args.Length > 0 ? args[0] : "cancel";
bool isTimeoutCase = chosenCase == "timeout";
bool hasOneSlotPerAddress = chosenCase is "one-slot" or "freed";

// The server: /stuck.txt is held for a minute before any reply; /hello.txt is answered at once.
// In one-slot and freed, the server holds one connection per address at most. It records what each connection carried.
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    MaxConnectionsPerAddress = hasOneSlotPerAddress ? 1 : null,
    RecordExchanges = true,
};
options.Files["stuck.txt"] = "too late\n"u8.ToArray();
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
options.Faults.Add(SurlFault.Delay(TimeSpan.FromSeconds(60)) with { Stage = FaultStage.Command, Path = "/stuck.txt" });
await using SurlServer server = await SurlServer.StartAsync(options);

CurlClientOptions clientOptions = isTimeoutCase
    ? new CurlClientOptions { Timeout = TimeSpan.FromSeconds(1) }
    : new CurlClientOptions();
await using CurlClient client = CurlClient.Create(clientOptions);

// The first request in a process sets the engine up, which takes a few seconds: get it out of the way. With
// the 1 s Timeout, pay it first on a client of its own with none, so the Timeout never meets it.
if (isTimeoutCase)
{
    await using CurlClient setUpClient = CurlClient.Create();
    await FetchAndDiscardAsync(setUpClient, "hello.txt");
}

await FetchAndDiscardAsync(client, "hello.txt");

// The stuck request, given up on after one second. The clock starts first, so that it covers the whole wait.
Stopwatch clock = Stopwatch.StartNew();
using var giveUp = new CancellationTokenSource();
if (!isTimeoutCase)
{
    giveUp.CancelAfter(TimeSpan.FromSeconds(1));
}

await SendTheStuckRequestAsync(giveUp.Token);

// Under 30 s, half the 60 s hold: a request that waited out the hold could not come in under that.
Console.WriteLine($"given up after: {DescribeHowLongItTook(clock.Elapsed)}");

// The next request on the same client.
clock.Restart();
CurlResponse next = await client.SendAsync(new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt"), CancellationToken.None);
await PrintTheNextAnswerAsync(next);

bool isOnANewConnection = next.Info.NumConnects == 1;
Console.WriteLine($"next on a new connection: {YesOrNo(isOnANewConnection)}");

bool wasOnTheGivenUpConnection = AnyConnectionCarriedHelloAfterStuck();
Console.WriteLine($"next on the given-up connection: {YesOrNo(wasOnTheGivenUpConnection)}");

bool tookUnderThirtySeconds = clock.Elapsed.TotalSeconds < 30;
Console.WriteLine($"next took under 30 s: {YesOrNo(tookUnderThirtySeconds)}");

if (chosenCase == "freed")
{
    return await WaitForTheFreedPlaceAsync(next.StatusCode);
}

// In one-slot, a 503 or a 200 are both the server's honest answer (see the recipe), so neither fails the run.
bool isNextAnswered = next.StatusCode == 200;
return isNextAnswered || chosenCase == "one-slot" ? 0 : 1;

static string YesOrNo(bool answer)
{
    return answer ? "yes" : "no";
}

async Task FetchAndDiscardAsync(CurlClient someClient, string fileName)
{
    CurlResponse response = await someClient.SendAsync(new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{fileName}"), CancellationToken.None);
    await using (response.Body) { }
}

async Task SendTheStuckRequestAsync(CancellationToken giveUpToken)
{
    try
    {
        CurlResponse stuck = await client.SendAsync(new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}stuck.txt"), giveUpToken);
        await using (stuck.Body) { }
        Console.WriteLine($"stuck.txt answered {stuck.StatusCode}");
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("stuck.txt: OperationCanceledException");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"stuck.txt: CurlException {failure.Code}");
    }
}

static string DescribeHowLongItTook(TimeSpan elapsed)
{
    // A timer may fire up to one tick of the system clock early, about 16 ms on Windows.
    if (elapsed.TotalSeconds is >= 0.98 and < 30)
    {
        return "1 to 30 s";
    }

    return $"{elapsed.TotalSeconds:F1} s";
}

static async Task PrintTheNextAnswerAsync(CurlResponse next)
{
    await using Stream body = next.Body;
    string text = "";
    if (next.StatusCode == 200)
    {
        string wholeBody = await new StreamReader(body).ReadToEndAsync();
        text = wholeBody.TrimEnd();
    }

    Console.WriteLine($"next: {next.StatusCode} {next.ReasonPhrase} {text}".TrimEnd());
}

// What the server saw: did any connection carry /hello.txt after /stuck.txt?
bool AnyConnectionCarriedHelloAfterStuck()
{
    return server.Exchanges.Any(connection =>
    {
        string received = Encoding.ASCII.GetString(connection.Received);
        int stuckAt = received.IndexOf("GET /stuck.txt ");
        bool hasStuckRequest = stuckAt >= 0;
        return hasStuckRequest && received.IndexOf("GET /hello.txt ", stuckAt) >= 0;
    });
}

// The place the abandoned request held comes free: send again, after a moment each time, until a 200.
async Task<int> WaitForTheFreedPlaceAsync(int firstStatus)
{
    Stopwatch waited = Stopwatch.StartNew();
    int status = firstStatus;
    while (status != 200 && waited.Elapsed.TotalSeconds < 30)
    {
        await Task.Delay(500);
        CurlResponse again = await client.SendAsync(new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt"), CancellationToken.None);
        await using (again.Body) { }
        status = again.StatusCode;
    }

    bool isAnsweredInTime = status == 200 && waited.Elapsed.TotalSeconds < 30;
    Console.WriteLine($"answered 200 within 30 s: {YesOrNo(isAnsweredInTime)}");
    return status == 200 ? 0 : 1;
}
