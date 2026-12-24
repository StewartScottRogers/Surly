// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Checks a client against a server that wants a Privacy Pass token for everything under /private/.
// Run: dotnet run program.cs [-- <case>]
//   (none)          a client that answers the challenge, and one that does not
//   minted          a token the test takes from the server itself, sent twice
//   other-path      a minted token sent to another guarded path
//   spent           what the server says it has taken
//   closed-issuer   an issuer that wants a login for its token requests
//   elsewhere       an issuer and an origin apart, sharing a key made here
//   wrong-issuer    an issuer whose key the origin does not trust
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Security.Cryptography;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

string testCase = args.Length > 0 ? args[0] : "challenge";
var privacyPassStore = new StoreName("privacy_pass");
await using CurlClient client = CurlClient.Create();

switch (testCase)
{
    case "challenge":
        await AnswerTheChallengeAsync();
        break;
    case "minted":
        await SendAMintedTokenTwiceAsync();
        break;
    case "other-path":
        await SendAMintedTokenToAnotherPathAsync();
        break;
    case "spent":
        await CountTheSpentTokensAsync();
        break;
    case "closed-issuer":
        await AskAnIssuerThatWantsALoginAsync();
        break;
    case "elsewhere":
        await UseAnIssuerElsewhereAsync();
        break;
    case "wrong-issuer":
        await UseAnIssuerTheOriginDoesNotTrustAsync();
        break;
}

return 0;

async Task AnswerTheChallengeAsync()
{
    await using SurlServer server = await SurlServer.StartAsync(IssuerAndOrigin());

    Console.WriteLine($"with a token: {await FetchAsync(server, "private/report.txt", issuer: server)}");
    Console.WriteLine($"without: {await FetchAsync(server, "private/report.txt")}");
    Console.WriteLine($"another path: {await FetchAsync(server, "hello.txt")}");
}

async Task SendAMintedTokenTwiceAsync()
{
    await using SurlServer server = await SurlServer.StartAsync(IssuerAndOrigin());
    string authorization = await MintATokenAsync(server, "/private/report.txt");

    Console.WriteLine($"first time: {await FetchAsync(server, "private/report.txt", authorization: authorization)}");
    Console.WriteLine($"second time: {await FetchAsync(server, "private/report.txt", authorization: authorization)}");
}

async Task SendAMintedTokenToAnotherPathAsync()
{
    SurlServerOptions options = IssuerAndOrigin();
    options.RequirePrivateTokenPaths.Add("/ledger.txt");
    options.Files["ledger.txt"] = "the ledger\n"u8.ToArray();
    await using SurlServer server = await SurlServer.StartAsync(options);
    string authorization = await MintATokenAsync(server, "/private/report.txt");

    Console.WriteLine($"another guarded path: {await FetchAsync(server, "ledger.txt", authorization: authorization)}");
    Console.WriteLine($"its own path: {await FetchAsync(server, "private/report.txt", authorization: authorization)}");
}

async Task CountTheSpentTokensAsync()
{
    await using SurlServer server = await SurlServer.StartAsync(IssuerAndOrigin());
    Console.WriteLine($"before: {await ReadSpentCountAsync(server)}");
    await FetchAsync(server, "private/report.txt", issuer: server);
    await FetchAsync(server, "private/report.txt", issuer: server);
    Console.WriteLine($"after two fetches: {await ReadSpentCountAsync(server)}");
}

async Task AskAnIssuerThatWantsALoginAsync()
{
    SurlServerOptions options = IssuerAndOrigin();
    options.AllowAnonymous = false;
    await using SurlServer server = await SurlServer.StartAsync(options);

    Console.WriteLine(await FetchAsync(server, "private/report.txt", issuer: server));
}

async Task UseAnIssuerElsewhereAsync()
{
    using var issuerKey = RSA.Create(2048);
    await using SurlServer issuer = await SurlServer.StartAsync(IssuerHolding(issuerKey));
    await using SurlServer origin = await SurlServer.StartAsync(OriginTrusting(issuerKey));

    Console.WriteLine(await FetchAsync(origin, "private/report.txt", issuer: issuer));
}

async Task UseAnIssuerTheOriginDoesNotTrustAsync()
{
    using var trustedKey = RSA.Create(2048);
    using var otherKey = RSA.Create(2048);
    await using SurlServer issuer = await SurlServer.StartAsync(IssuerHolding(otherKey));
    await using SurlServer origin = await SurlServer.StartAsync(OriginTrusting(trustedKey));

    Console.WriteLine(await FetchAsync(origin, "private/report.txt", issuer: issuer));
}

// One server in both parts. AllowAnonymous lets the client ask for a token without a login.
SurlServerOptions IssuerAndOrigin()
{
    SurlServerOptions options = ServerWithFiles();
    options.PrivacyPassIssuer = true;
    options.AllowAnonymous = true;
    options.RequirePrivateTokenPaths.Add("/private/");
    return options;
}

SurlServerOptions IssuerHolding(RSA key) => new()
{
    ListenUrls = { "http://127.0.0.1:0" },
    PrivacyPassIssuer = true,
    PrivacyPassKey = key.ExportPkcs8PrivateKeyPem(),
    AllowAnonymous = true,
};

SurlServerOptions OriginTrusting(RSA key)
{
    SurlServerOptions options = ServerWithFiles();
    options.PrivacyPassTokenKey = key.ExportSubjectPublicKeyInfoPem();
    options.RequirePrivateTokenPaths.Add("/private/");
    return options;
}

SurlServerOptions ServerWithFiles()
{
    var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" } };
    options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
    options.Files["private/report.txt"] = "the report\n"u8.ToArray();
    return options;
}

// One fetch: with an issuer the client answers a challenge itself; with an authorization it sends
// that one token; with neither it sends none. A curl failure is an answer too.
async Task<string> FetchAsync(SurlServer origin, string path, SurlServer? issuer = null, string? authorization = null)
{
    var request = new CurlRequest(HttpMethod.Get, $"{origin.BoundUrl}{path}")
    {
        ExtensionOptions = issuer is null ? [] : [new("privacy-pass", issuer.BoundUrl.ToString())],
        Headers = authorization is null ? [] : [new("Authorization", authorization)],
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        return $"{response.StatusCode} {text.TrimEnd()}";
    }
    catch (CurlException failure)
    {
        return $"{failure.Code}: {failure.Message}";
    }
}

// A token signed by the server's own issuer with no request made, as an Authorization value.
async Task<string> MintATokenAsync(SurlServer server, string path)
{
    var pathAndHost = new Dictionary<string, StoreArgumentValue>
    {
        ["path"] = StoreArgumentValue.Text(path),
        ["host"] = StoreArgumentValue.Text(server.BoundUrl.Authority),
    };
    SurlStoreResult minted = await server.RunStoreOperationAsync(privacyPassStore, "mint_token", pathAndHost);
    return minted.Json.GetProperty("authorization").GetString()!;
}

async Task<int> ReadSpentCountAsync(SurlServer server)
{
    SurlStoreResult spentTokens = await server.RunStoreOperationAsync(privacyPassStore, "list_spent");
    return spentTokens.Json.GetProperty("count").GetInt32();
}
