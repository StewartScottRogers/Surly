// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An MSTest class that serves a list of events from Surl.Api's own event stream server and checks what a
// client makes of them: the order and names, resuming after a cut, events added while it waits, a login,
// and text the server refuses. The client here is Curl.Api with its sse option; put your own in its place.
// Run: dotnet run serve-events.cs [-- --filter Name=<test method>]
#:sdk MSTest.Sdk@4.5.3
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Options.Authentication;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Surl.Api;
using Surl.Protocol.Abstractions;

[TestClass]
public sealed class EventStreamServerTests
{
    // The stream's own text, as `surl --sse` reads it from a file. The last event too ends in a blank line.
    private const string OrdersFile = """
        retry: 100
        : orders of the day

        id: 1
        event: order
        data: placed

        id: 2
        event: order
        data: packed by Pat, who was in no hurry
        data: two boxes, one of them dented

        id: 3
        data: shipped


        """;

    // The same events as curl writes them.
    private const string EveryOrderEvent =
        "event: order\nid: 1\ndata: placed\n\n" +
        "event: order\nid: 2\ndata: packed by Pat, who was in no hurry\ndata: two boxes, one of them dented\n\n" +
        "event: message\nid: 3\ndata: shipped\n\n";

    private static readonly StoreName EventStreamStore = new("sse");

    // No test may wait for an event for ever.
    private readonly CancellationTokenSource timeLimit = new(TimeSpan.FromSeconds(40));

    [TestCleanup]
    public void ReleaseTimeLimit()
    {
        timeLimit.Dispose();
    }

    [TestMethod]
    public async Task A_client_reads_every_event_of_the_file_in_order()
    {
        await using SurlServer server = await SurlServer.StartAsync(ServeOrdersFile());

        string eventsRead = await ReadWholeStreamAsync(server, "orders");

        Assert.AreEqual(EveryOrderEvent, eventsRead);
    }

    [TestMethod]
    public async Task A_client_cut_off_inside_event_2_resumes_after_event_1()
    {
        SurlServerOptions options = ServeOrdersFile();
        options.Faults.Add(SurlFault.DropConnection() with { AfterBytes = 300, Close = FaultClose.Graceful, Times = 1 });
        await using SurlServer server = await SurlServer.StartAsync(options);

        string eventsRead = await ReadWholeStreamAsync(server, "orders");

        Assert.AreEqual(EveryOrderEvent, eventsRead);
        string[] resumedAfter = await ReadLastEventIdsReceivedAsync(server);
        CollectionAssert.AreEqual(new[] { "(none)", "1" }, resumedAfter);
    }

    [TestMethod]
    public async Task An_event_added_later_reaches_the_client_that_waits()
    {
        var options = new SurlServerOptions
        {
            ListenUrls = { "http://127.0.0.1:0" },
            EventStreams = [new SurlSseStream("/live", "id: 1\ndata: open for business\n\n", Open: true, RetryMilliseconds: 100)],
        };
        await using SurlServer server = await SurlServer.StartAsync(options);
        await using CurlClient client = CurlClient.Create();
        CurlResponse response = await client.SendAsync(ReadEvents(server, "live"), timeLimit.Token);
        using var stream = new StreamReader(response.Body);

        Assert.AreEqual("message 1 open for business", await ReadNextEventAsync(stream));

        await server.RunStoreOperationAsync(EventStreamStore, "add_event", new Dictionary<string, StoreArgumentValue>
        {
            ["path"] = StoreArgumentValue.Text("/live"),
            ["id"] = StoreArgumentValue.Text("2"),
            ["event"] = StoreArgumentValue.Text("notice"),
            ["data"] = StoreArgumentValue.Text("the soup is off"),
        }, timeLimit.Token);
        Assert.AreEqual("notice 2 the soup is off", await ReadNextEventAsync(stream));

        await server.RunStoreOperationAsync(EventStreamStore, "end_stream", new Dictionary<string, StoreArgumentValue>
        {
            ["path"] = StoreArgumentValue.Text("/live"),
        }, timeLimit.Token);
        Assert.AreEqual("", await stream.ReadToEndAsync(timeLimit.Token));
    }

    [TestMethod]
    public async Task With_an_account_the_stream_needs_its_login()
    {
        SurlServerOptions options = ServeOrdersFile();
        options.Accounts.Add(new SurlAccount("alice", "wonder"));
        await using SurlServer server = await SurlServer.StartAsync(options);
        await using CurlClient client = CurlClient.Create();
        CurlRequest withoutLogin = ReadEvents(server, "orders");
        CurlRequest withLogin = withoutLogin with
        {
            Authentication = new CurlAuthenticationOptions
            {
                UserName = "alice",
                Password = "wonder",
                HttpAuthentication = HttpAuthenticationMethods.Digest,
            },
        };

        CurlResponse refused = await client.SendAsync(withoutLogin, timeLimit.Token);
        await refused.Body.DisposeAsync();
        CurlResponse accepted = await client.SendAsync(withLogin, timeLimit.Token);
        string eventsRead = await new StreamReader(accepted.Body).ReadToEndAsync(timeLimit.Token);

        Assert.AreEqual(401, refused.StatusCode);
        Assert.AreEqual(EveryOrderEvent, eventsRead);
    }

    [TestMethod]
    public async Task Events_that_do_not_end_in_a_blank_line_refuse_the_start()
    {
        var options = new SurlServerOptions
        {
            ListenUrls = { "http://127.0.0.1:0" },
            EventStreams = [new SurlSseStream("/orders", "id: 1\ndata: placed\n")],
        };

        SurlServerStartException refusal = await Assert.ThrowsExactlyAsync<SurlServerStartException>(
            () => SurlServer.StartAsync(options));

        StringAssert.Contains(refusal.Message, "the last event is not followed by a blank line");
    }

    private static SurlServerOptions ServeOrdersFile() => new()
    {
        ListenUrls = { "http://127.0.0.1:0" },
        EventStreams = [new SurlSseStream("/orders", OrdersFile)],
    };

    // The client under test. sse makes Curl.Api read events and reconnect, as `curl --sse` does.
    private static CurlRequest ReadEvents(SurlServer server, string streamName) =>
        new(HttpMethod.Get, $"{server.BoundUrl}{streamName}") { ExtensionOptions = [new("sse", null)] };

    private async Task<string> ReadWholeStreamAsync(SurlServer server, string streamName)
    {
        await using CurlClient client = CurlClient.Create();
        CurlResponse response = await client.SendAsync(ReadEvents(server, streamName), timeLimit.Token);
        using var stream = new StreamReader(response.Body);
        return await stream.ReadToEndAsync(timeLimit.Token);
    }

    // One event as curl writes it: event, id and data lines, then an empty line.
    private async Task<string> ReadNextEventAsync(StreamReader stream)
    {
        var fieldValues = new List<string>();
        while (await stream.ReadLineAsync(timeLimit.Token) is { Length: > 0 } line)
        {
            fieldValues.Add(line[(line.IndexOf(": ", StringComparison.Ordinal) + 2)..]);
        }

        return string.Join(' ', fieldValues);
    }

    // What the server recorded for each stream it began, oldest first. An answer of 204 begins none.
    private async Task<string[]> ReadLastEventIdsReceivedAsync(SurlServer server)
    {
        SurlStoreResult record = await server.RunStoreOperationAsync(EventStreamStore, "read_connections", null, timeLimit.Token);
        return record.Json
            .GetProperty("connections")
            .EnumerateArray()
            .Select(connection => connection.GetProperty("last_event_id").GetString() ?? "(none)")
            .ToArray();
    }
}
