// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Checks what a client does when its access token, and later its refresh token, has expired, on a
// server clock the test moves. server.pem and server.key are in the folder.
// Run: dotnet run program.cs [-- <case>]
//   (none)       two calls 21 seconds apart: a sign-in, then a refresh
//   dead-token   the first access token, sent by hand 21 seconds later
//   next-day     the next call after the refresh token has expired
//   revoked      the next call after the server revoked the refresh token
//   copied       two calls from copies of one token cache
//   wrong-clock  an access token the server calls expired and the client does not
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Curl.Api;
using Curl.Api.Options.Authentication;
using Curl.Api.Options.Http;
using Surl.Api;
using Surl.Protocol.Abstractions;

string testCase = args.Length > 0 ? args[0] : "refresh";
int redirectPort = FindAFreePort();

var serverClock = new OffsetClock();
var options = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    Accounts = { new SurlAccount("alice", "s3cret") },
    OAuth2Users = { new SurlOAuth2User("alice") },
    OAuth2PublicClients = { "app" },
    OAuth2RedirectUris = { new SurlOAuth2RedirectUri("app", $"http://127.0.0.1:{redirectPort}/") },
    OAuth2TokenLifetime = testCase == "wrong-clock" ? TimeSpan.FromHours(1) : TimeSpan.FromSeconds(20),
    OAuth2RefreshLifetime = TimeSpan.FromDays(1),
    TimeProvider = serverClock,
};
options.Files["hello.txt"] = "hello from the API\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

await using CurlClient client = CurlClient.Create();
var trustTheServer = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem" },
};
DirectoryInfo tokenCache = Directory.CreateTempSubdirectory("tokens-");

Console.WriteLine($"first call: {await CallTheApiAsync(tokenCache)}");
switch (testCase)
{
    case "refresh":
        serverClock.Offset = TimeSpan.FromSeconds(21);
        Console.WriteLine($"21 seconds later: {await CallTheApiAsync(tokenCache)}");
        break;

    case "dead-token":
        string firstAccessToken = ReadTheAccessToken(tokenCache);
        Console.WriteLine($"by hand, at once: {await CallWithOneTokenAsync(firstAccessToken)}");
        serverClock.Offset = TimeSpan.FromSeconds(21);
        Console.WriteLine($"by hand, 21 seconds later: {await CallWithOneTokenAsync(firstAccessToken)}");
        break;

    case "next-day":
        serverClock.Offset = TimeSpan.FromDays(1);
        Console.WriteLine($"a day later: {await CallTheApiAsync(tokenCache)}");
        Console.WriteLine($"and again: {await CallTheApiAsync(tokenCache)}");
        break;

    case "revoked":
        var firstRefreshToken = new Dictionary<string, StoreArgumentValue> { ["id"] = StoreArgumentValue.Text("refresh-1") };
        await server.RunStoreOperationAsync(new StoreName("oauth2"), "revoke_refresh_token", firstRefreshToken);
        Console.WriteLine($"after the revocation: {await CallTheApiAsync(tokenCache)}");
        break;

    case "copied":
        DirectoryInfo copiedCache = Copy(tokenCache);
        Console.WriteLine($"from the cache: {await CallTheApiAsync(tokenCache)}");
        Console.WriteLine($"from its copy: {await CallTheApiAsync(copiedCache)}");
        copiedCache.Delete(recursive: true);
        break;

    case "wrong-clock":
        serverClock.Offset = TimeSpan.FromHours(2);
        Console.WriteLine($"server two hours ahead: {await CallTheApiAsync(tokenCache)}");
        break;
}

tokenCache.Delete(recursive: true);
return 0;

// The client under test: one request with the PKCE sign-in and a token cache. When it asks for a
// sign-in, the test plays the person. Says how the client got its token and what the API answered.
async Task<string> CallTheApiAsync(DirectoryInfo cache)
{
    var signInNotice = new SignInNotice();
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt")
    {
        ExtensionOptions =
        [
            new("oauth2-pkce", $"{server.BoundUrl}oauth2/token"),
            new("oauth2-authorize-url", $"{server.BoundUrl}oauth2/authorize"),
            new("oauth2-redirect-port", redirectPort.ToString()),
            new("oauth2-client-id", "app"),
            new("oauth2-token-cache", cache.FullName),
        ],
        StandardError = signInNotice,
        Tls = trustTheServer,
    };
    string accessTokenBefore = ReadTheAccessToken(cache);

    Task<CurlResponse> call = client.SendAsync(request, CancellationToken.None);
    bool isAskedToSignIn = await Task.WhenAny(call, signInNotice.Address) == signInNotice.Address;
    if (isAskedToSignIn)
    {
        await SignInAsAliceAsync(await signInNotice.Address);
    }

    string answer = await DescribeAsync(await call);
    bool hasANewToken = ReadTheAccessToken(cache) != accessTokenBefore;
    string tokenSource = isAskedToSignIn ? "signed in" : hasANewToken ? "refreshed" : "same token";
    return $"{tokenSource}, {answer}";
}

// What a person does in a browser: opens the address, logs in, and is sent back to the client.
async Task SignInAsAliceAsync(string address)
{
    var openTheAddress = new CurlRequest(HttpMethod.Get, address)
    {
        Authentication = new CurlAuthenticationOptions { UserName = "alice", Password = "s3cret" },
        Http = new CurlHttpOptions { FollowLocation = FollowLocation.All },
        Tls = trustTheServer,
    };
    CurlResponse page = await client.SendAsync(openTheAddress, CancellationToken.None);
    await page.Body.DisposeAsync();
}

async Task<string> CallWithOneTokenAsync(string accessToken)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt")
    {
        Authentication = new CurlAuthenticationOptions
        {
            XOAuth2Bearer = accessToken,
            HttpAuthentication = HttpAuthenticationMethods.Bearer,
        },
        Tls = trustTheServer,
    };
    return await DescribeAsync(await client.SendAsync(request, CancellationToken.None));
}

// The status and the file, or a refusal's body, which is its status line, 401 Unauthorized.
static async Task<string> DescribeAsync(CurlResponse response)
{
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();
    bool isServed = response.StatusCode == 200;
    return isServed ? $"200 {text.TrimEnd()}" : text.TrimEnd();
}

// The access token the client keeps, or an empty string before the first sign-in.
static string ReadTheAccessToken(DirectoryInfo cache)
{
    string cacheFile = Path.Combine(cache.FullName, "curl-oauth2-tokens.json");
    if (!File.Exists(cacheFile))
    {
        return "";
    }

    using JsonDocument tokens = JsonDocument.Parse(File.ReadAllText(cacheFile));
    return tokens.RootElement.GetProperty("entries")[0].GetProperty("access_token").GetString()!;
}

static DirectoryInfo Copy(DirectoryInfo cache)
{
    DirectoryInfo copy = Directory.CreateTempSubdirectory("tokens-");
    foreach (FileInfo file in cache.GetFiles())
    {
        file.CopyTo(Path.Combine(copy.FullName, file.Name));
    }

    return copy;
}

static int FindAFreePort()
{
    using var listener = new TcpListener(IPAddress.Loopback, 0);
    listener.Start();
    return ((IPEndPoint)listener.LocalEndpoint).Port;
}

// Where the client writes "To sign in, open this address in a browser:" and the address.
sealed class SignInNotice : StringWriter
{
    private readonly TaskCompletionSource<string> address = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<string> Address => address.Task;

    public override async Task WriteAsync(ReadOnlyMemory<char> notice, CancellationToken cancellationToken = default)
    {
        await base.WriteAsync(notice, cancellationToken);
        string? addressLine = notice.ToString().Split('\n').FirstOrDefault(line => line.StartsWith("https://"));
        if (addressLine is not null)
        {
            address.TrySetResult(addressLine);
        }
    }
}

sealed class OffsetClock : TimeProvider
{
    public TimeSpan Offset { get; set; }

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + Offset;
}
