// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Runs the same HttpClient code twice, once on .NET's own handler and once on Curl's engine through
// CurlHttpMessageHandler, and compares what each got. Run: dotnet run program.cs [-- <case>]
//   compare    GET hello.txt both ways (the default)
//   missing    GET a path the server does not have, then EnsureSuccessStatusCode
//   requests   what the server received from each handler, header names only
//   reuse      three GETs on one HttpClient: how many connections each handler opened
//   timeout    GET a path the server holds for 5 s, with HttpClient.Timeout at 1 s
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Diagnostics;
using System.Text;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

string caseName = args.Length > 0 ? args[0] : "compare";
bool isTimeoutCase = caseName == "timeout";
bool shouldEnsureSuccess = caseName == "missing";

var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
options.Files["slow.txt"] = "too late\n"u8.ToArray();
options.Faults.Add(SurlFault.Delay(TimeSpan.FromSeconds(5)) with { Stage = FaultStage.Command, Path = "/slow.txt" });
await using SurlServer server = await SurlServer.StartAsync(options);

// The first Curl.Api request in a process sets the engine up, which takes a few seconds: on a
// client of its own, so it shares no connection with what is compared.
await using (CurlClient warmUpClient = CurlClient.Create())
{
    var warmUpRequest = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt");
    CurlResponse warmUp = await warmUpClient.SendAsync(warmUpRequest, CancellationToken.None);
    await using (warmUp.Body) { }
}

await using CurlClient curl = CurlClient.Create();
var results = new List<string>();
foreach (string handlerName in new[] { "sockets", "curl" })
{
    // The only line that differs: which handler the HttpClient sends through.
    HttpMessageHandler handler = handlerName == "curl" ? new CurlHttpMessageHandler(curl) : new SocketsHttpHandler();
    TimeSpan timeout = TimeSpan.FromSeconds(isTimeoutCase ? 1 : 30);
    using var http = new HttpClient(handler) { BaseAddress = server.BoundUrl, Timeout = timeout };

    if (isTimeoutCase)
    {
        await ShowTimeoutAsync(handlerName, http);
        continue;
    }

    int exchangesBefore = server.Exchanges.Count;
    string path = shouldEnsureSuccess ? "missing.txt" : "hello.txt";
    int requestCount = caseName == "reuse" ? 3 : 1;
    string result = "";
    for (int requestNumber = 0; requestNumber < requestCount; requestNumber++)
    {
        result = await FetchAsync(http, path, shouldEnsureSuccess);
    }

    results.Add(result);
    switch (caseName)
    {
        case "requests":
            string requestSummary = await DescribeNewestRequestAsync(server);
            Console.WriteLine($"{handlerName}: {requestSummary}");
            break;
        case "reuse":
            int connectionCount = server.Exchanges.Count - exchangesBefore;
            Console.WriteLine($"{handlerName}: {requestCount} requests, {connectionCount} connection(s)");
            break;
        default:
            Console.WriteLine($"{handlerName}: {result}");
            break;
    }
}

if (caseName is "compare" or "missing")
{
    bool isSameAnswer = results[0] == results[1];
    Console.WriteLine($"same answer: {(isSameAnswer ? "yes" : "no")}");
}

return 0;

// The code under test, written against HttpClient only: it knows nothing of the handler underneath.
static async Task<string> FetchAsync(HttpClient http, string path, bool shouldEnsureSuccess)
{
    using HttpResponseMessage response = await http.GetAsync(path);
    string body = await response.Content.ReadAsStringAsync();
    string status = $"{(int)response.StatusCode} {response.ReasonPhrase}";
    if (shouldEnsureSuccess)
    {
        try
        {
            response.EnsureSuccessStatusCode();
        }
        catch (HttpRequestException failure)
        {
            return $"{status}, EnsureSuccessStatusCode threw HttpRequestException {(int?)failure.StatusCode}";
        }
    }

    string contentType = $"{response.Content.Headers.ContentType}";
    long? contentLength = response.Content.Headers.ContentLength;
    return $"{status}, HTTP/{response.Version}, {contentType}, {contentLength} bytes, {body.TrimEnd()}";
}

static async Task ShowTimeoutAsync(string handlerName, HttpClient http)
{
    Stopwatch clock = Stopwatch.StartNew();
    try
    {
        await FetchAsync(http, "slow.txt", shouldEnsureSuccess: false);
        Console.WriteLine($"{handlerName}: answered");
    }
    catch (TaskCanceledException cancelled)
    {
        double seconds = clock.Elapsed.TotalSeconds;
        string elapsed = seconds is >= 0.9 and < 4 ? "1 to 4 s" : $"{seconds:F1} s";
        string innerName = cancelled.InnerException?.GetType().Name ?? "none";
        Console.WriteLine($"{handlerName}: {cancelled.GetType().Name} after {elapsed}, inner {innerName}");
    }
}

// The request line and header names of the request head the server received last, in the order sent.
// The record can trail the client by a moment, so read it again until it holds a whole head, for up to 10 s.
static async Task<string> DescribeNewestRequestAsync(SurlServer server)
{
    string received = Encoding.ASCII.GetString(server.Exchanges[^1].Received);
    Stopwatch waited = Stopwatch.StartNew();
    while (!received.Contains("\r\n\r\n") && waited.Elapsed.TotalSeconds < 10)
    {
        await Task.Delay(100);
        received = Encoding.ASCII.GetString(server.Exchanges[^1].Received);
    }

    string head = received.Split("\r\n\r\n")[0];
    string[] lines = head.Split("\r\n");
    string requestLine = lines[0];
    IEnumerable<string> headerNames = lines
        .Skip(1)
        .Select(header => header[..header.IndexOf(':')]);
    return $"{requestLine} | {string.Join(", ", headerNames)}";
}
