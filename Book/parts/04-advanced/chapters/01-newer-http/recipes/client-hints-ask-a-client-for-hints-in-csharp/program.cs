// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Starts a Surl.Api server that asks for client hints and picks a page by them, sends it requests with
// different hints through Curl.Api, and reads which rule the server applied to each.
// Run: dotnet run program.cs [-- asked | misspelled | refused]
//   (no argument) a phone, a client that is not one, and a client that sends no hint
//   asked         ask for a hint curl does not send of its own accord
//   misspelled    a rule that names a file the server does not have
//   refused       a critical hint that is not asked for
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Surl.Api;
using Surl.Protocol.Abstractions;

const string MobileHint = "Sec-CH-UA-Mobile";
const string ModelHint = "Sec-CH-UA-Model";

string scenario = args.Length > 0 ? args[0] : "phone";
long lastSequenceSeen = 0;

SurlServerOptions options = ServeTheMenu();
switch (scenario)
{
    case "phone":
        options.AcceptClientHints.Add($"/menu.html={MobileHint}");
        options.ClientHintVariants.Add($"/menu.html={MobileHint}:?1=menu-phone.html");
        break;
    case "asked":
        options.AcceptClientHints.Add($"/menu.html={ModelHint}");
        options.CriticalClientHints.Add($"/menu.html={ModelHint}");
        options.ClientHintVariants.Add($"/menu.html={ModelHint}:*=menu-phone.html");
        break;
    case "misspelled":
        options.ClientHintVariants.Add($"/menu.html={MobileHint}:?1=menu-phnoe.html");
        break;
    case "refused":
        options.CriticalClientHints.Add($"/menu.html={ModelHint}");
        await PrintRefusalAsync(options);
        return 0;
    default:
        throw new ArgumentException($"unknown case {scenario}");
}

await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();
var menuRequest = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}menu.html");
CurlRequest requestWithCurlsHints = menuRequest with { ExtensionOptions = [new("client-hints", null)] };
CurlRequest requestFromAPhone = menuRequest with { Headers = [new(MobileHint, "?1")] };

switch (scenario)
{
    case "phone":
        await PrintAnswerAsync("a phone", requestFromAPhone);
        await PrintAnswerAsync("curl's own hints", requestWithCurlsHints);
        await PrintAnswerAsync("no hint", menuRequest);
        break;
    case "asked":
        await PrintAnswerAsync("first request", requestWithCurlsHints);
        await PrintAnswerAsync("second request", requestWithCurlsHints);
        await PrintAnswerAsync("hint added", menuRequest with { Headers = [new(ModelHint, "\"Surly 9\"")] });
        break;
    case "misspelled":
        await PrintAnswerAsync("a phone", requestFromAPhone);
        await PrintAnswerAsync("no hint", menuRequest);
        break;
}

return 0;

static SurlServerOptions ServeTheMenu()
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "http://127.0.0.1:0" },
        RecordExchanges = true,
    };
    options.Files["menu.html"] = "full menu\n"u8.ToArray();
    options.Files["menu-phone.html"] = "short menu\n"u8.ToArray();
    return options;
}

static async Task PrintRefusalAsync(SurlServerOptions options)
{
    try
    {
        await using SurlServer neverStarted = await SurlServer.StartAsync(options);
    }
    catch (SurlServerStartException refusal)
    {
        Console.WriteLine($"{nameof(SurlServerStartException)}: {refusal.Message.TrimEnd()}");
    }
}

async Task PrintAnswerAsync(string sender, CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    using var body = new StreamReader(response.Body);
    string page = (await body.ReadToEndAsync()).TrimEnd();
    Console.WriteLine($"{sender}: {response.StatusCode} {page}; {await DescribeAppliedRuleAsync()}");

    IEnumerable<string> hintHeaders = response.Headers
        .Where(header => header.Key is "Accept-CH" or "Critical-CH" or "Vary")
        .Select(header => $"  {header.Key}: {header.Value}");
    foreach (string hintHeader in hintHeaders)
    {
        Console.WriteLine(hintHeader);
    }
}

// The server publishes one event for each request to a path that has rules, whether one matched or not.
async Task<string> DescribeAppliedRuleAsync()
{
    var nextRuleEvent = new SurlEventQuery { Kind = SurlEventKind.ClientHintRuleApplied, AfterSequence = lastSequenceSeen };
    SurlEvent found = await server.WaitForEventAsync(nextRuleEvent, TimeSpan.FromSeconds(20), CancellationToken.None);
    lastSequenceSeen = found.Sequence;
    var applied = (ClientHintRuleAppliedEvent)found;
    bool hasMatched = applied.RuleNumber > 0;
    return hasMatched ? $"{applied.Field} is {applied.Value}" : "no rule matched";
}
