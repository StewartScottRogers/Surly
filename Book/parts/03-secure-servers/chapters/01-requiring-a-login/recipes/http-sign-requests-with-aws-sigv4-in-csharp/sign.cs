// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# file-based app: `dotnet run sign.cs -- SCENARIO`.
//   fetch (the default), wrong, unknown, unsigned, password, scope, missing, events, default, default-wrong
#:package Surly.Surl.Api@0.1.18
#:package Surly.Curl.Api@0.4.0-preview.15

using Curl.Api;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "fetch";
bool shouldOfferOtherLogins = scenario.StartsWith("default");

// One account, an access key ID and its secret key. SigV4 alone, unless the scenario starts "default".
var options = new SurlServerOptions { ListenUrls = { "http://127.0.0.1:0" }, RecordExchanges = true };
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
options.Accounts.Add(new SurlAccount("AKIAEXAMPLE", "topsecret"));
if (!shouldOfferOtherLogins)
{
    options.AuthenticationMethods = new List<string> { "aws-sigv4" };
}

await using SurlServer server = await SurlServer.StartAsync(options);
await using CurlClient client = CurlClient.Create();

switch (scenario)
{
    case "fetch":
        await ShowSignedFetch();
        break;
    case "wrong":
        Console.WriteLine(StatusLine(await Send("hello.txt", Signed("AKIAEXAMPLE", "wrong"))));
        break;
    case "unknown":
        Console.WriteLine(StatusLine(await Send("hello.txt", Signed("NOBODY", "topsecret"))));
        break;
    case "unsigned":
        await ShowUnsignedRequest();
        break;
    case "password":
        await ShowPasswordLogins();
        break;
    case "scope":
        Console.WriteLine(StatusLine(await Send("hello.txt", Signed("AKIAEXAMPLE", "topsecret", "aws:amz:eu-west-1:ec2"))));
        break;
    case "missing":
        Console.WriteLine(StatusLine(await Send("missing.txt", Signed("AKIAEXAMPLE", "topsecret"))));
        break;
    case "events":
        await ShowLoginEvents();
        break;
    case "default":
        Console.WriteLine(StatusLine(await Send("hello.txt", Signed("AKIAEXAMPLE", "topsecret"))));
        break;
    case "default-wrong":
        await ShowWrongSecretWithOtherLoginsOffered();
        break;
}

return 0;

// One request, signed or logged in as given; the answer is the response and its body as text.
async Task<(CurlResponse Response, string BodyText)> SendAndRead(string path, CurlAuthenticationOptions? login)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}") { Authentication = login };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string bodyText = await new StreamReader(body).ReadToEndAsync();
    return (response, bodyText);
}

async Task<CurlResponse> Send(string path, CurlAuthenticationOptions? login)
{
    (CurlResponse response, _) = await SendAndRead(path, login);
    return response;
}

static CurlAuthenticationOptions Signed(string accessKeyId, string secretKey, string scope = "aws:amz:us-east-1:s3")
{
    return new CurlAuthenticationOptions { UserName = accessKeyId, Password = secretKey, AwsSigV4 = scope };
}

static string StatusLine(CurlResponse response)
{
    return $"{(int)response.StatusCode} {response.ReasonPhrase}";
}

static IEnumerable<string> Challenges(CurlResponse response)
{
    return response.Headers
        .Where(header => header.Key.Equals("WWW-Authenticate", StringComparison.OrdinalIgnoreCase))
        .Select(header => header.Value);
}

async Task ShowSignedFetch()
{
    (CurlResponse response, string bodyText) = await SendAndRead("hello.txt", Signed("AKIAEXAMPLE", "topsecret"));
    Console.WriteLine(StatusLine(response));
    Console.Write(bodyText);
}

async Task ShowUnsignedRequest()
{
    CurlResponse response = await Send("hello.txt", null);
    int challengeCount = Challenges(response).Count();
    Console.WriteLine($"{StatusLine(response)}; challenges: {challengeCount}");
}

// The right secret sent as a password, with Basic and then with Digest.
async Task ShowPasswordLogins()
{
    HttpAuthenticationMethods[] passwordMethods = [HttpAuthenticationMethods.Basic, HttpAuthenticationMethods.Digest];
    foreach (HttpAuthenticationMethods method in passwordMethods)
    {
        var login = new CurlAuthenticationOptions { UserName = "AKIAEXAMPLE", Password = "topsecret", HttpAuthentication = method };
        CurlResponse response = await Send("hello.txt", login);
        Console.WriteLine($"{method}: {StatusLine(response)}");
    }
}

async Task ShowLoginEvents()
{
    await Send("hello.txt", Signed("AKIAEXAMPLE", "topsecret"));
    await Send("hello.txt", Signed("AKIAEXAMPLE", "wrong"));

    IEnumerable<LoginJudgedEvent> loginEvents = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged })
        .Cast<LoginJudgedEvent>();
    foreach (LoginJudgedEvent loginEvent in loginEvents)
    {
        string verdict = loginEvent.IsAccepted ? "accepted" : "refused";
        Console.WriteLine($"{loginEvent.Mechanism} {loginEvent.Account}: {verdict}");
    }
}

async Task ShowWrongSecretWithOtherLoginsOffered()
{
    CurlResponse response = await Send("hello.txt", Signed("AKIAEXAMPLE", "wrong"));
    bool hasDigestChallenge = Challenges(response).Any(challenge => challenge.StartsWith("Digest"));
    Console.WriteLine($"{StatusLine(response)}; Digest challenge: {hasDigestChallenge}");
}
