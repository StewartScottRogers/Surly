// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A TLS-SRP test server in-process: started with one account and no certificate, its accounts
// changed while it runs, and a CurlClient's attempt to log in.
// Run: dotnet run program.cs -- <scenario>
//   fetch     a CurlClient with the SRP options set fetches hello.txt
//   accounts  add, change and remove TLS-SRP accounts while the server runs
//   not-srp   the same calls on a server started without TLS-SRP
//   tls13     TLS-SRP with --tlsv1.3
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Tls;
using Surl.Api;

const string HandshakeFailed = "TLS handshake failed";

string scenario = args[0];

var log = new StringWriter();
SurlServerOptions options = CreateServerOptions(scenario, TextWriter.Synchronized(log));

SurlServer server;
try
{
    server = await SurlServer.StartAsync(options);
}
catch (SurlServerStartException refusal)
{
    Console.WriteLine($"server refused to start: {(int)refusal.ExitCode} {refusal.ExitCode}");
    Console.WriteLine(refusal.Lines[0]);
    return (int)refusal.ExitCode;
}

await using SurlServer _ = server;
Console.WriteLine($"serving {server.BoundUrl}");

if (scenario == "fetch")
{
    bool wasFetched = await TryFetchWithTlsSrpAsync(server);
    if (wasFetched)
    {
        return 0;
    }

    await ReportHandshakeFailureAsync(log);
    return 1;
}

// TlsSrpAccounts: the accounts a TLS-SRP handshake runs against, changed while the server runs.
SurlServerTlsSrpAccounts accounts = server.TlsSrpAccounts;
ReportAccountChange("add device-2", () => accounts.Add("device-2", "an0ther"));
ReportAccountChange("add device-2 again", () => accounts.Add("device-2", "other"));
ReportAccountChange("set device's password", () => accounts.SetPassword("device", "n3w-secret"));
ReportAccountChange("set nobody's password", () => accounts.SetPassword("nobody", "n3w-secret"));
ReportAccountRemoval("remove device", () => accounts.Remove("device"));
ReportAccountRemoval("remove device again", () => accounts.Remove("device"));
return 0;

static SurlServerOptions CreateServerOptions(string scenario, TextWriter log)
{
    var options = new SurlServerOptions { ListenUrls = { "https://127.0.0.1:0" }, Log = log };
    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
    if (scenario == "not-srp")
    {
        options.SelfSigned = true;
        return options;
    }

    // No property for TLS-SRP, so surl's own options go in AdditionalArguments.
    // --tlsuser with --tlspassword is one account and implies --tlsauthtype SRP; no certificate.
    options.AdditionalArguments.Add("--tlsuser");
    options.AdditionalArguments.Add("device");
    options.AdditionalArguments.Add("--tlspassword");
    options.AdditionalArguments.Add("s3cret");
    if (scenario == "tls13")
    {
        options.AdditionalArguments.Add("--tlsv1.3");
    }

    return options;
}

static async Task<bool> TryFetchWithTlsSrpAsync(SurlServer server)
{
    // Curl.Api's TLS-SRP options, as curl's --tlsauthtype, --tlsuser and --tlspassword.
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt")
    {
        Authentication = new CurlAuthenticationOptions
        {
            TlsAuthType = "SRP",
            TlsAuthUserName = "device",
            TlsAuthPassword = "s3cret",
        },
    };
    // VerifyPeer off, as curl -k: there is no certificate to verify.
    var tls = new CurlTlsOptions { Origin = new CurlTlsPeerOptions { VerifyPeer = false } };
    await using CurlClient client = CurlClient.Create(new CurlClientOptions { Tls = tls, Timeout = TimeSpan.FromSeconds(10) });
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        Console.WriteLine((int)response.StatusCode);
        return true;
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"client failed: {failure.Code}");
        return false;
    }
}

static async Task ReportHandshakeFailureAsync(StringWriter log)
{
    await WaitForLogLineAsync(log, HandshakeFailed);
    string line = log.ToString()
        .Split('\n')
        .First(logLine => logLine.Contains(HandshakeFailed));
    Console.WriteLine("server: " + WithoutLogPrefix(line));
}

// The server writes its log on its own thread, so the line may come a little after the failure.
static async Task WaitForLogLineAsync(StringWriter log, string text)
{
    for (int attempt = 0; attempt < 50; attempt++)
    {
        if (log.ToString().Contains(text))
        {
            return;
        }

        await Task.Delay(100);
    }
}

static string WithoutLogPrefix(string logLine)
{
    int messageStart = logLine.IndexOf("* ") + 2;
    return logLine[messageStart..].TrimEnd('\r');
}

static void ReportAccountChange(string description, Action change) =>
    ReportOutcome(description, () =>
    {
        change();
        return "done";
    });

static void ReportAccountRemoval(string description, Func<bool> removal) =>
    ReportOutcome(description, () => removal().ToString());

static void ReportOutcome(string description, Func<string> attempt)
{
    try
    {
        Console.WriteLine($"{description}: {attempt()}");
    }
    catch (Exception refusal) when (refusal is ArgumentException or InvalidOperationException)
    {
        Console.WriteLine($"{description}: {refusal.GetType().Name}");
    }
}
