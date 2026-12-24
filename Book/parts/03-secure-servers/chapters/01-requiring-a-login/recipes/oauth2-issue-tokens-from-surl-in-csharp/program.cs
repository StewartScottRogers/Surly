// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Surl issues OAuth 2.0 tokens and guards a file with them, in one process, on a clock the test
// moves, so an hour-long token expires at once. Curl.Api is the client that gets and sends them.
// Run: dotnet run program.cs [-- <scenario>]
//   fetch          get a token and call the API (the default)
//   no-token       call the API with no token
//   wrong-secret   ask for a token with a wrong client secret
//   expired        keep a token for an hour, send it again, then get a new one
//   revoked        revoke a token through Surl's oauth2 store, then send it again
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using System.Text.Json;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "fetch";

// The account closes the files to anyone without a login; the client may ask for tokens.
var clock = new MovableClock();
var serverOptions = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    SelfSigned = true,
    TimeProvider = clock,
    Accounts = { new SurlAccount("alice", "secret") },
    OAuth2Clients = { new SurlOAuth2Client("app", "s3cret") },
    OAuth2TokenLifetime = TimeSpan.FromHours(1),
};
serverOptions.Files["hello.txt"] = "hello from the API\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(serverOptions);

// The client trusts exactly the certificate the server made, so TLS verification stays on.
var trustServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = Encoding.ASCII.GetBytes(server.SelfSignedCertificatePem!) },
};
await using CurlClient client = CurlClient.Create();
string tokenCacheFolder = Directory.CreateTempSubdirectory("tokens-").FullName;
const string NoCache = "";

switch (scenario)
{
    case "fetch":
        await CallApiAsync(TokenOptions("s3cret", tokenCacheFolder));
        break;
    case "no-token":
        await CallApiAsync(oauth2Options: []);
        break;
    case "wrong-secret":
        await CallApiAsync(TokenOptions("wrong", tokenCacheFolder));
        break;
    case "expired":
        await CallApiAsync(TokenOptions("s3cret", tokenCacheFolder));
        clock.Advance(TimeSpan.FromHours(1));
        await CallApiAsync(TokenOptions("s3cret", tokenCacheFolder));
        await CallApiAsync(TokenOptions("s3cret", NoCache));
        break;
    case "revoked":
        await CallApiAsync(TokenOptions("s3cret", tokenCacheFolder));
        await RevokeTheOnlyTokenAsync();
        await CallApiAsync(TokenOptions("s3cret", tokenCacheFolder));
        break;
    default:
        Console.WriteLine($"unknown scenario {scenario}");
        return 2;
}

// The cache holds real tokens, so it does not outlive the test.
Directory.Delete(tokenCacheFolder, recursive: true);
return 0;

// curl's --oauth2-client-credentials and its companions, named without the dashes.
KeyValuePair<string, string?>[] TokenOptions(string clientSecret, string cacheFolder) =>
[
    new("oauth2-client-credentials", $"{server.BoundUrl}oauth2/token"),
    new("oauth2-client-id", "app"),
    new("oauth2-client-secret", clientSecret),
    new("oauth2-token-cache", cacheFolder),
];

async Task CallApiAsync(KeyValuePair<string, string?>[] oauth2Options)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}hello.txt")
    {
        ExtensionOptions = oauth2Options,
        Tls = trustServerCertificate,
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        bool isTokenRefused = response.Headers.Any(header => header.Value.Contains("error=\"invalid_token\""));
        string reason = isTokenRefused ? " (invalid_token)" : "";
        Console.WriteLine($"status {response.StatusCode}{reason}: {text.TrimEnd()}");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{failure.Code}: {failure.Message}");
    }
}

// The oauth2 store names tokens by ID, never by value.
async Task RevokeTheOnlyTokenAsync()
{
    var oauth2Store = new StoreName("oauth2");
    SurlStoreResult listed = await server.RunStoreOperationAsync(oauth2Store, "list_tokens");
    JsonElement token = listed.Json.GetProperty("tokens").EnumerateArray().Single();
    string tokenId = token.GetProperty("id").GetString()!;
    string clientId = token.GetProperty("client").GetString()!;

    var arguments = new Dictionary<string, StoreArgumentValue> { ["id"] = StoreArgumentValue.Text(tokenId) };
    await server.RunStoreOperationAsync(oauth2Store, "revoke_token", arguments);
    Console.WriteLine($"revoked {tokenId}, issued to {clientId}");
}

// The real clock plus whatever the test has added to it.
sealed class MovableClock : TimeProvider
{
    private TimeSpan added = TimeSpan.Zero;

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + added;

    public void Advance(TimeSpan duration) => added += duration;
}
