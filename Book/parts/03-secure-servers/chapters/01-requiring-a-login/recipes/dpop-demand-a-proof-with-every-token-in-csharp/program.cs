// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Checks a client against a server that takes a token only with proof of its key (DPoP).
// server.pem, server.key, client.pem, thief.pem and rsa.pem are in the folder.
// Run: dotnet run program.cs [-- <case>]
//   (none)     a token the server issued: with its own key, with no proof and with another key
//   fixed      a token given to the server: bound to no key, then bound to one
//   nonce      a server that demands a nonce of its own in every proof
//   algorithm  a server that takes ES256 signatures alone
//   clock      a server whose clock is ten minutes ahead of the client's
//   no-token   a server with no token to take
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Curl.Api;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Protocol.Abstractions;

const string FixedToken = "t0ken";
string testCase = args.Length > 0 ? args[0] : "issued";

await using CurlClient client = CurlClient.Create();
var trustTheServer = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem" },
};

switch (testCase)
{
    case "issued":
        await CheckAnIssuedTokenAsync();
        break;
    case "fixed":
        await CheckAFixedTokenAsync();
        break;
    case "nonce":
        await CheckANonceAsync();
        break;
    case "algorithm":
        await CheckTheSignatureAlgorithmAsync();
        break;
    case "clock":
        await CheckASkewedClockAsync();
        break;
    case "no-token":
        await StartWithNoTokenToTakeAsync();
        break;
}

return 0;

async Task CheckAnIssuedTokenAsync()
{
    SurlServerOptions options = DpopServer();
    // An account makes the server ask for a login; the methods allowed leave a token as the only one.
    options.Accounts.Add(new SurlAccount("admin", "s3cret"));
    options.AuthenticationMethods.Add("bearer");
    options.OAuth2Clients.Add(new SurlOAuth2Client("app", "s3cret"));
    await using SurlServer server = await SurlServer.StartAsync(options);

    string token = await AskForATokenAsync(server, "client.pem");

    Console.WriteLine($"own key: {await CallTheApiAsync(server, token, "client.pem")}");
    Console.WriteLine($"no proof: {await CallTheApiAsync(server, token, keyFile: null)}");
    Console.WriteLine($"another key: {await CallTheApiAsync(server, token, "thief.pem")}");
    PrintWhatTheServerDecided(server);
}

async Task CheckAFixedTokenAsync()
{
    SurlServerOptions unboundOptions = DpopServerHoldingAFixedToken();
    await using SurlServer unbound = await SurlServer.StartAsync(unboundOptions);
    Console.WriteLine($"unbound, any key: {await CallTheApiAsync(unbound, FixedToken, "thief.pem")}");

    SurlServerOptions boundOptions = DpopServerHoldingAFixedToken();
    boundOptions.DpopBind.Add(ThumbprintOf("client.pem"));
    await using SurlServer bound = await SurlServer.StartAsync(boundOptions);
    Console.WriteLine($"bound, own key: {await CallTheApiAsync(bound, FixedToken, "client.pem")}");
    Console.WriteLine($"bound, another key: {await CallTheApiAsync(bound, FixedToken, "thief.pem")}");
}

async Task CheckANonceAsync()
{
    SurlServerOptions options = DpopServerHoldingAFixedToken();
    options.DpopNonce = true;
    await using SurlServer server = await SurlServer.StartAsync(options);

    Console.WriteLine(await CallTheApiAsync(server, FixedToken, "client.pem"));
    PrintWhatTheServerDecided(server);
}

async Task CheckTheSignatureAlgorithmAsync()
{
    SurlServerOptions options = DpopServerHoldingAFixedToken();
    options.DpopAlgorithms.Add("ES256");
    await using SurlServer server = await SurlServer.StartAsync(options);

    Console.WriteLine($"P-256 key: {await CallTheApiAsync(server, FixedToken, "client.pem")}");
    Console.WriteLine($"RSA key: {await CallTheApiAsync(server, FixedToken, "rsa.pem")}");
    PrintWhatTheServerDecided(server);
}

async Task CheckASkewedClockAsync()
{
    var serverClock = new OffsetClock { Offset = TimeSpan.FromMinutes(10) };
    SurlServerOptions options = DpopServerHoldingAFixedToken();
    options.TimeProvider = serverClock;
    await using SurlServer server = await SurlServer.StartAsync(options);
    Console.WriteLine($"server 10 min ahead: {await CallTheApiAsync(server, FixedToken, "client.pem")}");

    serverClock.Offset = TimeSpan.Zero;
    Console.WriteLine($"clocks agree: {await CallTheApiAsync(server, FixedToken, "client.pem")}");
    PrintWhatTheServerDecided(server);
}

async Task StartWithNoTokenToTakeAsync()
{
    try
    {
        await using SurlServer server = await SurlServer.StartAsync(DpopServer());
        Console.WriteLine("started");
    }
    catch (SurlServerStartException refusal)
    {
        Console.WriteLine(refusal.Lines[0]);
    }
}

// The server every case starts from: one file, over HTTPS, and no token taken without a proof.
SurlServerOptions DpopServer()
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "https://127.0.0.1:0" },
        CertificateFile = "server.pem",
        KeyFile = "server.key",
        DpopRequired = true,
        RecordExchanges = true,
    };
    options.Files["hello.txt"] = "hello from the API\n"u8.ToArray();
    return options;
}

SurlServerOptions DpopServerHoldingAFixedToken()
{
    SurlServerOptions options = DpopServer();
    options.Accounts.Add(new SurlAccount("", FixedToken));
    return options;
}

// The token request carries a proof too, so the server binds the token to the key that signed it.
async Task<string> AskForATokenAsync(SurlServer server, string keyFile)
{
    var tokenRequest = new CurlRequest(HttpMethod.Post, $"{server.BoundUrl}oauth2/token")
    {
        Headers = [new("Content-Type", "application/x-www-form-urlencoded")],
        Body = Encoding.ASCII.GetBytes("grant_type=client_credentials&client_id=app&client_secret=s3cret"),
        ExtensionOptions = [new("dpop", keyFile)],
        Tls = trustTheServer,
    };
    CurlResponse response = await client.SendAsync(tokenRequest, CancellationToken.None);
    await using Stream body = response.Body;
    using JsonDocument answer = await JsonDocument.ParseAsync(body);
    Console.WriteLine($"token type: {answer.RootElement.GetProperty("token_type").GetString()}");
    return answer.RootElement.GetProperty("access_token").GetString()!;
}

// What the API answered. A refusal's body is its status line, 401 Unauthorized.
async Task<string> CallTheApiAsync(SurlServer server, string token, string? keyFile)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt")
    {
        Authentication = new CurlAuthenticationOptions { XOAuth2Bearer = token, HttpAuthentication = HttpAuthenticationMethods.Bearer },
        ExtensionOptions = keyFile is null ? [] : [new("dpop", keyFile)],
        Tls = trustTheServer,
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();
    bool isServed = response.StatusCode == 200;
    return isServed ? $"200 {text.TrimEnd()}" : text.TrimEnd();
}

// The client sees only a status and a challenge; the server's record says why it refused.
void PrintWhatTheServerDecided(SurlServer server)
{
    IEnumerable<DpopEvent> decisions = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.Dpop })
        .Cast<DpopEvent>();
    foreach (DpopEvent decision in decisions)
    {
        Console.WriteLine($"server, {decision.Path}: {decision.Action} {decision.Reason}".TrimEnd());
    }
}

// RFC 7638: the SHA-256 of the public key as JSON, its members in order and no spaces, in base64url.
static string ThumbprintOf(string keyFile)
{
    using var key = ECDsa.Create();
    key.ImportFromPem(File.ReadAllText(keyFile));
    ECPoint publicPoint = key.ExportParameters(includePrivateParameters: false).Q;
    string x = Base64Url.EncodeToString(publicPoint.X);
    string y = Base64Url.EncodeToString(publicPoint.Y);
    string publicKeyAsJson = $$"""{"crv":"P-256","kty":"EC","x":"{{x}}","y":"{{y}}"}""";
    return Base64Url.EncodeToString(SHA256.HashData(Encoding.UTF8.GetBytes(publicKeyAsJson)));
}

sealed class OffsetClock : TimeProvider
{
    public TimeSpan Offset { get; set; }

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + Offset;
}
