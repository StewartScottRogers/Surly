// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves files with Surl.Api, holding every request under /slow for ten seconds, and fetches a
// slow path and a fast one at once with Curl.Api. Run: dotnet run slow-path.cs -- [seconds] [path]
//   seconds   the client's limit on each transfer (2 if not given; 0 for none)
//   path      the second path, fetched beside /slow/report.txt (/hello.txt if not given)
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Diagnostics;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

double limitInSeconds = args.Length > 0 ? double.Parse(args[0]) : 2;
string otherPath = args.Length > 1 ? args[1] : "/hello.txt";
bool hasLimit = limitInSeconds > 0;

// The server: three files in memory, and a rule that holds each request under /slow ten seconds.
var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
options.Files["slow/report.txt"] = "the slow report\n"u8.ToArray();
options.Files["slowness.txt"] = "not slow at all\n"u8.ToArray();
options.Faults.Add(SurlFault.Delay(TimeSpan.FromSeconds(10)) with { Stage = FaultStage.Command, Path = "/slow" });
await using SurlServer server = await SurlServer.StartAsync(options);

// The client: one limit for every transfer, as curl -m sets it. Both fetches run at once.
CurlClientOptions clientOptions = hasLimit
    ? new CurlClientOptions { Timeout = TimeSpan.FromSeconds(limitInSeconds) }
    : new CurlClientOptions();
await using CurlClient client = CurlClient.Create(clientOptions);

// One fetch first, untimed: the first request in a process starts the curl engine, which can take
// seconds on a busy machine, and the stopwatches below should time only the transfers.
await FetchAsync(otherPath, shouldReport: false);
await Task.WhenAll(FetchAsync("/slow/report.txt"), FetchAsync(otherPath));
return 0;

// Prints one line as the fetch ends: its status or curl's error code, and whether it took the hold's ten seconds.
async Task FetchAsync(string path, bool shouldReport = true)
{
    var clock = Stopwatch.StartNew();
    string outcome = await FetchOutcomeAsync(path);
    if (!shouldReport)
    {
        return;
    }

    bool isWithinTheHold = clock.Elapsed.TotalSeconds < 10;
    string timing = isWithinTheHold ? "within" : "after";
    Console.WriteLine($"{path}: {outcome}, {timing} 10 s");
}

async Task<string> FetchOutcomeAsync(string path)
{
    try
    {
        var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path.TrimStart('/')}");
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        await body.CopyToAsync(Stream.Null);
        return $"{response.StatusCode} {response.ReasonPhrase}";
    }
    catch (CurlException failure)
    {
        return $"CurlException {(int)failure.Code} ({failure.Code})";
    }
}
