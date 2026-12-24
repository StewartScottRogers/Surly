// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Tests a client's token refresh at an exact point: a response override counts the API calls made
// since the last token was fetched and answers the next one 401 once the count is spent, as an
// expired token would be. The client must fetch a token again and retry the call once.
// Run: dotnet run expire.cs [-- <case>]
//   (no argument)  the token "expires" after 3 calls; the client makes 6
//   twice          it expires after 2 calls; the client makes 6
//   no-refresh     a client that does not refresh: it stops at the first 401
//   answer         the headers of the override's 401, and what the server judged of the token
//   no-override    no override: 6 calls on one token
//   locked         the token file asked for with no login
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Protocol.Abstractions;

const int CallsTheClientMakes = 6;

string mode = args.Length > 0 ? args[0] : "";
int tokenLifetimeInCalls = mode == "twice" ? 2 : 3;

// The server: HTTPS with a certificate it makes itself; app's password for the token endpoint,
// and one Bearer token, the account with no user name. token.txt stands in for the endpoint.
var options = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    SelfSigned = true,
    Accounts = { new SurlAccount("app", "s3cret"), new SurlAccount("", "tok-7f3a") },
    RecordExchanges = true,
};
options.Files["token.txt"] = "tok-7f3a"u8.ToArray();
options.Files["api/orders.json"] = """{"orders":3}"""u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
string baseUrl = $"https://127.0.0.1:{server.BoundUrl.Port}/";

int callsOnThisToken = 0;
if (mode != "no-override")
{
    server.Faults.AddOverride(new SurlFaultScope { Scheme = "https", Stage = FaultStage.Command }, ExpireTheTokenAfterItsLifetimeAsync);
}

// The client trusts exactly the certificate the server made, so verification stays on.
var trustTheServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = Encoding.ASCII.GetBytes(server.SelfSignedCertificatePem!) },
};
await using CurlClient curl = CurlClient.Create();

if (mode == "locked")
{
    int statusWithNoLogin = await CallWithNoLoginAsync("token.txt");
    Console.WriteLine($"token.txt with no login: {statusWithNoLogin}");
    return 0;
}

if (mode == "answer")
{
    await ShowTheOverridesAnswerAsync();
    return 0;
}

return await RunTheClientUnderTestAsync();

// The override: asked at requests the server has not already refused. A fetch of the token starts
// the count again; an API call past the token's lifetime is answered 401, and every other request
// it is asked about is left alone (null).
ValueTask<SurlFault?> ExpireTheTokenAfterItsLifetimeAsync(FaultPoint point, CancellationToken cancellation)
{
    if (point.Path == "/token.txt")
    {
        Interlocked.Exchange(ref callsOnThisToken, 0);
        return ValueTask.FromResult<SurlFault?>(null);
    }

    bool isApiCall = point.Path!.StartsWith("/api/");
    bool hasTokenExpired = isApiCall && Interlocked.Increment(ref callsOnThisToken) > tokenLifetimeInCalls;
    SurlFault? answer = hasTokenExpired ? SurlFault.ProtocolError("401") : null;
    return ValueTask.FromResult(answer);
}

// The client under test: it fetches a token once, keeps it, and on a 401 fetches one again and
// retries the call once. The no-refresh client gives up instead.
async Task<int> RunTheClientUnderTestAsync()
{
    bool shouldRefresh = mode != "no-refresh";
    string keptToken = await FetchTokenAsync();
    int tokenFetches = 1;
    for (int callNumber = 1; callNumber <= CallsTheClientMakes; callNumber++)
    {
        int status = await CallApiAsync(keptToken);
        if (status == 401 && shouldRefresh)
        {
            keptToken = await FetchTokenAsync();
            tokenFetches++;
            int retryStatus = await CallApiAsync(keptToken);
            Console.WriteLine($"call {callNumber}: 401, token fetched again, retry {retryStatus}");
            continue;
        }

        Console.WriteLine($"call {callNumber}: {status}");
        if (status != 200)
        {
            Console.WriteLine($"FAIL: call {callNumber} was answered {status}");
            return 1;
        }
    }

    Console.WriteLine($"token fetches: {tokenFetches}");
    return 0;
}

// Three calls spend the token; the fourth is the override's 401.
async Task ShowTheOverridesAnswerAsync()
{
    string token = await FetchTokenAsync();
    for (int callNumber = 1; callNumber <= 3; callNumber++)
    {
        await CallApiAsync(token);
    }

    CurlResponse refused = await SendAsync("api/orders.json", Bearer(token));
    await refused.Body.DisposeAsync();
    Console.WriteLine($"call 4: {refused.StatusCode}, challenges: {Challenges(refused)}");

    CurlResponse callWithNoToken = await SendAsync("api/orders.json", login: null);
    await callWithNoToken.Body.DisposeAsync();
    Console.WriteLine($"no token at all: {callWithNoToken.StatusCode}, challenges: {Challenges(callWithNoToken)}");

    PrintJudgedLogins();
    PrintAppliedFaults();
}

void PrintJudgedLogins()
{
    List<LoginJudgedEvent> judgedLogins = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged })
        .Cast<LoginJudgedEvent>()
        .ToList();
    List<LoginJudgedEvent> bearerLogins = judgedLogins
        .Where(login => login.Mechanism == "Bearer")
        .ToList();
    int acceptedBearerLogins = bearerLogins.Count(login => login.IsAccepted);
    Console.WriteLine($"logins judged: {judgedLogins.Count}; Bearer accepted: {acceptedBearerLogins} of {bearerLogins.Count}");
}

void PrintAppliedFaults()
{
    List<FaultAppliedEvent> appliedFaults = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.FaultApplied })
        .Cast<FaultAppliedEvent>()
        .ToList();
    FaultAppliedEvent firstFault = appliedFaults[0];
    Console.WriteLine($"fault events: {appliedFaults.Count}, {firstFault.Kind} on {firstFault.Target}");
}

// GET /token.txt with app's password: the token.
async Task<string> FetchTokenAsync()
{
    var basicLogin = new CurlAuthenticationOptions
    {
        UserName = "app",
        Password = "s3cret",
        HttpAuthentication = HttpAuthenticationMethods.Basic,
    };
    CurlResponse response = await SendAsync("token.txt", basicLogin);
    await using Stream body = response.Body;
    string token = await new StreamReader(body).ReadToEndAsync();
    return token.Trim();
}

// One API call with the kept token: the status.
async Task<int> CallApiAsync(string token)
{
    CurlResponse response = await SendAsync("api/orders.json", Bearer(token));
    await response.Body.DisposeAsync();
    return response.StatusCode;
}

async Task<int> CallWithNoLoginAsync(string path)
{
    CurlResponse response = await SendAsync(path, login: null);
    await response.Body.DisposeAsync();
    return response.StatusCode;
}

// The first word of each WWW-Authenticate value of a response, or none.
string Challenges(CurlResponse response)
{
    List<string> challengeSchemes = response.Headers
        .Where(header => header.Key.Equals("WWW-Authenticate", StringComparison.OrdinalIgnoreCase))
        .Select(header => header.Value.Split(' ')[0])
        .ToList();
    return challengeSchemes.Count == 0 ? "none" : string.Join(", ", challengeSchemes);
}

CurlAuthenticationOptions Bearer(string token)
{
    return new CurlAuthenticationOptions
    {
        XOAuth2Bearer = token,
        HttpAuthentication = HttpAuthenticationMethods.Bearer,
    };
}

Task<CurlResponse> SendAsync(string path, CurlAuthenticationOptions? login)
{
    var request = new CurlRequest(HttpMethod.Get, baseUrl + path)
    {
        Tls = trustTheServerCertificate,
        Authentication = login,
    };
    return curl.SendAsync(request, CancellationToken.None);
}
