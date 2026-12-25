// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A proxy and an origin in one in-process server. The client sends four requests through the
// proxy; the test reads both listeners' recorded exchanges and proves which requests the proxy
// forwarded and which it refused.
// Run: dotnet run program.cs -- <free port> [<case>]
//   free port  a loopback port with nothing listening on it
//   (no case)  what the proxy did with each request, and what reached the origin
//   counts     the requests each listener recorded
//   reasons    the proxy's own account of each request, from its verbose log
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Surl.Api;
using Surl.Output;

string freePort = args[0];
string requestedCase = args.Length > 1 ? args[1] : "record";

// The origin (BoundUrls[0]) and, through AdditionalArguments, a proxy (BoundUrls[1]). RecordExchanges keeps the bytes.
// Log at Verbose is surl -v: the proxy writes what it did with each request.
var log = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    RecordExchanges = true,
    Log = TextWriter.Synchronized(log),
    LogLevel = LogLevel.Verbose,
};
options.AdditionalArguments.Add("--proxy");
options.AdditionalArguments.Add("http://127.0.0.1:0");
options.Files["orders.csv"] = "id,total\n1,40\n"u8.ToArray();
options.Files["stock.csv"] = "sku,count\nA1,4\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
Uri origin = server.BoundUrls[0];
Uri proxy = server.BoundUrls[1];

// The client: every request through the proxy. Two go to the origin; one to an address outside
// loopback; one to a loopback port where nothing listens.
string[] targets =
[
    $"{origin}orders.csv",
    $"{origin}stock.csv",
    "http://192.0.2.1/orders.csv",
    $"http://127.0.0.1:{freePort}/orders.csv",
];
await SendEveryRequestThroughProxyAsync(targets);

if (requestedCase == "reasons")
{
    await server.StopAsync();
    PrintProxyLogReasons();
    return 0;
}

List<RecordedRequest> requestsAtProxy = RequestsReceivedBy(proxy);
List<RecordedRequest> requestsAtOrigin = RequestsReceivedBy(origin);

if (requestedCase == "counts")
{
    int originRequestsWithVia = requestsAtOrigin.Count(request => HasProxyVia(request.Head));
    Console.WriteLine($"proxy listener: {requestsAtProxy.Count} requests; origin: {requestsAtOrigin.Count} requests, {originRequestsWithVia} with Via: 1.1 surl");
    return 0;
}

PrintWhatTheProxyDidWithEachRequest(requestsAtProxy, requestsAtOrigin);
return 0;

async Task SendEveryRequestThroughProxyAsync(string[] targetUrls)
{
    var proxyOptions = new CurlProxyOptions { Proxy = proxy.ToString() };
    await using CurlClient client = CurlClient.Create(new CurlClientOptions { Proxy = proxyOptions });
    foreach (string target in targetUrls)
    {
        CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, target), CancellationToken.None);
        await using Stream body = response.Body;
        await body.CopyToAsync(Stream.Null);
        Console.WriteLine($"client: {Label(target)} {response.StatusCode}");
    }
}

void PrintProxyLogReasons()
{
    IEnumerable<string> proxyDecisions = log
        .ToString()
        .Split('\n')
        .Where(line => line.Contains("* Forwarded ") || line.Contains("* Answered "));
    foreach (string line in proxyDecisions)
    {
        string decision = line[(line.IndexOf("* ") + 2)..].TrimEnd();
        Console.WriteLine($"log: {Label(decision).Replace(origin.Authority, "origin")}");
    }
}

// Every request head a listener received, with the status of the answer that followed it.
List<RecordedRequest> RequestsReceivedBy(Uri listener)
{
    return server.Exchanges
        .Where(exchange => exchange.ListenUrl == listener)
        .SelectMany(exchange => PairRequestsWithAnswers(exchange))
        .ToList();
}

List<RecordedRequest> PairRequestsWithAnswers(SurlExchangeRecord exchange)
{
    var requests = new List<RecordedRequest>();
    string? pendingHead = null;
    foreach (SurlExchangeChunk chunk in exchange.Chunks)
    {
        string text = Encoding.ASCII.GetString(chunk.Bytes.Span);
        bool isRequestHead = chunk.Direction == SurlExchangeDirection.Received
            && text.StartsWith("GET ", StringComparison.Ordinal);
        bool isAnswerToPendingHead = chunk.Direction == SurlExchangeDirection.Sent
            && pendingHead is not null
            && text.StartsWith("HTTP/1.1 ", StringComparison.Ordinal);

        if (isRequestHead)
        {
            pendingHead = text;
        }
        else if (isAnswerToPendingHead)
        {
            string status = text.Split(' ')[1];
            requests.Add(new RecordedRequest(pendingHead!, status));
            pendingHead = null;
        }
    }

    return requests;
}

bool HasProxyVia(string head) => head.Contains("\r\nVia: 1.1 surl\r\n");

// The proof: a request the proxy forwarded reached the origin, in origin form, with Via: 1.1 surl.
// A request it refused got its answer from the proxy and never reached the origin.
void PrintWhatTheProxyDidWithEachRequest(List<RecordedRequest> atProxy, List<RecordedRequest> atOrigin)
{
    foreach ((string head, string status) in atProxy)
    {
        // A request to a proxy is in absolute form: http://host:port/path
        string target = head.Split(' ')[1];
        bool reachedOrigin = DidReachOrigin(new Uri(target), atOrigin);
        string outcome = reachedOrigin
            ? "forwarded: the origin received it with Via"
            : "not passed on: the origin never received it";
        Console.WriteLine($"proxy: {Label(target)} answered {status}; {outcome}");
    }
}

bool DidReachOrigin(Uri target, List<RecordedRequest> atOrigin)
{
    bool isForOrigin = target.Authority == origin.Authority;
    bool hasViaTwinAtOrigin = atOrigin.Any(request =>
        request.Head.StartsWith($"GET {target.AbsolutePath} HTTP/1.1\r\n") && HasProxyVia(request.Head));
    return isForOrigin && hasViaTwinAtOrigin;
}

// Loopback addresses vary by run, so the output names them by role.
string Label(string text)
{
    return text
        .Replace(origin.ToString(), "origin/")
        .Replace($"http://127.0.0.1:{freePort}/", "nothing-listening/")
        .Replace($"127.0.0.1:{freePort}", "nothing-listening");
}

record RecordedRequest(string Head, string Status);
