# Curl bug report, 2026-12-07 10:31

Found by the Surly book's recipe `http-download-many-files-in-parallel-in-csharp`, against Curl **v0.4.0-preview.13** (nuget.org `Surly.Curl.Api` 0.4.0-preview.13) and Surl v0.1.17 (`Surly.Surl.Api` 0.1.17). Re-run locally on Windows (win-x64) twice before this report was written; the numbers were within one connection of each other. It was first seen on preview.8 (book inbox 0011, 2026-12-04) and again on Linux CI (run 47782357885).

| # | What | Platforms | Severity | Kind |
|---|---|---|---|---|
| 1 | `CurlClient` with `MaxConnectionsPerHost` above 5 throws connections away and opens new ones, instead of reusing as many as the cap allows | seen on Windows locally, Linux in CI | Medium: nothing fails, but a client capped at 8 opens 22 to 23 connections for 50 requests, and a server with a per-address limit equal to the cap refuses some with `503` | Bug, or a question if libcurl does the same |

## 1. Connections above 5 are not kept for reuse

Fifty requests are started at once on one `CurlClient`, against a `SurlServer` that takes up to 100 connections from one address, so the server never refuses anything. The server records exchanges, and here one exchange is one connection. Up to a cap of 5 the client keeps exactly as many connections as its cap and reuses them for all fifty. From 6 upwards it serves the same fifty requests over two to three times as many connections as its cap.

Repro: save the program below as `churn.cs`, then:

```
dotnet run churn.cs
```

```csharp
#:package Surly.Surl.Api@0.1.17
#:package Surly.Curl.Api@0.4.0-preview.13

using Curl.Api;
using Surl.Api;

const int FileCount = 50;

for (int cap = 1; cap <= 10; cap++)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "http://127.0.0.1:0" },
        MaxConnectionsPerAddress = 100,
        RecordExchanges = true,
    };
    options.Files["warm-up.txt"] = "ready\n"u8.ToArray();
    for (int number = 1; number <= FileCount; number++)
    {
        options.Files[$"f{number}.bin"] = new byte[100_000];
    }

    await using SurlServer server = await SurlServer.StartAsync(options);
    await using CurlClient client = CurlClient.Create(new CurlClientOptions { MaxConnectionsPerHost = cap });

    CurlResponse warmUp = await client.SendAsync(new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}warm-up.txt"), CancellationToken.None);
    await using (warmUp.Body) { }

    IEnumerable<Task> downloads = Enumerable.Range(1, FileCount).Select(async number =>
    {
        CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}f{number}.bin"), CancellationToken.None);
        await using (response.Body)
        {
            await response.Body.CopyToAsync(Stream.Null);
        }
    });
    await Task.WhenAll(downloads);

    Console.WriteLine($"cap {cap,2}: connections the server served {server.Exchanges.Count}");
}
```

Observed (Windows, two runs):

```
cap  1: connections the server served 1
cap  2: connections the server served 2
cap  3: connections the server served 3
cap  4: connections the server served 4
cap  5: connections the server served 5
cap  6: connections the server served 13
cap  7: connections the server served 19
cap  8: connections the server served 23     (22 on the second run)
cap  9: connections the server served 25
cap 10: connections the server served 27     (28 on the second run)
```

Expected: `cap N: connections the server served N` for every N, as for 1 to 5: the connections stay open (HTTP/1.1 keep-alive, the server never closes them) and the client has more requests waiting for each one.

A likely cause, not confirmed: the threshold is 5, which is the documented default of `CURLOPT_MAXCONNECTS` (`CurlNetworkOptions.MaxConnects`, "the size of the connection cache. Default 5"). If `CurlClient` keeps idle connections in a cache of that size, rather than the multi handle's cache (`CURLMOPT_MAXCONNECTS`, which `MultiOptions` documents as 0, "libcurl sizes it to 4 times the added transfers"), then any connection past the fifth is closed whenever it goes idle. Worth checking which cache size `CurlClient`'s transfers are held to, and whether upstream libcurl with `CURLMOPT_MAX_HOST_CONNECTIONS` 8 and 50 transfers on one multi handle keeps 8 connections. Not compared against upstream libcurl here.

Why it matters: with `MaxConnectionsPerHost` equal to a server's per-address limit, the replacement connections can reach the server before it has counted the old ones closed, and are refused with `503 Service Unavailable`. The book now advises a cap below the server's limit and no longer describes the churn; if this is fixed, the book's case `equal-cap-fills-the-limit` will still hold, and the recipe can say the connections are reused.

Book recipe: `http-download-many-files-in-parallel-in-csharp`, case `equal-cap-fills-the-limit` (Book/parts/06-scenarios/chapters/05-moving-files-through-a-pipeline/recipes/). Book decisions: Factory/Decisions-Inbox.md, items 0011 and 0306.

## Resolved

Fixed as BL-6543: a multi handle's connection cache keeps more than 5 idle connections, so `MaxConnectionsPerHost` above 5 reuses them (Curl d3fcea7f79, in v0.4.0-preview.14). Checked 2026-12-12; the book verifies on v0.4.0-preview.22 (CI run 48991713537).
