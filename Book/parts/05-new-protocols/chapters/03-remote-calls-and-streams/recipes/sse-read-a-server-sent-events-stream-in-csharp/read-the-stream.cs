// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An MSTest class that reads a Server-Sent Events stream through Curl.Api and checks that no event is lost
// when the connection drops and the reader reconnects with Last-Event-ID. Curl.Api has no setting for
// curl's --sse, so the reader parses the events and reconnects itself; one test runs the curl program
// with --sse against the same stream to compare. surl has no event server, so the stream comes from a
// stand-in the test hosts in process; one test shows what Surl.Api serves in its place.
// Run: dotnet run read-the-stream.cs [-- --filter Name=<test method>]
#:sdk MSTest.Sdk@4.5.3
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Curl.Api;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Surl.Api;

[TestClass]
public sealed class EventStreamTests
{
    private static StandInEventServer eventServer = null!;

    [ClassInitialize]
    public static void StartEventServer(TestContext context)
    {
        eventServer = StandInEventServer.Start();
    }

    [ClassCleanup]
    public static void StopEventServer()
    {
        eventServer.Dispose();
    }

    [TestInitialize]
    public void ForgetEarlierRequests()
    {
        eventServer.LastEventIdsReceived.Clear();
    }

    [TestMethod]
    public async Task No_event_is_lost_when_the_stream_drops_and_reconnects()
    {
        await using CurlClient client = CurlClient.Create();
        var reader = new EventStreamReader(client);

        EventStreamReading reading = await reader.ReadUntilTheServerStopsAsync($"{eventServer.Address}/ticks");

        CollectionAssert.AreEqual(
            new[] { "1 tick one", "2 message two\nlines", "3 tick three" },
            reading.Events.Select(serverSentEvent => serverSentEvent.ToString()).ToArray());
        CollectionAssert.AreEqual(new[] { "(none)", "2", "3" }, eventServer.LastEventIdsReceived.ToArray());
        Assert.AreEqual(TimeSpan.FromMilliseconds(100), reading.ReconnectionTime);
        Assert.AreEqual(HttpStatusCode.NoContent, reading.LastStatus);
    }

    [TestMethod]
    public async Task Curl_Api_alone_hands_back_the_stream_as_sent_and_once()
    {
        await using CurlClient client = CurlClient.Create();
        var request = new CurlRequest(HttpMethod.Get, $"{eventServer.Address}/ticks");

        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        string body = await new StreamReader(response.Body).ReadToEndAsync();

        Assert.AreEqual(StandInEventServer.FirstConnectionText, body);
        CollectionAssert.AreEqual(new[] { "(none)" }, eventServer.LastEventIdsReceived.ToArray());
    }

    [TestMethod]
    public async Task Curl_with_sse_writes_the_same_three_events()
    {
        var curlStart = new ProcessStartInfo(CurlOnPath())
        {
            ArgumentList = { "-s", "--sse", $"{eventServer.Address}/ticks" },
            RedirectStandardOutput = true,
        };

        using Process curl = Process.Start(curlStart)!;
        string written = await curl.StandardOutput.ReadToEndAsync();
        await curl.WaitForExitAsync();

        Assert.AreEqual(0, curl.ExitCode);
        Assert.AreEqual(
            "event: tick\nid: 1\ndata: one\n\nevent: message\nid: 2\ndata: two\ndata: lines\n\nevent: tick\nid: 3\ndata: three\n\n",
            written);
        CollectionAssert.AreEqual(new[] { "(none)", "2", "3" }, eventServer.LastEventIdsReceived.ToArray());
    }

    // The first curl on PATH, as a shell finds it. Process.Start("curl") on Windows looks in System32 before
    // PATH and finds the curl Windows ships, which has no --sse.
    private static string CurlOnPath()
    {
        string[] extensions = OperatingSystem.IsWindows()
            ? Environment.GetEnvironmentVariable("PATHEXT")!.Split(';')
            : [""];
        return Environment.GetEnvironmentVariable("PATH")!
            .Split(Path.PathSeparator)
            .SelectMany(folder => extensions.Select(extension => Path.Combine(folder, $"curl{extension}")))
            .First(File.Exists);
    }

    [TestMethod]
    public async Task An_error_status_is_not_reconnected()
    {
        await using CurlClient client = CurlClient.Create();
        var reader = new EventStreamReader(client);

        EventStreamReading reading = await reader.ReadUntilTheServerStopsAsync($"{eventServer.Address}/missing");

        Assert.AreEqual(0, reading.Events.Count);
        Assert.AreEqual(HttpStatusCode.NotFound, reading.LastStatus);
        Assert.AreEqual(1, eventServer.LastEventIdsReceived.Count);
    }

    [TestMethod]
    public async Task Surl_serves_event_text_as_plain_text_which_is_no_stream()
    {
        var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
        options.Files["events.txt"] = "id: 1\ndata: one\n\n"u8.ToArray();
        await using SurlServer surl = await SurlServer.StartAsync(options);
        await using CurlClient client = CurlClient.Create();
        var reader = new EventStreamReader(client);

        EventStreamReading reading = await reader.ReadUntilTheServerStopsAsync($"{surl.BoundUrl}events.txt");

        Assert.AreEqual(0, reading.Events.Count);
        Assert.AreEqual(HttpStatusCode.OK, reading.LastStatus);
        Assert.AreEqual("text/plain", reading.LastContentType);
        Assert.AreEqual(1, reading.ConnectionCount);
    }
}

// One event as the stream dispatched it.
public sealed record ServerSentEvent(string Id, string Type, string Data)
{
    public override string ToString() => $"{Id} {Type} {Data}";
}

public sealed record EventStreamReading(
    IReadOnlyList<ServerSentEvent> Events,
    int ConnectionCount,
    HttpStatusCode LastStatus,
    string LastContentType,
    TimeSpan ReconnectionTime);

// Reads an event stream through Curl.Api the way the WHATWG standard's EventSource does: every 200 answer of
// type text/event-stream is read to its end, then the reader waits the stream's retry time and asks again,
// naming the last event it dispatched in Last-Event-ID. Any other answer stops it.
public sealed class EventStreamReader(CurlClient client)
{
    private static readonly TimeSpan DefaultReconnectionTime = TimeSpan.FromSeconds(3);

    private readonly List<ServerSentEvent> events = [];
    private string lastEventId = "";
    private TimeSpan reconnectionTime = DefaultReconnectionTime;

    public async Task<EventStreamReading> ReadUntilTheServerStopsAsync(string streamUrl)
    {
        int connectionCount = 0;
        while (true)
        {
            connectionCount++;
            CurlResponse response = await client.SendAsync(StreamRequest(streamUrl), CancellationToken.None);
            string contentType = ContentTypeOf(response);
            bool isAnEventStream = response.StatusCode == (int)HttpStatusCode.OK && contentType == "text/event-stream";
            if (!isAnEventStream)
            {
                await response.Body.DisposeAsync();
                return new EventStreamReading(events, connectionCount, (HttpStatusCode)response.StatusCode, contentType, reconnectionTime);
            }

            await ReadEventsAsync(response.Body);
            await Task.Delay(reconnectionTime);
        }
    }

    private CurlRequest StreamRequest(string streamUrl)
    {
        List<KeyValuePair<string, string>> headers = [new("Accept", "text/event-stream"), new("Cache-Control", "no-cache")];
        bool hasSeenAnEventId = lastEventId != "";
        if (hasSeenAnEventId)
        {
            headers.Add(new("Last-Event-ID", lastEventId));
        }

        return new CurlRequest(HttpMethod.Get, streamUrl) { Headers = headers };
    }

    private static string ContentTypeOf(CurlResponse response)
    {
        string? contentType = response.Headers
            .Where(header => header.Key.Equals("Content-Type", StringComparison.OrdinalIgnoreCase))
            .Select(header => header.Value)
            .FirstOrDefault();
        return contentType?.Split(';')[0].Trim() ?? "";
    }

    // An event is dispatched at the empty line that ends it; lines after the last empty line, an event the
    // dropped connection cut off, are thrown away, and so is its id.
    private async Task ReadEventsAsync(Stream body)
    {
        using var lines = new StreamReader(body, Encoding.UTF8);
        string eventIdSoFar = lastEventId;
        string eventType = "";
        var data = new StringBuilder();
        while (await lines.ReadLineAsync() is string line)
        {
            if (line == "")
            {
                lastEventId = eventIdSoFar;
                if (data.Length > 0)
                {
                    string eventData = data.ToString().TrimEnd('\n');
                    events.Add(new ServerSentEvent(lastEventId, eventType == "" ? "message" : eventType, eventData));
                }

                eventType = "";
                data.Clear();
                continue;
            }

            (string field, string value) = FieldOf(line);
            switch (field)
            {
                case "event":
                    eventType = value;
                    break;
                case "data":
                    data.Append(value).Append('\n');
                    break;
                case "id":
                    eventIdSoFar = value;
                    break;
                case "retry" when int.TryParse(value, out int milliseconds):
                    reconnectionTime = TimeSpan.FromMilliseconds(milliseconds);
                    break;
            }
        }
    }

    // "name: value" splits at the first colon, and one space after it is dropped. A comment starts with a colon,
    // so its field name is empty and it matches no field above.
    private static (string Field, string Value) FieldOf(string line)
    {
        int colon = line.IndexOf(':');
        if (colon < 0)
        {
            return (line, "");
        }

        string value = line[(colon + 1)..];
        return (line[..colon], value.StartsWith(' ') ? value[1..] : value);
    }
}

// A stand-in event server, because surl has none. GET /ticks with no Last-Event-ID: retry 100 ms, events 1 and 2
// (a comment and an unknown field among them), the start of event 9, then the connection drops. With
// Last-Event-ID 2: event 3, then it drops again. Any other GET /ticks: 204 No Content, which stops a reader.
// Any other path: 404. It records the Last-Event-ID of every request it reads.
public sealed class StandInEventServer : IDisposable
{
    public const string FirstConnectionText =
        "retry: 100\n" +
        ": a comment, which a reader drops\n" +
        "id: 1\nevent: tick\ndata: one\n\n" +
        "id: 2\ncolour: blue\ndata: two\ndata: lines\n\n" +
        "id: 9\ndata: cut off\n";

    private const string AfterEventTwoText = "id: 3\nevent: tick\ndata: three\n\n";

    private readonly TcpListener listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource stopping = new();

    public ConcurrentQueue<string> LastEventIdsReceived { get; } = new();

    public string Address => $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}";

    public static StandInEventServer Start()
    {
        var server = new StandInEventServer();
        server.listener.Start();
        _ = server.AcceptConnectionsAsync();
        return server;
    }

    private async Task AcceptConnectionsAsync()
    {
        while (!stopping.IsCancellationRequested)
        {
            TcpClient connection = await listener.AcceptTcpClientAsync(stopping.Token);
            _ = AnswerAsync(connection);
        }
    }

    private async Task AnswerAsync(TcpClient connection)
    {
        using TcpClient _ = connection;
        NetworkStream stream = connection.GetStream();
        (string path, string? lastEventId) = await ReadRequestAsync(stream);
        LastEventIdsReceived.Enqueue(lastEventId ?? "(none)");

        string answer = (path, lastEventId) switch
        {
            ("/ticks", null) => EventStreamHead() + FirstConnectionText,
            ("/ticks", "2") => EventStreamHead() + AfterEventTwoText,
            ("/ticks", _) => "HTTP/1.1 204 No Content\r\nConnection: close\r\n\r\n",
            _ => "HTTP/1.1 404 Not Found\r\nContent-Type: text/plain\r\nContent-Length: 15\r\nConnection: close\r\n\r\nno such stream\n",
        };
        await stream.WriteAsync(Encoding.UTF8.GetBytes(answer));
    }

    // No Content-Length: the stream has no end of its own, so the connection closing is what ends it.
    private static string EventStreamHead() =>
        "HTTP/1.1 200 OK\r\nContent-Type: text/event-stream\r\nCache-Control: no-cache\r\nConnection: close\r\n\r\n";

    private static async Task<(string Path, string? LastEventId)> ReadRequestAsync(NetworkStream stream)
    {
        var head = new StringBuilder();
        var buffer = new byte[4096];
        while (!head.ToString().Contains("\r\n\r\n"))
        {
            int count = await stream.ReadAsync(buffer);
            if (count == 0)
            {
                break;
            }

            head.Append(Encoding.ASCII.GetString(buffer, 0, count));
        }

        string[] lines = head.ToString().Split("\r\n");
        string path = lines[0].Split(' ')[1];
        string? lastEventId = lines
            .Where(line => line.StartsWith("Last-Event-ID:", StringComparison.OrdinalIgnoreCase))
            .Select(line => line["Last-Event-ID:".Length..].Trim())
            .FirstOrDefault();
        return (path, lastEventId);
    }

    public void Dispose()
    {
        stopping.Cancel();
        listener.Stop();
    }
}
