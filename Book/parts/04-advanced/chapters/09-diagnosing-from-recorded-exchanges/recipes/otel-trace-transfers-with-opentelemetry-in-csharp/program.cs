// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test checks that a request through Curl.Api carries a traceparent, and that the span curl exports
// for it reaches a collector. The test reads the export as it was sent, so the program hosts its own with
// HttpListener: it keeps each POST it is sent and answers 200, as a real collector does.
// Run: dotnet run program.cs [-- <scenario>]
//   traced     one fetch with the extension option otel-endpoint (the default)
//   join       one fetch that joins a trace already running, given as a traceparent header
//   not-found  a fetch of a file that is not there
//   refused    a fetch from a port nothing listens on
//   untraced   one fetch without otel-endpoint
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "traced";

// The trace the test is part of in the join scenario: version 00, a trace-id, the parent-id it
// gives curl's span, and the flags 01, sampled (W3C Trace Context).
const string TestTraceId = "4bf92f3577b34da6a3ce929d0e0e4736";
const string ParentIdForCurl = "00f067aa0ba902b7";

var serverOptions = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
serverOptions.Files["hello.txt"] = Encoding.ASCII.GetBytes("hello from surl\n");
await using SurlServer server = await SurlServer.StartAsync(serverOptions);

using var collector = new StandInCollector();
string tracesUrl = collector.TracesUrl;

var request = new CurlRequest(HttpMethod.Get, scenario switch
{
    "not-found" => $"{server.BoundUrl}missing.txt",
    "refused" => $"http://127.0.0.1:{FreePort()}/hello.txt",
    _ => $"{server.BoundUrl}hello.txt",
});

if (scenario != "untraced")
{
    request = request with { ExtensionOptions = [new("otel-endpoint", tracesUrl)] };
}

if (scenario == "join")
{
    request = request with { Headers = [new("traceparent", $"00-{TestTraceId}-{ParentIdForCurl}-01")] };
}

try
{
    await using CurlClient client = CurlClient.Create();
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using (Stream body = response.Body)
    {
        await body.CopyToAsync(Stream.Null);
    }

    Console.WriteLine($"fetch: status {response.StatusCode}");
}
catch (CurlException failure)
{
    Console.WriteLine($"fetch: {failure.Code}");
}

// What the server was sent: the traceparent header, if any.
string? traceparentSent = null;
if (scenario != "refused")
{
    string received = Encoding.ASCII.GetString(server.Exchanges.Single().Received.ToArray());
    Match header = Regex.Match(received, @"\r\ntraceparent: ([^\r]*)\r\n");
    traceparentSent = header.Success ? header.Groups[1].Value : null;
    Console.WriteLine($"server got traceparent: {Describe(traceparentSent)}");
}

// What the collector was sent: one POST holding one span.
if (scenario == "untraced")
{
    Console.WriteLine($"collector got: {collector.Exports.Count} exports");
}
else
{
    string export = await collector.NextExportAsync(TimeSpan.FromSeconds(10));
    using JsonDocument document = JsonDocument.Parse(export);
    JsonElement span = document.RootElement
        .GetProperty("resourceSpans").EnumerateArray().Single()
        .GetProperty("scopeSpans").EnumerateArray().Single()
        .GetProperty("spans").EnumerateArray().Single();

    Console.WriteLine($"collector got: POST {collector.LastPath}, {collector.LastContentType}, 1 span");
    string traceId = span.GetProperty("traceId").GetString()!;
    string spanId = span.GetProperty("spanId").GetString()!;
    Console.WriteLine($"span: {span.GetProperty("name").GetString()}, kind {span.GetProperty("kind").GetInt32()}, {traceId.Length}-digit trace-id, {spanId.Length}-digit span-id");

    if (traceparentSent is not null)
    {
        string[] fields = traceparentSent.Split('-');
        Console.WriteLine($"span belongs to the request: trace-id {(fields[1] == traceId ? "same" : "different")}, span-id {(fields[2] == spanId ? "same" : "different")}");
    }

    foreach (JsonElement attribute in span.GetProperty("attributes").EnumerateArray())
    {
        string key = attribute.GetProperty("key").GetString()!;
        if (key is "http.request.method" or "http.response.status_code" or "error.type")
        {
            JsonElement value = attribute.GetProperty("value");
            Console.WriteLine($"  {key}: {(value.TryGetProperty("stringValue", out JsonElement text) ? text.GetString() : value.GetProperty("intValue").GetString())}");
        }
    }

    Console.WriteLine($"  status code: {(span.TryGetProperty("status", out JsonElement status) ? status.GetProperty("code").GetInt32().ToString() : "unset")}");
}

collector.Stop();
SurlExitCode stopCode = await server.StopAsync();
Console.WriteLine($"stopped: {stopCode}");
return 0;

// A traceparent is version-trace-id-parent-id-flags; say whether the sent one has that shape, and what the test gave.
string Describe(string? traceparent)
{
    if (traceparent is null)
    {
        return "none";
    }

    Match shape = Regex.Match(traceparent, "^00-([0-9a-f]{32})-([0-9a-f]{16})-([0-9a-f]{2})$");
    if (!shape.Success)
    {
        return "not valid";
    }

    string given = traceparent == $"00-{TestTraceId}-{ParentIdForCurl}-01" ? ", the one the test gave" : "";
    return $"version 00, 32-digit trace-id, 16-digit parent-id, flags {shape.Groups[3].Value}{given}";
}

static int FreePort()
{
    var listener = new TcpListener(IPAddress.Loopback, 0);
    listener.Start();
    int port = ((IPEndPoint)listener.LocalEndpoint).Port;
    listener.Stop();
    return port;
}

// An OTLP/HTTP collector in the test's own process: it keeps each export and answers 200 with the empty JSON object.
sealed class StandInCollector : IDisposable
{
    private readonly HttpListener listener = new();
    private readonly List<string> exports = [];
    private readonly SemaphoreSlim arrived = new(0);

    public StandInCollector()
    {
        int port = TcpPort();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();
        TracesUrl = $"http://127.0.0.1:{port}/v1/traces";
        _ = Task.Run(ServeAsync);
    }

    public string TracesUrl { get; }

    public string LastPath { get; private set; } = "";

    public string LastContentType { get; private set; } = "";

    public IReadOnlyList<string> Exports
    {
        get
        {
            lock (exports)
            {
                return exports.ToArray();
            }
        }
    }

    public async Task<string> NextExportAsync(TimeSpan wait)
    {
        if (!await arrived.WaitAsync(wait))
        {
            throw new TimeoutException("no span reached the collector");
        }

        lock (exports)
        {
            return exports[^1];
        }
    }

    public void Stop() => listener.Stop();

    public void Dispose() => listener.Close();

    private async Task ServeAsync()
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

            using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
            string body = await reader.ReadToEndAsync();
            LastPath = context.Request.Url!.AbsolutePath;
            LastContentType = context.Request.ContentType ?? "";
            lock (exports)
            {
                exports.Add(body);
            }

            // The export has arrived once it is kept, whether or not the sender stays for the answer.
            arrived.Release();
            await AnswerAsync(context.Response);
        }
    }

    // A client may hang up before it has read the whole answer; the next export must still be served.
    private static async Task AnswerAsync(HttpListenerResponse response)
    {
        response.StatusCode = 200;
        response.ContentType = "application/json";
        try
        {
            await response.OutputStream.WriteAsync("{}"u8.ToArray());
            response.Close();
        }
        // The hang-up, or the listener stopping mid-answer, shows as one of these two.
        catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException)
        {
            response.Abort();
        }
    }

    private static int TcpPort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        int port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }
}
