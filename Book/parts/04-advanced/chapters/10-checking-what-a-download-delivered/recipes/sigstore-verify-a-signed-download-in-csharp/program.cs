// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An installer's download step and its MSTest class. Curl.Api checks the download against its Sigstore
// bundle with the sigstore-bundle, sigstore-identity, sigstore-issuer and sigstore-trusted-root
// extension options, which are `curl --sigstore-bundle` and its companions, and the installer keeps the file
// only when the request succeeds. Surl.Api serves the file.
// Run: dotnet run program.cs [-- --filter Name=<test method>]
#:sdk MSTest.Sdk@4.5.3
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Runtime.CompilerServices;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Surl.Api;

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
public sealed class SignedDownloadTests
{
    private const string ReleasedContent = "tool 2.4.1, as released\n";
    private const string ChangedContent = "tool 2.4.1, as released, and something added\n";
    private const string ReleaseSigner = "release@example.org";
    private const string ReleaseIssuer = "https://issuer.example.org";

    private static string folder = null!;
    private static SurlServer server = null!;
    private static CurlClient client = null!;

    [ClassInitialize]
    public static async Task StartServerAndClient(TestContext context)
    {
        folder = StartFolder.Path;
        var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
        options.Files["tool-2.4.1.bin"] = Encoding.UTF8.GetBytes(ReleasedContent);
        server = await SurlServer.StartAsync(options);
        client = CurlClient.Create();
    }

    [ClassCleanup]
    public static async Task StopServerAndClient()
    {
        await client.DisposeAsync();
        await server.DisposeAsync();
    }

    [TestInitialize]
    public async Task ServeTheReleasedFile()
    {
        await server.Files.PutAsync("/tool-2.4.1.bin", Encoding.UTF8.GetBytes(ReleasedContent));
    }

    [TestMethod]
    public async Task The_release_signed_by_the_expected_identity_is_downloaded()
    {
        string content = await DownloadAsync(ReleaseSigner, ReleaseIssuer);

        Assert.AreEqual(ReleasedContent, content);
    }

    [TestMethod]
    public async Task A_file_signed_by_another_identity_is_refused()
    {
        CurlException refusal = await Assert.ThrowsExactlyAsync<CurlException>(
            () => DownloadAsync("someone@example.org", ReleaseIssuer));

        Assert.AreEqual(60, (int)refusal.Code);
        StringAssert.Contains(refusal.Message, "does not name the identity someone@example.org");
    }

    [TestMethod]
    public async Task A_file_from_another_issuer_is_refused()
    {
        CurlException refusal = await Assert.ThrowsExactlyAsync<CurlException>(
            () => DownloadAsync(ReleaseSigner, "https://accounts.example.com"));

        Assert.AreEqual(60, (int)refusal.Code);
        StringAssert.Contains(refusal.Message, "does not name the issuer https://accounts.example.com");
    }

    [TestMethod]
    public async Task A_changed_file_is_refused_because_its_digest_is_not_the_bundles()
    {
        await server.Files.PutAsync("/tool-2.4.1.bin", Encoding.UTF8.GetBytes(ChangedContent));

        CurlException refusal = await Assert.ThrowsExactlyAsync<CurlException>(
            () => DownloadAsync(ReleaseSigner, ReleaseIssuer));

        Assert.AreEqual(60, (int)refusal.Code);
        StringAssert.Contains(refusal.Message, "SHA-2 digest is not the bundle's message digest");
    }

    [TestMethod]
    public async Task A_bundle_without_an_identity_and_a_root_is_refused_before_anything_is_sent()
    {
        var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}tool-2.4.1.bin")
        {
            ExtensionOptions = [new("sigstore-bundle", Path.Combine(folder, "tool-2.4.1.bin.sigstore.json"))],
        };

        CurlException refusal = await Assert.ThrowsExactlyAsync<CurlException>(
            () => client.SendAsync(request, CancellationToken.None));

        Console.WriteLine($"code {(int)refusal.Code}: {refusal.Message}");
        Assert.AreEqual(2, (int)refusal.Code);
    }

    [TestMethod]
    public async Task A_file_that_is_not_a_bundle_is_refused_as_unreadable()
    {
        var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}tool-2.4.1.bin")
        {
            ExtensionOptions =
            [
                new("sigstore-bundle", Path.Combine(folder, "trusted-root.json")),
                new("sigstore-identity", ReleaseSigner),
                new("sigstore-trusted-root", Path.Combine(folder, "trusted-root.json")),
            ],
        };

        CurlException refusal = await Assert.ThrowsExactlyAsync<CurlException>(async () =>
        {
            CurlResponse response = await client.SendAsync(request, CancellationToken.None);
            await using Stream body = response.Body;
            await new StreamReader(body).ReadToEndAsync();
        });

        Assert.AreEqual(26, (int)refusal.Code);
        StringAssert.Contains(refusal.Message, "is not a readable Sigstore bundle");
    }

    // Sends the request with the four Sigstore options and reads the whole body. A failed check is a
    // CurlException, so a test that expects a refusal expects that exception.
    private static async Task<string> DownloadAsync(string identity, string issuer)
    {
        var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}tool-2.4.1.bin")
        {
            ExtensionOptions =
            [
                new("sigstore-bundle", Path.Combine(folder, "tool-2.4.1.bin.sigstore.json")),
                new("sigstore-identity", identity),
                new("sigstore-issuer", issuer),
                new("sigstore-trusted-root", Path.Combine(folder, "trusted-root.json")),
            ],
        };

        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        using var reader = new StreamReader(body);
        return await reader.ReadToEndAsync();
    }
}
