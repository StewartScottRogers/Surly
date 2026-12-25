// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An MSTest class that checks which OpenTelemetry spans a client sent. Surl receives them in the
// test's own process, so there is no collector to run. The client is Curl.Api with its otel-endpoint
// option; one test posts an export itself, as a client's background exporter would.
// Run: dotnet run receive-spans.cs [-- --filter Name=<test method>]
#:sdk MSTest.Sdk@4.5.3
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using System.Text.Json;
using Curl.Api;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Surl.Api;
using Surl.Protocol.Abstractions;

[TestClass]
public sealed class SentSpansTests
{
    private const string TestTraceId = "4bf92f3577b34da6a3ce929d0e0e4736";
    private const string ClientSpanId = "00f067aa0ba902b7";

    private static readonly StoreName ReceivedTelemetry = new("otlp");

    [TestMethod]
    public async Task The_clients_request_is_one_span_in_the_tests_trace()
    {
        await using SurlServer server = await StartServerAsync(ReceivingSpans());

        int status = await FetchTracedAsync(server, "hello.txt");

        Assert.AreEqual(200, status);
        JsonElement span = (await ReadSpansAsync(server, "trace_id", TestTraceId)).Single();
        Assert.AreEqual("GET", TextOf(span, "name"));
        Assert.AreEqual("client", TextOf(span, "kind"));
        Assert.AreEqual("unset", TextOf(span, "status_code"));
        Assert.AreEqual(ClientSpanId, TextOf(span, "span_id"));
        StringAssert.Contains(TextOf(span, "attributes"), $"{server.BoundUrl}hello.txt");
        StringAssert.Contains(TextOf(span, "resource_attributes"), "\"curl\"");
    }

    [TestMethod]
    public async Task Only_the_request_that_failed_is_an_error_span()
    {
        await using SurlServer server = await StartServerAsync(ReceivingSpans());

        await FetchTracedAsync(server, "hello.txt");
        await FetchTracedAsync(server, "missing.txt");

        JsonElement failed = (await ReadSpansAsync(server, "status", "error")).Single();
        StringAssert.Contains(TextOf(failed, "attributes"), $"{server.BoundUrl}missing.txt");
    }

    [TestMethod]
    public async Task A_span_sent_in_the_background_is_waited_for()
    {
        SurlServerOptions options = ReceivingSpans();
        options.RecordExchanges = true;
        await using SurlServer server = await StartServerAsync(options);

        Task sending = SendExportLaterAsync(server);
        await server.WaitForEventAsync(
            new SurlEventQuery { Kind = SurlEventKind.StoreChanged, StoreName = ReceivedTelemetry },
            TimeSpan.FromSeconds(30));

        JsonElement span = (await ReadSpansAsync(server, "service_name", "billing")).Single();
        Assert.AreEqual("charge card", TextOf(span, "name"));
        await sending;
    }

    [TestMethod]
    public async Task A_busy_receiver_loses_the_span_and_not_the_request()
    {
        SurlServerOptions options = ReceivingSpans();
        options.Faults.Add(SurlFault.ProtocolError("503 Busy") with { Scheme = "http", Path = "/v1/traces", Times = 1 });
        await using SurlServer server = await StartServerAsync(options);

        int status = await FetchTracedAsync(server, "hello.txt");

        Assert.AreEqual(200, status);
        Assert.IsEmpty(await ReadSpansAsync(server, "trace_id", TestTraceId));
    }

    [TestMethod]
    public async Task Without_the_receiver_there_is_no_store_to_read()
    {
        SurlServerOptions options = ReceivingSpans();
        options.OtlpReceiver = false;
        await using SurlServer server = await StartServerAsync(options);

        int status = await FetchTracedAsync(server, "hello.txt");

        Assert.AreEqual(200, status);
        await Assert.ThrowsExactlyAsync<SurlNotFoundException>(() => ReadSpansAsync(server, "trace_id", TestTraceId));
    }

    // The receiver asks for a login first, as for any POST; the tests let the client in without one.
    private static SurlServerOptions ReceivingSpans() => new()
    {
        ListenUrls = { "http://127.0.0.1:0" },
        AllowAnonymous = true,
        OtlpReceiver = true,
    };

    private static Task<SurlServer> StartServerAsync(SurlServerOptions options)
    {
        options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
        return SurlServer.StartAsync(options);
    }

    // The client under test: it takes the trace the test gives it and exports its span to the server.
    private static async Task<int> FetchTracedAsync(SurlServer server, string fileName)
    {
        var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{fileName}")
        {
            Headers = [new("traceparent", $"00-{TestTraceId}-{ClientSpanId}-01")],
            ExtensionOptions = [new("otel-endpoint", $"{server.BoundUrl}v1/traces")],
        };
        await using CurlClient client = CurlClient.Create();
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        await body.CopyToAsync(Stream.Null);
        return response.StatusCode;
    }

    private static async Task SendExportLaterAsync(SurlServer server)
    {
        const string Export = """
            {"resourceSpans":[{"resource":{"attributes":[{"key":"service.name","value":{"stringValue":"billing"}}]},
             "scopeSpans":[{"spans":[{"traceId":"5b8efff798038103d269b633813fc60c","spanId":"eee19b7ec3c1b174",
              "name":"charge card","kind":3,"startTimeUnixNano":"1","endTimeUnixNano":"2"}]}]}]}
            """;
        await Task.Delay(TimeSpan.FromMilliseconds(500));
        using var exporter = new HttpClient();
        using var content = new StringContent(Export, Encoding.UTF8, "application/json");
        using HttpResponseMessage answer = await exporter.PostAsync($"{server.BoundUrl}v1/traces", content);
        answer.EnsureSuccessStatusCode();
    }

    // read_spans answers only the spans that fit the filter, oldest first.
    private static async Task<JsonElement[]> ReadSpansAsync(SurlServer server, string filterName, string filterValue)
    {
        var filter = new Dictionary<string, StoreArgumentValue> { [filterName] = StoreArgumentValue.Text(filterValue) };
        SurlStoreResult result = await server.RunStoreOperationAsync(ReceivedTelemetry, "read_spans", filter);
        return result.Json.GetProperty("spans").EnumerateArray().ToArray();
    }

    private static string TextOf(JsonElement span, string field) => span.GetProperty(field).GetString()!;
}
