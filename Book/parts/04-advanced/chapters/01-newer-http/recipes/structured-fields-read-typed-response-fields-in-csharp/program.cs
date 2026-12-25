// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that reads a response's Cache-Status and Priority as typed values through Curl.Api, with
// the extension option structured-fields, which is `curl --structured-fields`, instead of parsing
// the header strings. The server is a SurlServer whose ResponseHeaders add the fields to its answers.
// Run: dotnet run program.cs [-- one-field|two-caches|broken|unstructured|plain|none]
//   (no argument) fetch /page.txt and print every field Curl.Api parsed
//   one-field     read one field by name, in another case
//   two-caches    fetch a response with two Cache-Status lines
//   broken        fetch a response with a Priority that does not parse
//   unstructured  fetch a response with only a Cache-Control field
//   plain         fetch /page.txt without the option
//   none          fetch /plain.txt, which the server sends with no Structured Field
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "";

await using SurlServer server = await SurlServer.StartAsync(CreateServerOptions());
await using CurlClient client = CurlClient.Create();

switch (scenario)
{
    case "":
        PrintAll(await FetchAsync("/page.txt", withOption: true));
        break;
    case "one-field":
        IReadOnlyDictionary<string, string> found = await FetchAsync("/page.txt", withOption: true);
        Console.WriteLine($"urgency [{found["structured_field.priority"]}]");
        Console.WriteLine($"cache [{found["structured_field.Cache-Status"]}]");
        break;
    case "two-caches":
        PrintOne(await FetchAsync("/two-caches", withOption: true), "structured_field.cache-status");
        break;
    case "broken":
        PrintAll(await FetchAsync("/broken", withOption: true));
        break;
    case "unstructured":
        PrintAll(await FetchAsync("/unstructured", withOption: true));
        break;
    case "plain":
        PrintAll(await FetchAsync("/page.txt", withOption: false));
        break;
    case "none":
        PrintAll(await FetchAsync("/plain.txt", withOption: true));
        break;
}

return 0;

// Each item of ResponseHeaders is one `surl --add-header`: a path, then the field added to its answers
// as written, whether it parses or not. The same name twice is two lines.
static SurlServerOptions CreateServerOptions()
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "http://127.0.0.1:0" },
        ResponseHeaders =
        {
            // A cache hit with 30 seconds to live, sent at urgency 1, incrementally.
            "/page.txt=Cache-Status: ExampleCache; hit; ttl=30",
            "/page.txt=Priority: u=1, i",
            // Two caches on the path, each adding its own line.
            "/two-caches=Cache-Status: ExampleCache; fwd=uri-miss; stored",
            "/two-caches=Cache-Status: OriginShield; hit; ttl=-5",
            // A Priority that is not a valid Dictionary, beside a Cache-Status that is.
            "/broken=Priority: u=1.5.5",
            "/broken=Cache-Status: ExampleCache; hit",
            // Cache-Control is not a Structured Field, so it is not parsed.
            "/unstructured=Cache-Control: max-age=30",
        },
    };
    foreach (string name in new[] { "page.txt", "plain.txt", "two-caches", "broken", "unstructured" })
    {
        options.Files[name] = "The page you asked for. Do not ask again.\n"u8.ToArray();
    }

    return options;
}

// The option is `curl --structured-fields`: a flag, so its value is null.
async Task<IReadOnlyDictionary<string, string>> FetchAsync(string path, bool withOption)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl.ToString().TrimEnd('/')}{path}")
    {
        ExtensionOptions = withOption ? [new("structured-fields", null)] : [],
    };
    return await ReadResultsAsync(client, request);
}

// The values arrive when the transfer has ended, so read the body to its end first.
static async Task<IReadOnlyDictionary<string, string>> ReadResultsAsync(CurlClient client, CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    await new StreamReader(body).ReadToEndAsync();
    return response.ExtensionResults;
}

static void PrintAll(IReadOnlyDictionary<string, string> results)
{
    Console.WriteLine($"fields: [{results.GetValueOrDefault("structured_fields", "")}]");
    foreach (string name in results.Keys.Where(name => name.StartsWith("structured_field.")).Order())
    {
        Console.WriteLine($"{name} = {results[name]}");
    }
}

static void PrintOne(IReadOnlyDictionary<string, string> results, string name) =>
    Console.WriteLine(results.GetValueOrDefault(name, "not present"));
