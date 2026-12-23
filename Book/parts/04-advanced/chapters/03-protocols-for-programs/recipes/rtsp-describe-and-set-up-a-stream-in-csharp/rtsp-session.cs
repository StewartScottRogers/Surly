// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An MSTest class that drives one RTSP session with Curl.Api against an in-process Surl.Api server.
// Each RTSP request is its own CurlRequest, so the test carries the session ID from SETUP to PLAY itself,
// then checks, in what the server recorded, that PLAY sent it.
// Run: dotnet run rtsp-session.cs [-- --filter Name=<test method>]
#:sdk MSTest.Sdk@4.5.3
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Options.Protocols;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Surl.Api;

[TestClass]
public sealed class RtspSessionTests
{
    private const string InterleavedTcpTransport = "RTP/AVP/TCP;unicast;interleaved=0-1";
    private const string SessionTheServerNeverGave = "0000000000000000";
    private const int StatusOk = 200;
    private const int StatusSessionNotFound = 454;

    private static SurlServer server = null!;
    private static string streamUrl = "";

    // Once for the class: an RTSP server with one file, recording what every client sends.
    [ClassInitialize]
    public static async Task StartServerAsync(TestContext context)
    {
        var options = new SurlServerOptions { ListenUrls = { "rtsp://127.0.0.1:0" }, RecordExchanges = true };
        options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
        server = await SurlServer.StartAsync(options);
        streamUrl = $"{server.BoundUrl}hello.txt";
    }

    [ClassCleanup]
    public static async Task StopServerAsync()
    {
        await server.DisposeAsync();
    }

    [TestMethod]
    public async Task Play_reuses_the_session_that_setup_returned()
    {
        await using CurlClient client = CurlClient.Create();

        RtspAnswer described = await SendAsync(client, RtspRequest.Describe);
        StringAssert.Contains(described.Body, "m=application 0 RTP/AVP 96");

        RtspAnswer setUp = await SendAsync(client, RtspRequest.Setup);
        Assert.AreEqual(StatusOk, setUp.StatusCode);
        string? sessionId = setUp.SessionId;
        Assert.IsNotNull(sessionId);
        Assert.AreEqual($"{sessionId};timeout=60", setUp.HeaderValue("Session"));

        RtspAnswer played = await SendAsync(client, RtspRequest.Play, sessionId);
        Assert.AreEqual(StatusOk, played.StatusCode);
        Assert.AreEqual(sessionId, played.HeaderValue("Session"));
        Assert.AreEqual(sessionId, SessionSentWithLastPlay());

        RtspAnswer tornDown = await SendAsync(client, RtspRequest.Teardown, sessionId);
        Assert.AreEqual(StatusOk, tornDown.StatusCode);
    }

    [TestMethod]
    public async Task Play_with_a_session_the_server_never_gave_is_refused()
    {
        await using CurlClient client = CurlClient.Create();
        await SendAsync(client, RtspRequest.Setup);

        RtspAnswer played = await SendAsync(client, RtspRequest.Play, SessionTheServerNeverGave);

        Assert.AreEqual(StatusSessionNotFound, played.StatusCode);
    }

    [TestMethod]
    public async Task Play_that_forgets_the_session_is_refused()
    {
        await using CurlClient client = CurlClient.Create();
        await SendAsync(client, RtspRequest.Setup);

        RtspAnswer played = await SendAsync(client, RtspRequest.Play);

        Assert.AreEqual(StatusSessionNotFound, played.StatusCode);
        Assert.IsNull(SessionSentWithLastPlay());
    }

    [TestMethod]
    public async Task Describe_answers_200_with_a_session_description()
    {
        await using CurlClient client = CurlClient.Create();

        RtspAnswer described = await SendAsync(client, RtspRequest.Describe);

        Assert.AreEqual("application/sdp", described.HeaderValue("Content-Type"));
        Assert.AreEqual(StatusOk, described.StatusCode);
    }

    // One RTSP request: CurlRtspOptions chooses it, and the HTTP method the request is built with is not sent.
    private static async Task<RtspAnswer> SendAsync(CurlClient client, RtspRequest method, string? sessionId = null)
    {
        string? transport = method == RtspRequest.Setup ? InterleavedTcpTransport : null;
        var request = new CurlRequest(HttpMethod.Get, streamUrl)
        {
            Rtsp = new CurlRtspOptions
            {
                Request = method,
                StreamUri = streamUrl,
                Transport = transport,
                SessionId = sessionId,
            },
        };

        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string bodyText = await new StreamReader(body).ReadToEndAsync();
        return new RtspAnswer(response, bodyText);
    }

    // The Session header of the last PLAY the server received, or null when it had none.
    private static string? SessionSentWithLastPlay()
    {
        string allReceived = string.Concat(server.Exchanges.Select(exchange => Encoding.ASCII.GetString(exchange.Received)));
        string lastPlayHead = allReceived
            .Split("\r\n\r\n", StringSplitOptions.RemoveEmptyEntries)
            .Last(requestHead => requestHead.StartsWith("PLAY "));
        string? sessionLine = lastPlayHead
            .Split("\r\n")
            .FirstOrDefault(headLine => headLine.StartsWith("Session: "));
        return sessionLine?["Session: ".Length..];
    }
}

// What one RTSP answer told the test: its status, its headers, its body, and the session ID libcurl read from it.
public sealed class RtspAnswer(CurlResponse response, string body)
{
    public int StatusCode => response.StatusCode;

    public string? SessionId => response.Info.RtspSessionId;

    public string Body => body;

    public string? HeaderValue(string name)
    {
        return response.Headers
            .Where(header => header.Key.Equals(name, StringComparison.OrdinalIgnoreCase))
            .Select(header => header.Value)
            .FirstOrDefault();
    }
}
