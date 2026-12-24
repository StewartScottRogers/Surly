// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A vault client and its MSTest class. The vault is an HTTP file store, played by Surl.Api; vault:// is
// the in-house scheme, which curl serves by handing each URL to the helper program curl-proto-vault.
// The helper's folder goes first on this process's PATH before the client is made, because the
// client looks for curl-proto-* programs on the PATH it finds then.
// Run: dotnet run program.cs [-- --filter Name=<test method>]
#:sdk MSTest.Sdk@4.5.3
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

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
public sealed class VaultClientTests
{
    private static SurlServer vault = null!;
    private static CurlClient client = null!;
    private static string vaultUrl = "";

    [ClassInitialize]
    public static async Task StartVaultAndClient(TestContext context)
    {
        string helperFolder = Path.Combine(StartFolder.Path, "helpers");
        MakeHelperRunnable(helperFolder);
        string inheritedPath = Environment.GetEnvironmentVariable("PATH") ?? "";
        Environment.SetEnvironmentVariable("PATH", helperFolder + Path.PathSeparator + inheritedPath);

        var options = new SurlServerOptions
        {
            ListenUrls = { "http://127.0.0.1:0" },
            AllowUploads = true,
            AllowAnonymous = true,
        };
        options.Files["reports/q3.txt"] = "quarterly figures\n"u8.ToArray();
        vault = await SurlServer.StartAsync(options);

        // The same host and port as the store's http:// address, under the in-house scheme.
        vaultUrl = "vault://" + vault.BoundUrl.Authority + "/";
        client = CurlClient.Create();
    }

    [ClassCleanup]
    public static async Task StopVaultAndClient()
    {
        await client.DisposeAsync();
        await vault.DisposeAsync();
    }

    [TestMethod]
    public async Task A_get_reaches_the_helper_and_returns_the_file_it_read_from_the_vault()
    {
        string body = await SendAsync(new CurlRequest(HttpMethod.Get, vaultUrl + "reports/q3.txt"));

        Assert.AreEqual("quarterly figures\n", body);
    }

    [TestMethod]
    public async Task A_put_reaches_the_helper_with_the_upload_and_the_vault_now_holds_it()
    {
        var request = new CurlRequest(HttpMethod.Put, vaultUrl + "reports/note.txt")
        {
            Body = CurlContent.FromBytes("draft note\n"u8.ToArray()),
        };

        string answer = await SendAsync(request);

        Assert.AreEqual("stored reports/note.txt\n", answer);
        SurlFileContents stored = await vault.Files.ReadAsync("/reports/note.txt");
        Assert.AreEqual("draft note\n", Encoding.UTF8.GetString(stored.Bytes.Span));
    }

    [TestMethod]
    public async Task A_file_the_vault_lacks_fails_with_the_helpers_message()
    {
        CurlException refusal = await Assert.ThrowsExactlyAsync<CurlException>(
            () => SendAsync(new CurlRequest(HttpMethod.Get, vaultUrl + "reports/q4.txt")));

        Assert.AreEqual(56, (int)refusal.Code);
        StringAssert.Contains(refusal.Message, "the vault has no reports/q4.txt");
    }

    [TestMethod]
    public async Task A_scheme_with_no_helper_is_refused_as_unsupported()
    {
        CurlException refusal = await Assert.ThrowsExactlyAsync<CurlException>(
            () => SendAsync(new CurlRequest(HttpMethod.Get, "ledger://127.0.0.1:1/reports/q3.txt")));

        Assert.AreEqual(1, (int)refusal.Code);
        StringAssert.Contains(refusal.Message, "Protocol \"ledger\" not supported");
    }

    // Sends the request and reads the whole body. A helper's error line becomes a CurlException.
    private static async Task<string> SendAsync(CurlRequest request)
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        return await new StreamReader(body).ReadToEndAsync();
    }

    // Elsewhere than Windows the sh script is the helper, so it must be executable.
    private static void MakeHelperRunnable(string helperFolder)
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }
        File.SetUnixFileMode(Path.Combine(helperFolder, "curl-proto-vault"),
            UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }
}
