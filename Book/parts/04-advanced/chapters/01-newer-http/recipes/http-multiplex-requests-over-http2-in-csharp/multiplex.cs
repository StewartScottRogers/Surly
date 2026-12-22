// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Fetches five files at once with one CurlClient over HTTP/2 with prior knowledge, from a
// Surl.Api server that records its exchanges, and counts the connections the server saw.
// Run: dotnet run multiplex.cs [-- separate | slow | http1.1]
//   (no argument) PipeWait on: every request waits for a connection it can share
//   separate      PipeWait off: a request that finds no connection ready opens its own
//   slow          the server holds every request 2 s, not 1 s; times the five together, then one after another
//   http1.1       PipeWait on, but HTTP/1.1, which cannot share a connection
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Curl.Api.Options.Http;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "";
bool isSlowScenario = scenario == "slow";

// The server: five small files in memory, every exchange recorded.
var serverOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
for (int fileNumber = 1; fileNumber <= 5; fileNumber++)
{
    serverOptions.Files[$"f{fileNumber}.txt"] = Encoding.UTF8.GetBytes($"file {fileNumber}\n");
}

// Every request is held before it is answered, 1 s (2 s with slow), so the five are all in flight
// together and none can find a connection another has finished with.
TimeSpan holdBeforeAnswering = TimeSpan.FromSeconds(isSlowScenario ? 2 : 1);
serverOptions.Faults.Add(SurlFault.Delay(holdBeforeAnswering) with { Stage = FaultStage.Command });

await using SurlServer server = await SurlServer.StartAsync(serverOptions);

await WarmUpCurlApiAsync();
int exchangesBefore = server.Exchanges.Count;

// The client: five requests started together on one CurlClient.
var httpOptions = new CurlHttpOptions
{
    HttpVersion = scenario == "http1.1" ? HttpVersion.Http11 : HttpVersion.Http2PriorKnowledge,
    PipeWait = scenario != "separate",
};
await using CurlClient client = CurlClient.Create();
Stopwatch togetherClock = Stopwatch.StartNew();
string[] answerLines = await Task.WhenAll(Enumerable.Range(1, 5).Select(FetchFileAsync));
togetherClock.Stop();

foreach (string answerLine in answerLines)
{
    Console.WriteLine(answerLine);
}

// One exchange is one connection the server accepted.
Console.WriteLine($"connections: {server.Exchanges.Count - exchangesBefore}");
if (isSlowScenario)
{
    await CompareWithOneAfterAnotherAsync(togetherClock.Elapsed);
}

return 0;

// The first Curl.Api request in a process pays a one-time set-up; pay it on a client of its own.
async Task WarmUpCurlApiAsync()
{
    await using CurlClient warmUpClient = CurlClient.Create();
    var warmUpRequest = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}f1.txt");
    CurlResponse warmUpResponse = await warmUpClient.SendAsync(warmUpRequest, CancellationToken.None);
    await warmUpResponse.Body.DisposeAsync();
}

// The same five again, one after another: the comparison of the two runs is the proof, not a fixed bound.
async Task CompareWithOneAfterAnotherAsync(TimeSpan togetherTime)
{
    Stopwatch oneAfterAnotherClock = Stopwatch.StartNew();
    for (int fileNumber = 1; fileNumber <= 5; fileNumber++)
    {
        await FetchFileAsync(fileNumber);
    }

    oneAfterAnotherClock.Stop();
    TimeSpan oneAfterAnotherTime = oneAfterAnotherClock.Elapsed;
    bool didTogetherTakeLess = togetherTime < oneAfterAnotherTime;
    Console.WriteLine($"took {(int)togetherTime.TotalSeconds} s");
    Console.WriteLine($"one after another: {(int)oneAfterAnotherTime.TotalSeconds} s");
    Console.WriteLine($"together took less: {(didTogetherTakeLess ? "yes" : "no")}");
}

async Task<string> FetchFileAsync(int fileNumber)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}f{fileNumber}.txt") { Http = httpOptions };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string bodyText = await new StreamReader(body).ReadToEndAsync();
    return $"f{fileNumber}.txt: HTTP/{response.Version} {response.StatusCode} {bodyText.TrimEnd()}";
}
