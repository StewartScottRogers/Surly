// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A device logs in with no browser: it shows a code and waits, and the test decides for the person.
// Surl is the identity provider and the device's API, on a clock the test moves; Curl.Api is the device.
// Run: dotnet run program.cs [-- <scenario>]
//   approve    approve the code for alice (the default)
//   deny       deny the code
//   expire     decide nothing, and move the server's clock past the code's 600 seconds
//   too-late   approve a code that has expired
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using System.Text.Json;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "approve";

var clock = new MovableClock();
var serverOptions = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    SelfSigned = true,
    TimeProvider = clock,
    Accounts = { new SurlAccount("alice", "secret") },
    OAuth2PublicClients = { "tv" },
};
serverOptions.Files["hello.txt"] = "hello to the television\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(serverOptions);
var oauth2Store = new StoreName("oauth2");

await using CurlClient client = CurlClient.Create();
using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));

// The device asks for its codes, shows the user code, and polls until someone has decided.
var screen = new DeviceScreen();
Task<CurlResponse> device = client.SendAsync(DeviceRequest(), deadline.Token);
string userCode = await screen.UserCode.WaitAsync(deadline.Token);

switch (scenario)
{
    case "approve":
        await DecideAsync("approve_device", account: "alice");
        await ReportDeviceAsync();
        await ShowTokenOwnerAsync();
        break;
    case "deny":
        await DecideAsync("deny_device");
        await ReportDeviceAsync();
        break;
    case "expire":
        clock.Advance(TimeSpan.FromSeconds(601));
        await ReportDeviceAsync();
        break;
    case "too-late":
        clock.Advance(TimeSpan.FromSeconds(601));
        await DecideAsync("approve_device", account: "alice");
        await ReportDeviceAsync();
        break;
    default:
        Console.WriteLine($"unknown scenario {scenario}");
        return 2;
}

return 0;

CurlRequest DeviceRequest() => new(HttpMethod.Get, $"{server.BoundUrl}hello.txt")
{
    ExtensionOptions =
    [
        new("oauth2-device", $"{server.BoundUrl}oauth2/token"),
        new("oauth2-device-url", $"{server.BoundUrl}oauth2/device"),
        new("oauth2-client-id", "tv"),
        new("oauth2-token-cache", ""),
    ],
    StandardError = screen,
    Tls = new CurlTlsOptions
    {
        Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = Encoding.ASCII.GetBytes(server.SelfSignedCertificatePem!) },
    },
};

// What the person does on their phone: approve_device or deny_device, by the code on the screen.
async Task DecideAsync(string operation, string? account = null)
{
    var arguments = new Dictionary<string, StoreArgumentValue> { ["user_code"] = StoreArgumentValue.Text(userCode) };
    if (account is not null)
    {
        arguments["account"] = StoreArgumentValue.Text(account);
    }

    try
    {
        await server.RunStoreOperationAsync(oauth2Store, operation, arguments);
    }
    catch (SurlStoreOperationRefusedException refusal)
    {
        Console.WriteLine($"{operation}: {refusal.Message}");
    }
}

async Task ReportDeviceAsync()
{
    try
    {
        CurlResponse response = await device;
        await using Stream body = response.Body;
        Console.Write($"device: {response.StatusCode} {await new StreamReader(body).ReadToEndAsync()}");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"device: {failure.Code}: {failure.Message}");
    }
}

async Task ShowTokenOwnerAsync()
{
    SurlStoreResult listed = await server.RunStoreOperationAsync(oauth2Store, "list_tokens");
    JsonElement token = listed.Json.GetProperty("tokens").EnumerateArray().Single();
    Console.WriteLine($"token: {token.GetProperty("subject").GetString()}, for {token.GetProperty("client").GetString()}");
}

// What the device shows the person. The user code is ready when the device flushes its message.
sealed class DeviceScreen : TextWriter
{
    private const string BeforeCode = "enter the code ";
    private readonly StringBuilder message = new();
    private readonly TaskCompletionSource<string> userCode = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<string> UserCode => userCode.Task;

    public override Encoding Encoding => Encoding.UTF8;

    public override void Write(char value) => message.Append(value);

    public override void Flush()
    {
        string shown = message.ToString();
        int codeStart = shown.IndexOf(BeforeCode, StringComparison.Ordinal);
        if (codeStart >= 0)
        {
            userCode.TrySetResult(shown[(codeStart + BeforeCode.Length)..].TrimEnd());
        }
    }
}

// The real clock plus whatever the test has added to it.
sealed class MovableClock : TimeProvider
{
    private TimeSpan added = TimeSpan.Zero;

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + added;

    public void Advance(TimeSpan duration) => added += duration;
}
