// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that reads a response's Cache-Status and Priority as typed values through Curl.Api, with
// the extension option structured-fields, which is `curl --structured-fields`, instead of parsing
// the header strings. Surl.Api sends no Structured Field with anything it serves and has no
// setting to add a response header (the Surl request, item 3), so the server is FieldsApi below,
// on System.Net.HttpListener, as the console recipe's sf-server.py is.
// Run: dotnet run program.cs [-- one-field|two-caches|broken|unstructured|plain|surl]
//   (no argument) fetch /page.txt and print every field Curl.Api parsed
//   one-field     read one field by name, in another case
//   two-caches    fetch a response with two Cache-Status lines
//   broken        fetch a response with a Priority that does not parse
//   unstructured  fetch a response with only a Cache-Control field
//   plain         fetch /page.txt without the option
//   surl          fetch a file from a Surl.Api server, which sends no Structured Field
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Net;
using System.Text;
using Curl.Api;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "";

if (scenario == "surl")
{
    return await FetchFromSurlAsync();
}

await using FieldsApi api = FieldsApi.Start();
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
}

return 0;

// The option is `curl --structured-fields`: a flag, so its value is null.
async Task<IReadOnlyDictionary<string, string>> FetchAsync(string path, bool withOption)
{
    var request = new CurlRequest(HttpMethod.Get, $"{api.BaseUrl}{path}")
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

// A Surl.Api server serving one file, which sends no Structured Field.
static async Task<int> FetchFromSurlAsync()
{
    var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
    options.Files["page.txt"] = "The page you asked for. Do not ask again.\n"u8.ToArray();
    await using var server = await SurlServer.StartAsync(options);
    await using CurlClient client = CurlClient.Create();
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}page.txt")
    {
        ExtensionOptions = [new("structured-fields", null)],
    };
    PrintAll(await ReadResultsAsync(client, request));
    return 0;
}

// A server that sends Structured Fields (RFC 9651), which Surl.Api cannot: every path answers
// 200 with the page and the fields listed for it, and any other path answers 404.
sealed class FieldsApi : IAsyncDisposable
{
    static readonly byte[] Page = Encoding.UTF8.GetBytes("The page you asked for. Do not ask again.\n");

    static readonly Dictionary<string, (string Name, string Value)[]> FieldsByPath = new()
    {
        // A cache hit with 30 seconds to live, sent at urgency 1, incrementally.
        ["/page.txt"] = [("Cache-Status", "ExampleCache; hit; ttl=30"), ("Priority", "u=1, i")],
        // Two caches on the path, each adding its own line.
        ["/two-caches"] = [("Cache-Status", "ExampleCache; fwd=uri-miss; stored"), ("Cache-Status", "OriginShield; hit; ttl=-5")],
        // A Priority that is not a valid Dictionary, beside a Cache-Status that is.
        ["/broken"] = [("Priority", "u=1.5.5"), ("Cache-Status", "ExampleCache; hit")],
        // Cache-Control is not a Structured Field, so it is not parsed.
        ["/unstructured"] = [("Cache-Control", "max-age=30")],
    };

    readonly HttpListener listener = new();
    readonly Task serving;

    public string BaseUrl { get; }

    FieldsApi(int port)
    {
        BaseUrl = $"http://127.0.0.1:{port}";
        listener.Prefixes.Add($"{BaseUrl}/");
        listener.Start();
        serving = ServeAsync();
    }

    public static FieldsApi Start()
    {
        var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        int freePort = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return new FieldsApi(freePort);
    }

    async Task ServeAsync()
    {
        while (listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await listener.GetContextAsync();
            }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException)
            {
                return;
            }
            Answer(context);
        }
    }

    static void Answer(HttpListenerContext context)
    {
        HttpListenerResponse response = context.Response;
        response.ContentType = "text/plain";
        byte[] body = Page;

        if (FieldsByPath.TryGetValue(context.Request.Url!.AbsolutePath, out var fields))
        {
            foreach (var (name, value) in fields)
            {
                response.Headers.Add(name, value);
            }
        }
        else
        {
            response.StatusCode = 404;
            body = [];
        }

        response.ContentLength64 = body.Length;
        response.OutputStream.Write(body);
        response.Close();
    }

    public async ValueTask DisposeAsync()
    {
        listener.Close();
        await serving;
    }
}
