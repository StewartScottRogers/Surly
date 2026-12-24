// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An MSTest class that tests a client which mirrors a WebDAV collection. Surl serves the collection
// from memory in the test's own process. The client is Curl.Api with its webdav-sync option.
// Run: dotnet run serve-collection.cs [-- --filter Name=<test method>]
#:sdk MSTest.Sdk@4.5.3
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Codes;
using Curl.Api.Errors;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Surl.Api;

[TestClass]
public sealed class WebDavClientTests
{
    private string mirrorFolder = "";

    [TestInitialize]
    public void MakeAMirrorFolder() => mirrorFolder = Directory.CreateTempSubdirectory("mirror-").FullName;

    [TestCleanup]
    public void RemoveTheMirrorFolder() => Directory.Delete(mirrorFolder, recursive: true);

    [TestMethod]
    public async Task The_mirror_holds_what_the_server_holds()
    {
        await using SurlServer server = await SurlServer.StartAsync(ACollection());

        string[] lines = await MirrorAsync(server);

        Assert.AreEqual(2, CountOf("downloaded", lines));
        Assert.AreEqual("Buy milk.\n", ReadMirrored("notes.txt"));
        Assert.AreEqual("Rome, day one.\n", ReadMirrored("photos/rome.txt"));
    }

    [TestMethod]
    public async Task Only_a_file_that_changed_on_the_server_is_fetched_again()
    {
        await using SurlServer server = await SurlServer.StartAsync(ACollection());
        await MirrorAsync(server);

        await server.Files.PutAsync("/notes.txt", "Buy milk and eggs.\n"u8.ToArray());
        string[] lines = await MirrorAsync(server);

        Assert.AreEqual(1, CountOf("downloaded", lines));
        Assert.AreEqual(1, CountOf("current", lines));
        Assert.AreEqual("Buy milk and eggs.\n", ReadMirrored("notes.txt"));
    }

    [TestMethod]
    public async Task A_sync_that_broke_off_is_finished_by_the_next_one()
    {
        SurlServerOptions options = ACollection();
        options.Faults.Add(SurlFault.ProtocolError("503 Busy") with
        {
            Scheme = "http",
            Command = "GET",
            Path = "/photos/rome.txt",
            Times = 1,
        });
        await using SurlServer server = await SurlServer.StartAsync(options);

        CurlException failure = await Assert.ThrowsExactlyAsync<CurlException>(() => MirrorAsync(server));
        string[] lines = await MirrorAsync(server);

        StringAssert.Contains(failure.Message, "The server answered GET /photos/rome.txt with 503");
        Assert.AreEqual(1, CountOf("current", lines));
        Assert.AreEqual(1, CountOf("downloaded", lines));
    }

    [TestMethod]
    public async Task With_an_account_the_listing_needs_its_login()
    {
        SurlServerOptions options = ACollection();
        options.Accounts.Add(new SurlAccount("alice", "s3cret"));
        await using SurlServer server = await SurlServer.StartAsync(options);

        CurlException refusal = await Assert.ThrowsExactlyAsync<CurlException>(() => MirrorAsync(server));

        StringAssert.Contains(refusal.Message, "The server answered PROPFIND with 401");
    }

    [TestMethod]
    public async Task Without_WebDav_the_listing_is_not_implemented()
    {
        SurlServerOptions options = ACollection();
        options.WebDav = false;
        options.AllowAnonymous = true;
        await using SurlServer server = await SurlServer.StartAsync(options);

        CurlException refusal = await Assert.ThrowsExactlyAsync<CurlException>(() => MirrorAsync(server));

        Assert.AreEqual(CurlCode.HttpReturnedError, refusal.Code);
        StringAssert.Contains(refusal.Message, "The server answered PROPFIND with 501");
    }

    // Reading needs no login until an account is added, so the options hold no loosening but WebDav.
    private static SurlServerOptions ACollection()
    {
        var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, WebDav = true };
        options.Files["notes.txt"] = "Buy milk.\n"u8.ToArray();
        options.Files["photos/rome.txt"] = "Rome, day one.\n"u8.ToArray();
        return options;
    }

    // The client under test; it answers one line per file: downloaded or current, a tab, the local path.
    private async Task<string[]> MirrorAsync(SurlServer server)
    {
        var request = new CurlRequest(HttpMethod.Get, server.BoundUrl.ToString())
        {
            ExtensionOptions = [new("webdav-sync", mirrorFolder)],
        };
        await using CurlClient client = CurlClient.Create();
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string report = await new StreamReader(body).ReadToEndAsync();
        return report.Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }

    private static int CountOf(string outcome, string[] lines) => lines.Count(line => line.StartsWith($"{outcome}\t"));

    private string ReadMirrored(string path) => File.ReadAllText(Path.Combine(mirrorFolder, path), Encoding.UTF8);
}
