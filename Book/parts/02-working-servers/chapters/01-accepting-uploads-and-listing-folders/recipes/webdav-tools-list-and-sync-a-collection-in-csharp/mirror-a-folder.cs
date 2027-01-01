// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An MSTest class that mirrors a WebDAV folder tree with Curl.Api and its `webdav-sync` extension option,
// then checks that the local copy matches the server's own folder, share/, file for file.
// The WebDAV server is dav-server.py, a stand-in that can give bad answers; one test shows what Surl.Api answers without WebDav.
// Run: dotnet run mirror-a-folder.cs [-- --filter Name=<test method>]
#:sdk MSTest.Sdk@4.5.3
#:package Surly.Surl.Api@1.0.0
#:package Surly.Curl.Api@1.0.2

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Net;
using System.Net.Sockets;
using Curl.Api;
using Curl.Api.Errors;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Surl.Api;

// The test host changes the working directory, so the folder the recipe was run from is remembered
// first: dav-server.py and share/ are there.
internal static class StartFolder
{
    public static string Path { get; private set; } = "";

    [ModuleInitializer]
    public static void Remember()
    {
        Path = Directory.GetCurrentDirectory();
    }
}

[TestClass]
public sealed class WebDavMirrorTests
{
        private const int HttpReturnedErrorExitCode = 22;
    private const int WeirdServerReplyExitCode = 8;
    private const int WriteErrorExitCode = 23;
    private const int FailedInitExitCode = 2;

    private static readonly string ServerFolder = Path.Combine(StartFolder.Path, "share");

    private static Process davServer = null!;
    private static string davUrl = "";

    private string mirrorFolder = "";

    // Once for the class: the stand-in WebDAV server, on a free port, serving share/.
    [ClassInitialize]
    public static async Task StartDavServerAsync(TestContext context)
    {
        int port = FindFreePort();
        var startInfo = new ProcessStartInfo("python3") { UseShellExecute = false, WorkingDirectory = StartFolder.Path };
        startInfo.ArgumentList.Add(Path.Combine(StartFolder.Path, "dav-server.py"));
        startInfo.ArgumentList.Add(port.ToString());
        davServer = Process.Start(startInfo)!;
        davUrl = $"http://127.0.0.1:{port}/";
        await WaitUntilListeningAsync(port);
    }

    // Stops only the process this class started, by its own handle.
    [ClassCleanup]
    public static void StopDavServer()
    {
        davServer.Kill(entireProcessTree: true);
        davServer.Dispose();
    }

    [TestInitialize]
    public void ChooseAFreshMirrorFolder()
    {
        mirrorFolder = Path.Combine(Path.GetTempPath(), $"mirror-{Guid.NewGuid():N}");
    }

    [TestCleanup]
    public void RemoveTheMirror()
    {
        if (Directory.Exists(mirrorFolder))
        {
            Directory.Delete(mirrorFolder, recursive: true);
        }
    }

    [TestMethod]
    public async Task The_mirror_matches_the_servers_folder()
    {
        string[] lines = await SyncAsync(davUrl);

        string[] serverFiles = FilesUnder(ServerFolder);
        string[] mirrorFiles = FilesUnder(mirrorFolder);
        CollectionAssert.AreEqual(serverFiles, mirrorFiles);
        foreach (string relativePath in serverFiles)
        {
            CollectionAssert.AreEqual(
                File.ReadAllBytes(Path.Combine(ServerFolder, relativePath)),
                File.ReadAllBytes(Path.Combine(mirrorFolder, relativePath)),
                relativePath);
        }

        Assert.AreEqual(serverFiles.Length, lines.Length);
        Assert.IsTrue(lines.All(line => line.StartsWith("downloaded\t")));
    }

    [TestMethod]
    public async Task The_listing_names_each_entry_one_level_down()
    {
        string listing = await ListAsync(davUrl);

        const string Modified = "Mon, 01 Dec 2025 09:00:00 GMT";
        Assert.AreEqual(
            $"collection\t-\t{Modified}\t/\nfile\t28\t{Modified}\t/notes.txt\ncollection\t-\t{Modified}\t/photos/\n",
            listing);
    }

    [TestMethod]
    public async Task A_second_sync_downloads_nothing()
    {
        await SyncAsync(davUrl);

        string[] lines = await SyncAsync(davUrl);

        Assert.AreEqual(3, lines.Length);
        Assert.IsTrue(lines.All(line => line.StartsWith("current\t")));
    }

    [TestMethod]
    public async Task A_changed_file_is_replaced_and_an_extra_file_is_kept()
    {
        await SyncAsync(davUrl);
        string notes = Path.Combine(mirrorFolder, "notes.txt");
        string extra = Path.Combine(mirrorFolder, "extra.txt");
        File.WriteAllText(notes, "Buy milk and eggs.\n");
        File.WriteAllText(extra, "mine\n");

        string[] lines = await SyncAsync(davUrl);

        Assert.AreEqual(1, lines.Count(line => line.StartsWith("downloaded\t")));
        Assert.AreEqual(File.ReadAllText(Path.Combine(ServerFolder, "notes.txt")), File.ReadAllText(notes));
        Assert.AreEqual("mine\n", File.ReadAllText(extra));
    }

    [TestMethod]
    public async Task A_path_that_climbs_out_of_the_collection_is_refused()
    {
        var request = new CurlRequest(HttpMethod.Get, $"{davUrl}escape/") { ExtensionOptions = [new("webdav-sync", mirrorFolder)] };
        CurlException failure = await ExpectFailureAsync(() => SendAsync(request));

        Assert.AreEqual(WriteErrorExitCode, (int)failure.Code);
        StringAssert.Contains(failure.Message, "the copy is incomplete, refused /escape/../outside.txt");
        Assert.IsTrue(File.Exists(Path.Combine(mirrorFolder, "kept.txt")));
        Assert.IsFalse(File.Exists(Path.Combine(mirrorFolder, "outside.txt")));
        Assert.IsFalse(File.Exists(Path.Combine(Path.GetDirectoryName(mirrorFolder)!, "outside.txt")));
    }

    [TestMethod]
    public async Task A_listing_the_server_refuses_throws_with_the_status()
    {
        CurlException failure = await ExpectFailureAsync(() => ListAsync($"{davUrl}locked/"));

        Assert.AreEqual(HttpReturnedErrorExitCode, (int)failure.Code);
        StringAssert.Contains(failure.Message, "The server answered PROPFIND with 403, not 207 Multistatus");
    }

    [TestMethod]
    public async Task A_207_that_is_not_a_multistatus_document_throws()
    {
        CurlException failure = await ExpectFailureAsync(() => ListAsync($"{davUrl}garbled/"));

        Assert.AreEqual(WeirdServerReplyExitCode, (int)failure.Code);
        StringAssert.Contains(failure.Message, "The 207 Multistatus body was refused");
    }

    [TestMethod]
    public async Task List_and_sync_together_are_refused_before_anything_is_sent()
    {
        var request = new CurlRequest(HttpMethod.Get, davUrl)
        {
            ExtensionOptions = [new("webdav-list", null), new("webdav-sync", mirrorFolder)],
        };

        CurlException failure = await ExpectFailureAsync(() => SendAsync(request));

        Assert.AreEqual(FailedInitExitCode, (int)failure.Code);
        StringAssert.Contains(failure.Message, "--webdav-list and --webdav-sync cannot be used together");
    }

    [TestMethod]
    public async Task Surl_without_WebDav_answers_the_listing_501()
    {
        var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, AllowAnonymous = true };
        options.Files["notes.txt"] = "Buy milk.\n"u8.ToArray();
        await using SurlServer surl = await SurlServer.StartAsync(options);

        CurlException failure = await ExpectFailureAsync(() => ListAsync(surl.BoundUrl.ToString()));

        Assert.AreEqual(HttpReturnedErrorExitCode, (int)failure.Code);
        StringAssert.Contains(failure.Message, "The server answered PROPFIND with 501, not 207 Multistatus");
    }

    // The sync writes one line per file in the response body; returns those lines.
    private async Task<string[]> SyncAsync(string url)
    {
        var request = new CurlRequest(HttpMethod.Get, url) { ExtensionOptions = [new("webdav-sync", mirrorFolder)] };
        string body = await SendAsync(request);
        return body.Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }

    // The listing is the response body, one tab-separated line per entry.
    private static Task<string> ListAsync(string url)
    {
        var request = new CurlRequest(HttpMethod.Get, url) { ExtensionOptions = [new("webdav-list", null)] };
        return SendAsync(request);
    }

    private static async Task<string> SendAsync(CurlRequest request)
    {
        await using CurlClient client = CurlClient.Create();
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        return await new StreamReader(body).ReadToEndAsync();
    }

    private static async Task<CurlException> ExpectFailureAsync(Func<Task<string>> send)
    {
        try
        {
            await send();
        }
        catch (CurlException failure)
        {
            return failure;
        }

        throw new AssertFailedException("the transfer was expected to throw CurlException");
    }

    // Every file under a folder, as a path relative to it with / as the separator, in a fixed order.
    private static string[] FilesUnder(string folder) => Directory
        .EnumerateFiles(folder, "*", SearchOption.AllDirectories)
        .Select(path => Path.GetRelativePath(folder, path).Replace('\\', '/'))
        .Order(StringComparer.Ordinal)
        .ToArray();

    private static int FindFreePort()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }

    private static async Task WaitUntilListeningAsync(int port)
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            try
            {
                using var probe = new TcpClient();
                await probe.ConnectAsync(IPAddress.Loopback, port);
                return;
            }
            catch (SocketException)
            {
                await Task.Delay(100);
            }
        }

        throw new InvalidOperationException("the stand-in WebDAV server never listened");
    }
}
