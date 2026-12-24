// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves fifty files from a server that takes eight connections per address, fetches them all
// at once with one CurlClient, saves them under out-<case>/ and checks every saved file is whole.
// Run: dotnet run parallel.cs -- <case>
//   capped    MaxConnectionsPerHost 4, under the server's limit (the default)
//   equal     MaxConnectionsPerHost 8, the server's limit, each response held 250 ms: counts the connections open at once
//   uncapped  no cap on the client
//   retry     no cap, and each 503 sent again a second later, up to ten times
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Security.Cryptography;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

const int FileCount = 50;
const int ServerLimitPerAddress = 8;
const int MostRetries = 10;

string chosenCase = args.Length > 0 ? args[0] : "capped";
bool isEqualCase = chosenCase == "equal";
bool shouldRetryRefusals = chosenCase == "retry";
int clientCap = chosenCase switch
{
    "capped" => 4,
    "equal" => 8,
    _ => 0,
};
bool hasClientCap = clientCap > 0;
string saveFolder = $"out-{chosenCase}";
Directory.CreateDirectory(saveFolder);

// The server: fifty files of 100,000 bytes in memory, and at most eight connections from one address.
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    MaxConnectionsPerAddress = ServerLimitPerAddress,
    RecordExchanges = true,
};
options.Files["warm-up.txt"] = "ready\n"u8.ToArray();
for (int number = 1; number <= FileCount; number++)
{
    byte[] contents = new byte[100_000];
    new Random(number).NextBytes(contents);
    options.Files[$"f{number}.bin"] = contents;
}

// In the equal case the server holds each response a quarter of a second before it answers,
// so the requests overlap however fast the machine is, and the client has to open all it may.
if (isEqualCase)
{
    options.Faults.Add(SurlFault.Delay(TimeSpan.FromMilliseconds(250)) with { Stage = FaultStage.Command });
}

await using SurlServer server = await SurlServer.StartAsync(options);

// The client: MaxConnectionsPerHost is the most connections its concurrent requests may hold to one host.
await using CurlClient client = CurlClient.Create(new CurlClientOptions { MaxConnectionsPerHost = clientCap });

// The first request in a process also sets the engine up: get that out of the way.
CurlResponse warmUp = await client.SendAsync(new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}warm-up.txt"), CancellationToken.None);
await using (warmUp.Body) { }

// All fifty at once: each task saves one file, a 200's body only, and answers its last status.
int exceptions = 0;
int retried = 0;
IEnumerable<Task<int>> downloads = Enumerable.Range(1, FileCount).Select(DownloadOneFileAsync);
int[] lastStatuses = await Task.WhenAll(downloads);

int wholeFiles = Enumerable.Range(1, FileCount).Count(IsSavedAndWhole);

string capDescription = hasClientCap ? clientCap.ToString() : "none";
string retryNote = shouldRetryRefusals ? ", 503 retried" : "";
Console.WriteLine($"server limit per address: 8, client cap: {capDescription}{retryNote}");
Console.WriteLine($"last status 200: {lastStatuses.Count(status => status == 200)}, 503 Service Unavailable: {lastStatuses.Count(status => status == 503)}, exceptions: {exceptions}");
Console.WriteLine($"saved under {saveFolder} and whole: {wholeFiles} of 50");
if (shouldRetryRefusals)
{
    Console.WriteLine($"sent again after a 503: {retried}");
}

// One exchange is one connection the server admitted; a refused connection is not counted.
if (hasClientCap)
{
    Console.WriteLine($"connections the server served: {server.Exchanges.Count}");
}

if (isEqualCase)
{
    Console.WriteLine($"most connections open at once: {MostOpenAtOnce(server.Exchanges)}");
}

// Like curl -f: 22 unless every file arrived whole. The equal case only counts connections,
// because whether one of them is refused depends on timing.
bool hasEveryFileWhole = wholeFiles == FileCount;
return hasEveryFileWhole || isEqualCase ? 0 : 22;

async Task<int> DownloadOneFileAsync(int number)
{
    for (int attempt = 0; ; attempt++)
    {
        try
        {
            CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}f{number}.bin"), CancellationToken.None);
            await using Stream body = response.Body;
            bool shouldSendAgain = response.StatusCode == 503 && shouldRetryRefusals && attempt < MostRetries;
            if (shouldSendAgain)
            {
                Interlocked.Increment(ref retried);
                await Task.Delay(TimeSpan.FromSeconds(1));
                continue;
            }

            if (response.StatusCode == 200)
            {
                await using FileStream file = File.Create(Path.Combine(saveFolder, $"f{number}.bin"));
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
}

// The check: each saved file has the SHA-256 of the file the server holds.
bool IsSavedAndWhole(int number)
{
    string savedPath = Path.Combine(saveFolder, $"f{number}.bin");
    if (!File.Exists(savedPath))
    {
        return false;
    }

    byte[] savedHash = SHA256.HashData(File.ReadAllBytes(savedPath));
    byte[] servedHash = SHA256.HashData(options.Files[$"f{number}.bin"]);
    return savedHash.SequenceEqual(servedHash);
}

// A connection is open from its first byte to its last, as the server saw them. At a tie a
// connection that ends is counted before one that starts: the client opens the new one only
// after it has read the last byte of the old.
static int MostOpenAtOnce(IReadOnlyList<SurlExchangeRecord> connections)
{
    var opensAndCloses = connections
        .SelectMany(connection => new[]
        {
            (At: connection.StartedAt, Change: +1),
            (At: LastByteAt(connection), Change: -1),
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

static DateTimeOffset LastByteAt(SurlExchangeRecord connection)
{
    if (connection.Chunks.Count == 0)
    {
        return connection.StartedAt;
    }

    return connection.Chunks[^1].At;
}
