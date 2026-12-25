// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A person logs in to an app with an authorization code and PKCE, with no browser. Surl is the
// identity provider and the app's API, Curl.Api is the app, and the test plays the person.
// Run: dotnet run program.cs [-- <scenario>]
//   sign-in          the whole flow, the person logging in at the address the app shows (the default)
//   wrong-password   the same, with a password the provider refuses
//   id-token         the requests made one at a time, and the ID token's signature checked
//   late             a code kept for 61 seconds before it is exchanged
//   replay           a code exchanged twice, then the token the first exchange gave
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Buffers.Text;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Curl.Api.Options.Http;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "sign-in";

// The provider sends codes only to an address registered for the app, port included.
int redirectPort = FindFreePort();
string redirectUri = $"http://127.0.0.1:{redirectPort}/";
var clock = new MovableClock();
var serverOptions = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    SelfSigned = true,
    TimeProvider = clock,
    Accounts = { new SurlAccount("alice", "secret") },
    OAuth2PublicClients = { "notes" },
    OAuth2RedirectUris = { new SurlOAuth2RedirectUri("notes", redirectUri) },
    OAuth2Users = { new SurlOAuth2User("alice", new Dictionary<string, string> { ["email"] = "alice@example.com" }) },
};
serverOptions.Files["hello.txt"] = "hello from the notes server\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(serverOptions);
string issuer = server.BoundUrl.ToString().TrimEnd('/');

var trustServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = Encoding.ASCII.GetBytes(server.SelfSignedCertificatePem!) },
};
await using CurlClient client = CurlClient.Create();
using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));

switch (scenario)
{
    case "sign-in":
        await SignInAsync("secret");
        break;
    case "wrong-password":
        await SignInAsync("guess");
        break;
    case "id-token":
        await CheckIdTokenAsync();
        break;
    case "late":
        var lateProof = new ProofKey();
        string lateCode = await GetCodeAsync(lateProof);
        clock.Advance(TimeSpan.FromSeconds(61));
        Console.WriteLine($"after 61 seconds: {ErrorOf(await ExchangeAsync(lateCode, lateProof))}");
        break;
    case "replay":
        await ExchangeTwiceAsync();
        break;
    default:
        Console.WriteLine($"unknown scenario {scenario}");
        return 2;
}

return 0;

// The app and the person at once: the app waits for the redirect while the person logs in.
async Task SignInAsync(string password)
{
    var prompt = new SignInPrompt();
    var appRequest = new CurlRequest(HttpMethod.Get, $"{issuer}/hello.txt")
    {
        ExtensionOptions =
        [
            new("oauth2-pkce", $"{issuer}/oauth2/token"),
            new("oauth2-authorize-url", $"{issuer}/oauth2/authorize"),
            new("oauth2-client-id", "notes"),
            new("oauth2-redirect-port", $"{redirectPort}"),
            new("oauth2-token-cache", ""),
        ],
        StandardError = prompt,
        Tls = trustServerCertificate,
    };
    Task<CurlResponse> app = client.SendAsync(appRequest, deadline.Token);

    string address = await prompt.Address.WaitAsync(deadline.Token);
    Answer page = await SendAsync(LogInAt(address, password) with { Http = new CurlHttpOptions { FollowLocation = FollowLocation.All } });
    Console.WriteLine($"browser: {page.Status}");

    try
    {
        CurlResponse response = await app;
        await using Stream body = response.Body;
        Console.Write($"app: {response.StatusCode} {await new StreamReader(body).ReadToEndAsync()}");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"app: {failure.Code}: {failure.Message}");
    }
}

async Task CheckIdTokenAsync()
{
    var proof = new ProofKey();
    JsonElement tokens = await ExchangeAsync(await GetCodeAsync(proof), proof);
    string[] idToken = tokens.GetProperty("id_token").GetString()!.Split('.');

    using JsonDocument claims = JsonDocument.Parse(Base64Url.DecodeFromChars(idToken[1]));
    bool isFromThisIssuer = claims.RootElement.GetProperty("iss").GetString() == issuer;
    Console.WriteLine($"issuer is the server: {isFromThisIssuer}");
    foreach (string name in new[] { "sub", "aud", "nonce", "email" })
    {
        Console.WriteLine($"{name}: {claims.RootElement.GetProperty(name).GetString()}");
    }

    using ECDsa publicKey = await FetchSigningKeyAsync();
    byte[] signature = Base64Url.DecodeFromChars(idToken[2]);
    bool isSigned = publicKey.VerifyData(Encoding.ASCII.GetBytes($"{idToken[0]}.{idToken[1]}"), signature, HashAlgorithmName.SHA256);
    string changedClaims = Base64Url.EncodeToString("""{"sub":"mallory"}"""u8);
    bool isForgerySigned = publicKey.VerifyData(Encoding.ASCII.GetBytes($"{idToken[0]}.{changedClaims}"), signature, HashAlgorithmName.SHA256);
    Console.WriteLine($"signature holds: {isSigned}, with other claims: {isForgerySigned}");
}

// The public key is where the discovery document says, as an elliptic curve key on P-256.
async Task<ECDsa> FetchSigningKeyAsync()
{
    Answer discovery = await SendAsync(new CurlRequest(HttpMethod.Get, $"{issuer}/.well-known/openid-configuration"));
    using JsonDocument provider = JsonDocument.Parse(discovery.Text);
    Answer keySet = await SendAsync(new CurlRequest(HttpMethod.Get, provider.RootElement.GetProperty("jwks_uri").GetString()!));
    using JsonDocument keys = JsonDocument.Parse(keySet.Text);
    JsonElement key = keys.RootElement.GetProperty("keys").EnumerateArray().Single();
    return ECDsa.Create(new ECParameters
    {
        Curve = ECCurve.NamedCurves.nistP256,
        Q = new ECPoint
        {
            X = Base64Url.DecodeFromChars(key.GetProperty("x").GetString()!),
            Y = Base64Url.DecodeFromChars(key.GetProperty("y").GetString()!),
        },
    });
}

async Task ExchangeTwiceAsync()
{
    var proof = new ProofKey();
    string code = await GetCodeAsync(proof);
    JsonElement tokens = await ExchangeAsync(code, proof);
    string accessToken = tokens.GetProperty("access_token").GetString()!;
    var callApi = new CurlRequest(HttpMethod.Get, $"{issuer}/hello.txt")
    {
        Headers = [new("Authorization", $"Bearer {accessToken}")],
    };

    Console.WriteLine($"token before: {(await SendAsync(callApi)).Status}");
    Console.WriteLine($"second exchange: {ErrorOf(await ExchangeAsync(code, proof))}");
    Console.WriteLine($"token after: {(await SendAsync(callApi)).Status}");
}

// The first half by hand: log in and read the code out of the redirect without following it.
async Task<string> GetCodeAsync(ProofKey proof)
{
    string address = $"{issuer}/oauth2/authorize?response_type=code&client_id=notes"
        + $"&redirect_uri={Uri.EscapeDataString(redirectUri)}&scope=openid%20email&nonce=n-123"
        + $"&code_challenge={proof.Challenge}&code_challenge_method=S256";
    Answer redirect = await SendAsync(LogInAt(address, "secret"));
    string query = new Uri(redirect.Location!).Query;
    return query.TrimStart('?')
        .Split('&')
        .Single(field => field.StartsWith("code=", StringComparison.Ordinal))["code=".Length..];
}

// The second half: the code and the verifier, for an access token and an ID token.
async Task<JsonElement> ExchangeAsync(string code, ProofKey proof)
{
    string form = $"grant_type=authorization_code&client_id=notes&code={code}"
        + $"&redirect_uri={Uri.EscapeDataString(redirectUri)}&code_verifier={proof.Verifier}";
    Answer answer = await SendAsync(new CurlRequest(HttpMethod.Post, $"{issuer}/oauth2/token") { Body = Encoding.ASCII.GetBytes(form) });
    using JsonDocument json = JsonDocument.Parse(answer.Text);
    return json.RootElement.Clone();
}

static string ErrorOf(JsonElement answer) =>
    answer.TryGetProperty("error", out JsonElement error) ? error.GetString()! : "no error";

static CurlRequest LogInAt(string address, string password) => new(HttpMethod.Get, address)
{
    Authentication = new CurlAuthenticationOptions
    {
        UserName = "alice",
        Password = password,
        HttpAuthentication = HttpAuthenticationMethods.Basic,
    },
};

async Task<Answer> SendAsync(CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request with { Tls = trustServerCertificate }, deadline.Token);
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();
    string? location = response.Headers
        .Where(header => header.Key.Equals("Location", StringComparison.OrdinalIgnoreCase))
        .Select(header => header.Value)
        .FirstOrDefault();
    return new Answer(response.StatusCode, location, text);
}

static int FindFreePort()
{
    using var probe = new TcpListener(IPAddress.Loopback, 0);
    probe.Start();
    return ((IPEndPoint)probe.LocalEndpoint).Port;
}

record Answer(int Status, string? Location, string Text);

// The app's secret for one login, and the hash of it that goes out first (RFC 7636).
sealed class ProofKey
{
    public string Verifier { get; } = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    public string Challenge => Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(Verifier)));
}

// What the app writes for the person. The address is ready when the app flushes its message.
sealed class SignInPrompt : TextWriter
{
    private readonly StringBuilder message = new();
    private readonly TaskCompletionSource<string> address = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<string> Address => address.Task;

    public override Encoding Encoding => Encoding.UTF8;

    public override void Write(char value) => message.Append(value);

    public override void Flush()
    {
        string? shown = message.ToString()
            .Split('\n')
            .FirstOrDefault(line => line.StartsWith("https://", StringComparison.Ordinal));
        if (shown is not null)
        {
            address.TrySetResult(shown);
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
