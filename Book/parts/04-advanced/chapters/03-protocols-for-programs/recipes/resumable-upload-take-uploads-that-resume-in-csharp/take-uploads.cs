// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An MSTest class that tests a client which resumes a broken upload. Surl takes the upload in the
// test's own process, breaks it on purpose, and lets it expire on a clock the test moves. The
// client is Curl.Api with its resumable-upload option; one test speaks the IETF draft by hand.
// Run: dotnet run take-uploads.cs [-- --filter Name=<test method>]
#:sdk MSTest.Sdk@4.5.3
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Curl.Api;
using Curl.Api.Codes;
using Curl.Api.Errors;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Surl.Api;
using Surl.Protocol.Abstractions;

[TestClass]
public sealed class ResumedUploadTests
{
    private const int BytesBeforeTheBreak = 400;

    private static readonly byte[] Report = Encoding.ASCII.GetBytes(string.Concat(Enumerable.Repeat("0123456789", 100)));

    [TestMethod]
    public async Task A_broken_upload_carries_on_from_where_it_stopped()
    {
        SurlServerOptions options = TakingResumableUploads();
        options.Faults.Add(BreakTheFirstAppend());
        options.RecordExchanges = true;
        await using SurlServer server = await SurlServer.StartAsync(options);

        int status = await UploadAsync(server);

        Assert.AreEqual(204, status);
        CollectionAssert.AreEqual(Report, await FetchAsync(server, "report.txt"));
        CollectionAssert.AreEqual(new[] { 0, BytesBeforeTheBreak }, OffsetsAppendedFrom(server));
    }

    [TestMethod]
    public async Task An_upload_that_expired_is_reported_as_incomplete()
    {
        var clock = new MovableClock();
        SurlServerOptions options = TakingResumableUploads();
        options.ResumableUploadLifetimeSeconds = 3600;
        options.TimeProvider = clock;
        options.Faults.Add(BreakTheFirstAppend());
        await using SurlServer server = await SurlServer.StartAsync(options);

        // The hour passes as the client comes back to ask how much the server kept.
        server.Faults.AddOverride(
            new SurlFaultScope { Scheme = "http", Command = "HEAD", Stage = FaultStage.Command },
            (point, cancellationToken) =>
            {
                clock.Advance(TimeSpan.FromHours(1));
                return ValueTask.FromResult<SurlFault?>(null);
            });

        CurlException failure = await Assert.ThrowsExactlyAsync<CurlException>(() => UploadAsync(server));

        Assert.AreEqual(CurlCode.HttpReturnedError, failure.Code);
        StringAssert.Contains(failure.Message, "The upload is incomplete: the server answered HEAD with 404");
    }

    [TestMethod]
    public async Task By_the_draft_an_append_must_start_where_the_server_stopped()
    {
        await using SurlServer server = await SurlServer.StartAsync(TakingResumableUploads());
        using var client = new HttpClient { BaseAddress = server.BoundUrl };

        using HttpResponseMessage created = await SendDraftPartAsync(client, HttpMethod.Put, "report.txt", "hello ", offset: null, isLast: false);
        string upload = created.Headers.Location!.ToString();
        using HttpResponseMessage misplaced = await SendDraftPartAsync(client, HttpMethod.Patch, upload, "world", offset: 3, isLast: true);
        using HttpResponseMessage finished = await SendDraftPartAsync(client, HttpMethod.Patch, upload, "world", offset: 6, isLast: true);

        Assert.AreEqual(HttpStatusCode.Conflict, misplaced.StatusCode);
        Assert.AreEqual("6", misplaced.Headers.GetValues("Upload-Offset").Single());
        Assert.AreEqual(HttpStatusCode.Created, finished.StatusCode);
        Assert.AreEqual("hello world", await client.GetStringAsync("report.txt"));
    }

    [TestMethod]
    public async Task Without_ResumableUploads_the_same_break_ends_the_upload()
    {
        SurlServerOptions options = TakingResumableUploads();
        options.ResumableUploads = false;
        options.Faults.Add(BreakTheFirstAppend() with { Command = "PUT" });
        await using SurlServer server = await SurlServer.StartAsync(options);

        CurlException failure = await Assert.ThrowsExactlyAsync<CurlException>(() => UploadAsync(server));

        Assert.AreEqual(CurlCode.RecvError, failure.Code);
    }

    [TestMethod]
    public async Task ResumableUploads_without_AllowUploads_does_not_start()
    {
        SurlServerOptions options = TakingResumableUploads();
        options.AllowUploads = false;

        await Assert.ThrowsAsync<ArgumentException>(() => SurlServer.StartAsync(options));
    }

    private static SurlServerOptions TakingResumableUploads() => new()
    {
        ListenUrls = { "http://127.0.0.1:0" },
        AllowUploads = true,
        AllowAnonymous = true,
        ResumableUploads = true,
    };

    private static SurlFault BreakTheFirstAppend() => SurlFault.DropConnection() with
    {
        Command = "PATCH",
        AfterReceivedBytes = BytesBeforeTheBreak,
        Times = 1,
    };

    // The client under test.
    private static async Task<int> UploadAsync(SurlServer server)
    {
        var upload = new CurlRequest(HttpMethod.Put, $"{server.BoundUrl}report.txt")
        {
            Body = CurlContent.FromBytes(Report),
            ExtensionOptions = [new("resumable-upload", null)],
        };
        await using CurlClient client = CurlClient.Create();
        CurlResponse response = await client.SendAsync(upload, CancellationToken.None);
        await response.Body.DisposeAsync();
        return response.StatusCode;
    }

    private static async Task<byte[]> FetchAsync(SurlServer server, string path)
    {
        using var client = new HttpClient { BaseAddress = server.BoundUrl };
        return await client.GetByteArrayAsync(path);
    }

    // The Upload-Offset of each PATCH the server was sent, in order.
    private static int[] OffsetsAppendedFrom(SurlServer server)
    {
        const string OffsetField = "Upload-Offset: ";
        return server.Exchanges
            .SelectMany(exchange => Encoding.ASCII.GetString(exchange.Received.ToArray()).Split("\r\n"))
            .Where(line => line.StartsWith(OffsetField))
            .Select(line => int.Parse(line[OffsetField.Length..]))
            .ToArray();
    }

    private static async Task<HttpResponseMessage> SendDraftPartAsync(
        HttpClient client, HttpMethod method, string path, string part, int? offset, bool isLast)
    {
        using var request = new HttpRequestMessage(method, path) { Content = new StringContent(part) };
        request.Headers.Add("Upload-Draft-Interop-Version", "6");
        request.Headers.Add("Upload-Complete", isLast ? "?1" : "?0");
        if (offset is not null)
        {
            request.Headers.Add("Upload-Offset", offset.ToString());
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/partial-upload");
        }

        return await client.SendAsync(request);
    }

    // The real clock plus whatever the test has added to it.
    private sealed class MovableClock : TimeProvider
    {
        private TimeSpan added = TimeSpan.Zero;

        public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + added;

        public void Advance(TimeSpan duration) => added += duration;
    }
}
