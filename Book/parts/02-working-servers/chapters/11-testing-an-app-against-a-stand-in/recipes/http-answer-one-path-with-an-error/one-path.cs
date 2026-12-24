// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A stand-in for the shop's back end that fails one path: a response override scoped to /rates
// answers 503 for every request under it, and every other path is served from the seeded files.
// Run: dotnet run one-path.cs [-- <case>]
//   (none)    the app's five requests and the status of each (the default)
//   asked     how many times the decision was asked, and about what
//   events    the fault events the server recorded
//   404       the same override answering 404 for a file that is there
//   unread    an answer surl cannot read: the request is served, and the server says why
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Collections.Concurrent;
using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "status";
bool shouldPrintEachResponse = scenario is "status" or "404" or "unread";

// The back end's files: prices, stock, and exchange rates in a folder of their own.
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    RecordExchanges = true,
};
options.Files["prices.json"] = """{"widget":4.5}"""u8.ToArray();
options.Files["stock.json"] = """{"widget":12}"""u8.ToArray();
options.Files["rates/eur.json"] = """{"eur":0.92}"""u8.ToArray();
options.Files["rates/usd.json"] = """{"usd":1}"""u8.ToArray();
options.Files["rates-archive.json"] = """{"eur":0.9}"""u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();

// The override: asked only at HTTP requests under /rates, at the command stage, and it always
// answers the same fault. The scope does the choosing; the decision needs no if.
string faultAnswer = scenario switch
{
    "404" => "404",
    "unread" => "abc",
    _ => "503",
};
var questionsAsked = new ConcurrentQueue<string>();
var ratesScope = new SurlFaultScope { Scheme = "http", Path = "/rates", Stage = FaultStage.Command };
string overrideId = server.Faults.AddOverride(
    ratesScope,
    (point, cancel) =>
    {
        questionsAsked.Enqueue($"{point.Command} {point.Path}");
        return ValueTask.FromResult<SurlFault?>(SurlFault.ProtocolError(faultAnswer));
    });

// The app's start-up: the five documents it reads, one after another.
string[] documentPaths = ["prices.json", "stock.json", "rates/eur.json", "rates/usd.json", "rates-archive.json"];
foreach (string documentPath in documentPaths)
{
    await FetchDocumentAsync(documentPath);
}

switch (scenario)
{
    case "asked":
        Console.WriteLine($"the decision was asked {questionsAsked.Count} times: {string.Join(", ", questionsAsked)}");
        break;
    case "events":
        PrintFaultEvents();
        break;
    case "unread":
        PrintHookFailures();
        break;
}

return 0;

async Task FetchDocumentAsync(string documentPath)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{documentPath}");
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();
    if (!shouldPrintEachResponse)
    {
        return;
    }

    Console.WriteLine($"GET /{documentPath}: {response.StatusCode} {response.ReasonPhrase}: {text.TrimEnd()}");
}

void PrintFaultEvents()
{
    List<FaultAppliedEvent> appliedFaults = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.FaultApplied })
        .Cast<FaultAppliedEvent>()
        .ToList();

    Console.WriteLine($"fault events: {appliedFaults.Count}");
    foreach (FaultAppliedEvent appliedFault in appliedFaults)
    {
        bool isTheOverride = appliedFault.RuleId == overrideId;
        Console.WriteLine($"{appliedFault.Kind} at {appliedFault.Stage} on {appliedFault.Target}, rule {appliedFault.RuleId} is the override: {isTheOverride}");
    }
}

void PrintHookFailures()
{
    List<HookFailedEvent> hookFailures = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.HookFailed })
        .Cast<HookFailedEvent>()
        .ToList();

    HookFailedEvent firstFailure = hookFailures[0];
    Console.WriteLine($"hook failures: {hookFailures.Count}; {firstFailure.Failure}: {firstFailure.Message}");
}
