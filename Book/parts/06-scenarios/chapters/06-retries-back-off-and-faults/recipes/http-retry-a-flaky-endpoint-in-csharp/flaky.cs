// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves a file with Surl.Api that answers its first two requests 503, and fetches it with
// Curl.Api, retrying with a doubling wait. Run: dotnet run flaky.cs -- [retries] [path]
//   retries   how many retries the client may make (3 if not given; 0 for none)
//   path      the path to fetch (hello.txt if not given)
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Surl.Api;

int retriesAllowed = args.Length > 0 ? int.Parse(args[0]) : 3;
string path = args.Length > 1 ? args[1] : "hello.txt";

// The server: one file in memory, a rule that answers the first two requests for it 503,
// and a record of every event, so the program can count what the rule did afterwards.
var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
options.Faults.Add(SurlFault.ProtocolError("503") with { Scheme = "http", Path = "/hello.txt", Times = 2 });
await using SurlServer server = await SurlServer.StartAsync(options);

// The statuses curl --retry counts as transient. Any other status is the answer.
int[] transientStatuses = [408, 429, 500, 502, 503, 504];

// The client: the first attempt, then up to `retriesAllowed` retries, waiting 1 s, 2 s, 4 s... between them.
await using CurlClient client = CurlClient.Create();
int retries = 0;
int attempt = 1;
TimeSpan wait = TimeSpan.FromSeconds(1);
(int status, string body) = await FetchOnceAsync(attempt);
while (ShouldRetry(status))
{
    Console.WriteLine($", waiting {wait.TotalSeconds} s");
    await Task.Delay(wait);
    wait *= 2;
    retries++;
    attempt++;
    (status, body) = await FetchOnceAsync(attempt);
}

string attemptEnding = status == 200 ? $", {body}" : "\n";
Console.Write(attemptEnding);

// What each side counted: the client its retries, the server the times the rule answered.
Console.WriteLine($"retries: {retries}");
int timesApplied = server.FindEvents(new SurlEventQuery { Kind = SurlEventKind.FaultApplied }).Count;
Console.WriteLine($"fault applied: {timesApplied}");
SurlFaultRule rule = server.Faults.List().Single();
Console.WriteLine($"{rule.Id} remaining: {rule.Remaining}");

// Like curl -f: 22 for an error status, 0 otherwise.
return status >= 400 ? 22 : 0;

// One request, its body read to the end and disposed before the next; the line it starts is ended by the caller.
async Task<(int Status, string Body)> FetchOnceAsync(int attemptNumber)
{
    CurlResponse response = await client.SendAsync(
        new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}"), CancellationToken.None);
    await using Stream responseBody = response.Body;
    string text = await new StreamReader(responseBody).ReadToEndAsync();
    Console.Write($"attempt {attemptNumber}: {response.StatusCode} {response.ReasonPhrase}");
    return (response.StatusCode, text);
}

bool ShouldRetry(int lastStatus)
{
    bool isTransient = transientStatuses.Contains(lastStatus);
    bool hasRetriesLeft = retries != retriesAllowed;
    return isTransient && hasRetriesLeft;
}
