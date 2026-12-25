// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# test of a client that logs in to its proxy: Surl.Api runs an origin with its own account and
// two proxies with a proxy account, and Curl.Api sends each login to its own hop.
// Run: dotnet run proxy-login.cs -- <case>
//   fetch         Digest to the proxy and Digest to the origin (the default)
//   no-login      no proxy login: the 407 and what it offers
//   wrong         a wrong proxy password
//   basic-http    Basic to the http proxy
//   https-offers  no proxy login to the https proxy: what its 407 offers
//   basic-https   Basic to the https proxy
//   plaintext     Basic to an http proxy that allows passwords in clear
//   swapped       the origin's account at the proxy, then the proxy's account at the origin
//   events        the logins the server judged during a fetch
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using Curl.Api;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Protocol.Abstractions;

string scenario = args.Length > 0 ? args[0] : "fetch";

// One server: the origin with account web, an http and an https proxy sharing proxy account app.
// SurlServerOptions has no proxy properties, so --proxy and -U go in as surl's own words.
var options = new SurlServerOptions
{
    ListenUrls = { "http://127.0.0.1:0" },
    AdditionalArguments = { "--proxy", "http://127.0.0.1:0", "--proxy", "https://127.0.0.1:0", "-U", "app:proxy-pw" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    AllowPlaintextAuthentication = scenario == "plaintext",
    RecordExchanges = true,
};
options.Accounts.Add(new SurlAccount("web", "site-pw"));
options.Files["hello.txt"] = "hello from surl\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
Uri originUrl = server.BoundUrls[0];
Uri httpProxyUrl = server.BoundUrls[1];
Uri httpsProxyUrl = server.BoundUrls[2];

HttpAuthenticationMethods digest = HttpAuthenticationMethods.Digest;
HttpAuthenticationMethods basic = HttpAuthenticationMethods.Basic;
switch (scenario)
{
    case "fetch":
        Show("fetch", await FetchAsync(httpProxyUrl, "app:proxy-pw", digest, "web:site-pw"));
        break;
    case "no-login":
        Show("no proxy login", await FetchAsync(httpProxyUrl, null, digest, "web:site-pw"));
        break;
    case "wrong":
        Show("wrong proxy password", await FetchAsync(httpProxyUrl, "app:guess", digest, "web:site-pw"));
        break;
    case "basic-http":
        Show("Basic to the http proxy", await FetchAsync(httpProxyUrl, "app:proxy-pw", basic, "web:site-pw"));
        break;
    case "https-offers":
        Show("no proxy login", await FetchAsync(httpsProxyUrl, null, digest, "web:site-pw"));
        break;
    case "basic-https":
        Show("Basic to the https proxy", await FetchAsync(httpsProxyUrl, "app:proxy-pw", basic, "web:site-pw"));
        break;
    case "plaintext":
        Show("Basic to the http proxy", await FetchAsync(httpProxyUrl, "app:proxy-pw", basic, "web:site-pw"));
        break;
    case "swapped":
        Show("origin account at the proxy", await FetchAsync(httpProxyUrl, "web:site-pw", digest, "web:site-pw"));
        Show("proxy account at the origin", await FetchAsync(httpProxyUrl, "app:proxy-pw", digest, "app:proxy-pw"));
        break;
    case "events":
        Show("fetch", await FetchAsync(httpProxyUrl, "app:proxy-pw", digest, "web:site-pw"));
        ShowJudgedLogins();
        break;
}

return 0;

// One request for the origin's file through a proxy, with a proxy login and an origin login. The
// answer is read before the client goes: the status, the body of a 200, and what a 407 offers.
async Task<ProxiedAnswer> FetchAsync(Uri proxyUrl, string? proxyLogin, HttpAuthenticationMethods proxyMethod, string originLogin)
{
    await using CurlClient client = CurlClient.Create(new CurlClientOptions
    {
        Proxy = new CurlProxyOptions { Proxy = proxyUrl.ToString() },
        Tls = new CurlTlsOptions { Proxy = new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem" } },
        Authentication = new CurlAuthenticationOptions
        {
            ProxyUserPassword = proxyLogin,
            ProxyAuthentication = proxyMethod,
            UserPassword = originLogin,
            HttpAuthentication = HttpAuthenticationMethods.Digest,
        },
    });
    CurlResponse response = await client.SendAsync(new CurlRequest(HttpMethod.Get, $"{originUrl}hello.txt"), CancellationToken.None);
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();
    string[] offers = response.Headers
        .Where(header => header.Key == "Proxy-Authenticate")
        .Select(header => DescribeOffer(header.Value))
        .ToArray();
    return new ProxiedAnswer(response.StatusCode, text, offers);
}

void Show(string label, ProxiedAnswer answer)
{
    bool isSuccess = answer.Status == 200;
    string shownBody = isSuccess ? ", " + answer.Text.TrimEnd() : "";
    Console.WriteLine($"{label}: {answer.Status}{shownBody}");
    foreach (string offer in answer.Offers)
    {
        Console.WriteLine($"offers: {offer}");
    }
}

void ShowJudgedLogins()
{
    IEnumerable<LoginJudgedEvent> judgedLogins = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged })
        .Cast<LoginJudgedEvent>();
    foreach (LoginJudgedEvent judgedLogin in judgedLogins)
    {
        string verdict = judgedLogin.IsAccepted ? "accepted" : "refused";
        Console.WriteLine($"{judgedLogin.Scheme} {judgedLogin.Mechanism} {judgedLogin.Account}: {verdict}");
    }
}

// "Digest realm=..., algorithm=SHA-256, ..." becomes "Digest SHA-256"; "Basic realm=..." becomes "Basic".
static string DescribeOffer(string challenge)
{
    const string algorithmMarker = "algorithm=";
    string authenticationScheme = challenge.Split(' ')[0];
    int algorithmPosition = challenge.IndexOf(algorithmMarker);
    if (algorithmPosition < 0)
    {
        return authenticationScheme;
    }

    string algorithm = challenge[(algorithmPosition + algorithmMarker.Length)..].Split(',')[0];
    return $"{authenticationScheme} {algorithm}";
}

// What one fetch came back with: the status, the body, and the login schemes a 407 offered.
record ProxiedAnswer(int Status, string Text, string[] Offers);
