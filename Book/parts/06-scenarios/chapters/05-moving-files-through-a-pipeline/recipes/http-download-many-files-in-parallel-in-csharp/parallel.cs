// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves fifty files from a server that takes eight connections per address, fetches them all
// at once with one CurlClient, saves them under out-<case>/ and checks every saved file is whole.
// Run: dotnet run parallel.cs -- <case>
//   capped    MaxConnectionsPerHost 4, under the server's limit (the default)
//   equal     MaxConnectionsPerHost 8, the server's limit, each response held 250 ms: counts the connections open at once
//   uncapped  no cap on the client
//   retry     no cap, and each 503 sent again a second later, up to ten times
#:package Surly.Surl.Api@0.1.17
#:package Surly.Curl.Api@0.4.0-preview.13

using System.Security.Cryptography;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

string which = args.Length > 0 ? args[0] : "capped";
int cap = which switch { "capped" => 4, "equal" => 8, _ => 0 };
string folder = $"out-{which}";
Directory.CreateDirectory(folder);

// The server: fifty files of 100,000 bytes in memory, and at most eight connections from one address.
var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, MaxConnectionsPerAddress = 8, RecordExchanges = true };
options.Files["warm-up.txt"] = "ready\n"u8.ToArray();
for (int i = 1; i <= 50; i++)
{
    byte[] bytes = new byte[100_000];
    new Random(i).NextBytes(bytes);
    options.Files[$"f{i}.bin"] = bytes;
}

// In the equal case the server holds each response a quarter of a second before it answers,
// so the requests overlap however fast the machine is, and the client has to open all it may.
if (which == "equal")
{
    options.Faults.Add(SurlFault.Delay(TimeSpan.FromMilliseconds(250)) with { Stage = FaultStage.Command });
}

await using var server = await SurlServer.StartAsync(options);

// The client: MaxConnectionsPerHost is the most connections its concurrent requests may hold to one host.
await using CurlClient client = CurlClient.Create(new CurlClientOptions { MaxConnectionsPerHost = cap });

// The first request in a process also sets the engine up: get that out of the way.
CurlResponse warm = await client.SendAsync(new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}warm-up.txt"), CancellationToken.None);
await using (warm.Body) { }

// All fifty at once: each task saves one file, a 200's body only, and answers its last status.
int exceptions = 0;
int retried = 0;
int[] statuses = await Task.WhenAll(Enumerable.Range(1, 50).Select(async i =>
{
    for (int attempt = 0; ; attempt++)
    {
        try
        {
            CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}f{i}.bin"), CancellationToken.None);
            await using Stream body = response.Body;
            if (response.StatusCode == 503 && which == "retry" && attempt < 10)
            {
                Interlocked.Increment(ref retried);
                await Task.Delay(TimeSpan.FromSeconds(1));
                continue;
            }

            if (response.StatusCode == 200)
            {
                await using FileStream file = File.Create(Path.Combine(folder, $"f{i}.bin"));
                await body.CopyToAsync(file);
            }

            return response.StatusCode;
        }
        catch (Exception)
        {
            Interlocked.Increment(ref exceptions);
            return 0;
        }
    }
}));

// The check: each saved file has the SHA-256 of the file the server holds.
int whole = Enumerable.Range(1, 50).Count(i =>
{
    string path = Path.Combine(folder, $"f{i}.bin");
    return File.Exists(path) && SHA256.HashData(File.ReadAllBytes(path)).SequenceEqual(SHA256.HashData(options.Files[$"f{i}.bin"]));
});

Console.WriteLine($"server limit per address: 8, client cap: {(cap == 0 ? "none" : cap)}{(which == "retry" ? ", 503 retried" : "")}");
Console.WriteLine($"last status 200: {statuses.Count(s => s == 200)}, 503 Service Unavailable: {statuses.Count(s => s == 503)}, exceptions: {exceptions}");
Console.WriteLine($"saved under {folder} and whole: {whole} of 50");
if (which == "retry") Console.WriteLine($"sent again after a 503: {retried}");
// One exchange is one connection the server admitted; a refused connection is not counted.
if (cap > 0) Console.WriteLine($"connections the server served: {server.Exchanges.Count}");
if (which == "equal") Console.WriteLine($"most connections open at once: {MostOpenAtOnce(server.Exchanges)}");

// Like curl -f: 22 unless every file arrived whole. The equal case only counts connections,
// because whether one of them is refused depends on timing.
return whole == 50 || which == "equal" ? 0 : 22;

// A connection is open from its first byte to its last, as the server saw them. At a tie a
// connection that ends is counted before one that starts: the client opens the new one only
// after it has read the last byte of the old.
static int MostOpenAtOnce(IReadOnlyList<SurlExchangeRecord> connections)
{
    var opensAndCloses = connections
        .SelectMany(connection => new[]
        {
            (At: connection.StartedAt, Change: +1),
            (At: connection.Chunks.Count > 0 ? connection.Chunks[^1].At : connection.StartedAt, Change: -1),
        })
        .OrderBy(step => step.At)
        .ThenBy(step => step.Change);

    int openNow = 0;
    int mostOpen = 0;
    foreach (var step in opensAndCloses)
    {
        openNow += step.Change;
        mostOpen = Math.Max(mostOpen, openNow);
    }

    return mostOpen;
}
