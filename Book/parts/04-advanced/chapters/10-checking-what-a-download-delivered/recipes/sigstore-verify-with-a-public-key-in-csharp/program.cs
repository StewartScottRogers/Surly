// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// An installer's download step and its MSTest class. Curl.Api checks the download against its Sigstore bundle and the
// publisher's public key, with the sigstore-bundle, sigstore-key and sigstore-trusted-root extension options, which
// are `curl --sigstore-bundle` and its companions. Surl.Api serves the file.
// Run: dotnet run program.cs [-- --filter Name=<test method>]
#:sdk MSTest.Sdk@4.5.3
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Runtime.CompilerServices;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Surl.Api;

// The test host changes the current folder, so the one that holds the key and the bundle is remembered at the start.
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
public sealed class KeySignedDownloadTests
{
    private const string ReleasedContent = "tool 2.4.1, as released\n";
    private const string ChangedContent = "tool 2.4.1, as released, and something added\n";

    private static SurlServer server = null!;
    private static CurlClient client = null!;

    [ClassInitialize]
    public static async Task StartServerAndClient(TestContext context)
    {
        var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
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
    public async Task The_release_signed_with_the_publishers_key_is_downloaded()
    {
        string content = await DownloadAsync(SignedByKeyIn("release.pub"));

        Assert.AreEqual(ReleasedContent, content);
    }

    [TestMethod]
    public async Task A_file_the_named_key_did_not_sign_is_refused()
    {
        CurlException refusal = await ExpectRefusalAsync(SignedByKeyIn("other.pub"));

        Assert.AreEqual(60, (int)refusal.Code);
        StringAssert.Contains(refusal.Message, "signature does not verify with the key of --sigstore-key");
    }

    [TestMethod]
    public async Task A_changed_file_is_refused_because_its_digest_is_not_the_bundles()
    {
        await server.Files.PutAsync("/tool-2.4.1.bin", Encoding.UTF8.GetBytes(ChangedContent));

        CurlException refusal = await ExpectRefusalAsync(SignedByKeyIn("release.pub"));

        Assert.AreEqual(60, (int)refusal.Code);
        StringAssert.Contains(refusal.Message, "SHA-2 digest is not the bundle's message digest");
    }

    [TestMethod]
    public async Task An_identity_cannot_stand_in_for_the_key()
    {
        CurlException refusal = await ExpectRefusalAsync(SignedByIdentity("release@example.org"));

        Assert.AreEqual(60, (int)refusal.Code);
        StringAssert.Contains(refusal.Message, "the bundle is signed with a managed key");
    }

    [TestMethod]
    public async Task A_key_and_an_identity_together_are_a_usage_error()
    {
        CurlException refusal = await ExpectRefusalAsync(SignedByKeyIn("release.pub"), SignedByIdentity("release@example.org"));

        Assert.AreEqual(2, (int)refusal.Code);
    }

    private static KeyValuePair<string, string?> SignedByKeyIn(string publicKeyFile) => new("sigstore-key", FileBesideTheProgram(publicKeyFile));

    private static KeyValuePair<string, string?> SignedByIdentity(string identity) => new("sigstore-identity", identity);

    private static async Task<CurlException> ExpectRefusalAsync(params KeyValuePair<string, string?>[] signerChecks)
    {
        return await Assert.ThrowsExactlyAsync<CurlException>(() => DownloadAsync(signerChecks));
    }

    // Names the bundle, the log to trust and who must have signed, and reads the whole body.
    private static async Task<string> DownloadAsync(params KeyValuePair<string, string?>[] signerChecks)
    {
        var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}tool-2.4.1.bin")
        {
            ExtensionOptions =
            [
                new("sigstore-bundle", FileBesideTheProgram("tool-2.4.1.bin.sigstore.json")),
                new("sigstore-trusted-root", FileBesideTheProgram("trusted-root.json")),
                .. signerChecks,
            ],
        };

        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        using var reader = new StreamReader(body);
        return await reader.ReadToEndAsync();
    }

    private static string FileBesideTheProgram(string name) => Path.Combine(StartFolder.Path, name);
}
