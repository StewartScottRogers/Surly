// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A sync job in a test: each GET carries the entity tag saved with the local copy as If-None-Match,
// and the server answers 304 Not Modified while the tag is current. The server runs on a clock the test moves.
// Run: dotnet run sync.cs -- <case>
//   changed      run, run again, rewrite a.txt five seconds later, run again (the default)
//   same-second  the same, but a.txt is rewritten with the clock not moved
//   deleted      run, delete b.txt on the server, run again
//   older        run, run again, rewrite a.txt with the clock moved five seconds back, run again
//   same-stamp   a.txt is rewritten with the same length and the clock not moved
//   tags         the changed case, printing each reply's status, ETag and Last-Modified beside the saved tag
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Surl.Api;

string caseName = args.Length > 0 ? args[0] : "changed";

// The server: two files in memory, and a clock of the test's own, so file times do not depend on when it runs.
var clock = new TestClock(new DateTimeOffset(2024, 1, 2, 15, 4, 5, TimeSpan.Zero));
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    TimeProvider = clock,
    RecordExchanges = true,
};
options.Files["a.txt"] = "alpha\n"u8.ToArray();
options.Files["b.txt"] = "beta\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();

// The local side: each file's content and the ETag it came with.
// Each copy is also written to disk, under local-<case>/.
var localCopies = new Dictionary<string, (string Text, string ETag)>();
string localFolder = Directory.CreateDirectory($"local-{caseName}").FullName;
bool shouldShowTags = caseName is "tags" or "older" or "same-second" or "same-stamp";
int requestCount = 0;

await SyncAsync(1);
await SyncAsync(2);
await ChangeTheServerBetweenRunsAsync();
await SyncAsync(3);
Console.WriteLine($"local a.txt: {localCopies["a.txt"].Text.TrimEnd()}");
Console.WriteLine($"local b.txt: {localCopies["b.txt"].Text.TrimEnd()}");

await PrintWhatTheServerAnsweredAsync();
return 0;

async Task ChangeTheServerBetweenRunsAsync()
{
    switch (caseName)
    {
        case "changed" or "tags":
            clock.Advance(TimeSpan.FromSeconds(5));
            await server.Files.PutAsync("/a.txt", "alpha, revised\n"u8.ToArray());
            Console.WriteLine("a.txt rewritten 5 s later");
            break;
        case "same-second":
            await server.Files.PutAsync("/a.txt", "alpha, revised\n"u8.ToArray());
            Console.WriteLine("a.txt rewritten in the same second");
            break;
        case "same-stamp":
            await server.Files.PutAsync("/a.txt", "ALPHA\n"u8.ToArray());
            Console.WriteLine("a.txt rewritten in the same second at the same length");
            break;
        case "older":
            clock.Advance(TimeSpan.FromSeconds(-5));
            await server.Files.PutAsync("/a.txt", "alpha, restored\n"u8.ToArray());
            Console.WriteLine("a.txt rewritten 5 s earlier");
            break;
        case "deleted":
            await server.Files.DeleteAsync("/b.txt");
            Console.WriteLine("b.txt deleted");
            break;
    }
}

// One run of the job: a GET for each file, with If-None-Match when a tag was saved.
async Task SyncAsync(int run)
{
    var report = new List<string>();
    foreach (string fileName in new[] { "a.txt", "b.txt" })
    {
        string outcome = await SyncOneFileAsync(fileName);
        report.Add(outcome);
    }

    Console.WriteLine($"run {run}: {string.Join(", ", report)}");
}

async Task<string> SyncOneFileAsync(string fileName)
{
    bool hasSavedCopy = localCopies.TryGetValue(fileName, out (string Text, string ETag) savedCopy);
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{fileName}")
    {
        Headers = hasSavedCopy ? [new("If-None-Match", savedCopy.ETag)] : [],
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    requestCount++;
    await using Stream body = response.Body;

    if (shouldShowTags)
    {
        string savedTag = hasSavedCopy ? savedCopy.ETag : "none";
        Console.WriteLine($"  {fileName}: {response.StatusCode}, ETag {HeaderOrNone(response, "ETag")}, Last-Modified {HeaderOrNone(response, "Last-Modified")}, saved {savedTag}");
    }

    switch (response.StatusCode)
    {
        case 304:
            return $"{fileName} unchanged";
        case 404:
            return $"{fileName} gone, local copy kept";
        case 200:
            await SaveTheFetchedCopyAsync(fileName, response, body);
            return $"{fileName} fetched";
        default:
            return $"{fileName} answered {response.StatusCode}, local copy kept";
    }
}

async Task SaveTheFetchedCopyAsync(string fileName, CurlResponse response, Stream body)
{
    string text = await new StreamReader(body).ReadToEndAsync();
    localCopies[fileName] = (text, HeaderOrNone(response, "ETag"));
    await File.WriteAllTextAsync(Path.Combine(localFolder, fileName), text);
}

// What the server sent: every reply head is in the recorded exchanges. The record can trail the
// client by a moment, so read it again until it holds a reply for every request, for up to 10 s.
async Task PrintWhatTheServerAnsweredAsync()
{
    string sentText = "";
    string receivedText = "";
    Stopwatch waited = Stopwatch.StartNew();
    while (waited.Elapsed.TotalSeconds < 10)
    {
        sentText = string.Concat(server.Exchanges.Select(exchange => Encoding.ASCII.GetString(exchange.Sent)));
        receivedText = string.Concat(server.Exchanges.Select(exchange => Encoding.ASCII.GetString(exchange.Received)));
        bool hasReplyForEveryRequest = CountOccurrences(sentText, "HTTP/1.1 ") >= requestCount;
        if (hasReplyForEveryRequest)
        {
            break;
        }

        await Task.Delay(100);
    }

    int getCount = CountOccurrences(receivedText, "GET /");
    int okCount = CountOccurrences(sentText, " 200 OK");
    int notModifiedCount = CountOccurrences(sentText, " 304 Not Modified");
    Console.WriteLine($"server answered: {getCount} GET, {okCount} with 200, {notModifiedCount} with 304");
}

static string HeaderOrNone(CurlResponse response, string headerName)
{
    return response.Headers.FirstOrDefault(header => header.Key == headerName).Value ?? "none";
}

static int CountOccurrences(string text, string phrase)
{
    int lengthWithoutPhrase = text.Replace(phrase, "").Length;
    return (text.Length - lengthWithoutPhrase) / phrase.Length;
}

// A clock that stands still until the test moves it.
sealed class TestClock(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset now = start;

    public override DateTimeOffset GetUtcNow() => now;

    public void Advance(TimeSpan by) => now += by;
}
