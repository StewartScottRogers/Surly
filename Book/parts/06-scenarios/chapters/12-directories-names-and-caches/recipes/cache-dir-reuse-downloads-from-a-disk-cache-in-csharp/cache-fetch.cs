// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# test fetches one file twice through Curl.Api with a cache directory, and reads from the
// bytes Surl.Api recorded what the server was asked and what it answered.
// Run: dotnet run cache-fetch.cs [-- case]
//   (no argument)  fetch twice: the second answer comes from the disk cache
//   revalidate     fetch, then fetch again with Cache-Control: no-cache; the server answers 304
//   changed        as revalidate, but the file changes between the fetches; the server answers 200
//   stale          as changed, but without revalidating; the stored copy is served
//   no-cache-dir   fetch twice with no cache directory
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "disk";

// The folder surl serves. The file is dated 1 January 2026, months before any answer's Date, so
// a stored copy is fresh by the heuristic: surl sends no Cache-Control field.
string siteFolder = Path.Combine(Path.GetTempPath(), "cache-dir-site-" + Guid.NewGuid().ToString("N"));
string cacheFolder = Path.Combine(Path.GetTempPath(), "cache-dir-cache-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(siteFolder);
string reportPath = Path.Combine(siteFolder, "report.txt");
WriteReport("quarterly figures, first draft\n");

try
{
    await RunScenarioAsync();
    return 0;
}
finally
{
    // After the client and server are disposed: the client holds a lock file in the cache folder.
    Directory.Delete(siteFolder, recursive: true);
    if (Directory.Exists(cacheFolder))
    {
        Directory.Delete(cacheFolder, recursive: true);
    }
}

async Task RunScenarioAsync()
{
    var serverOptions = new SurlServerOptions
    {
        ListenUrls = { "http://127.0.0.1:0" },
        RecordExchanges = true,
        AdditionalArguments = { "--directory", siteFolder },
    };
    await using SurlServer server = await SurlServer.StartAsync(serverOptions);
    await using CurlClient client = CurlClient.Create();

    bool isCacheUsed = scenario != "no-cache-dir";
    bool shouldRevalidate = scenario is "revalidate" or "changed";

    Console.WriteLine($"first: {await FetchAsync(isRevalidation: false)}");
    if (scenario is "changed" or "stale")
    {
        WriteReport("quarterly figures, final\n");
    }

    Console.WriteLine($"second: {await FetchAsync(isRevalidation: shouldRevalidate)}");
    int entryCount = isCacheUsed && Directory.Exists(cacheFolder) ? Directory.GetFiles(cacheFolder, "*.entry").Length : 0;
    Console.WriteLine($"entries: {entryCount}");

    // One fetch, described by what the server saw: how many answers it had given before and after.
    async Task<string> FetchAsync(bool isRevalidation)
    {
        int answersBefore = StatusLinesSent().Count;
        var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}report.txt")
        {
            ExtensionOptions = isCacheUsed ? [new("cache-dir", cacheFolder)] : [],
            Headers = isRevalidation ? [new("Cache-Control", "no-cache")] : [],
        };

        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = (await new StreamReader(body).ReadToEndAsync()).TrimEnd();

        List<string> newAnswers = StatusLinesSent().Skip(answersBefore).ToList();
        string serverSaid = newAnswers.Count == 0 ? "no request reached the server" : string.Join(", ", newAnswers);
        return $"{(int)response.StatusCode} \"{text}\" ({serverSaid})";
    }

    // The status line of every answer the server has written, in order.
    List<string> StatusLinesSent()
    {
        return server.Exchanges
            .SelectMany(exchange => exchange.Chunks)
            .Where(chunk => chunk.Direction == SurlExchangeDirection.Sent)
            .Select(chunk => Encoding.ASCII.GetString(chunk.Bytes.Span))
            .Where(text => text.StartsWith("HTTP/1.1 ", StringComparison.Ordinal))
            .Select(text => text.Split("\r\n")[0])
            .ToList();
    }
}

void WriteReport(string text)
{
    File.WriteAllText(reportPath, text);
    File.SetLastWriteTimeUtc(reportPath, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
}
