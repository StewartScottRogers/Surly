// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Tests a client's login flow against an in-process HTTPS server: Basic to fetch a token,
// then the API with that token as a Bearer token; then reads back the logins the server judged.
// Run: dotnet run token-flow.cs [-- <password> [<token>]]
//   (no argument)  the right password, and the token the login hands back
//   <password>     log in with this password instead
//   <token>        call the API with this token instead of the one handed back
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using Curl.Api;
using Curl.Api.Options.Authentication;
using Surl.Api;
using Surl.Protocol.Abstractions;

string password = args.Length > 0 ? args[0] : "s3cret";
string? tokenOverride = args.Length > 1 ? args[1] : null;

// The server: one password account, one Bearer token (the empty user name), the token as a file.
var options = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    SelfSigned = true,
    Accounts = { new SurlAccount("app", "s3cret"), new SurlAccount("", "tok-7f3a9c") },
    RecordExchanges = true,
};
options.Files["token.txt"] = "tok-7f3a9c\n"u8.ToArray();
options.Files["api/orders.json"] = "[{\"id\":1,\"total\":40}]\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

// The client trusts exactly the certificate the server made, so verification stays on.
var trustTheServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = Encoding.ASCII.GetBytes(server.SelfSignedCertificatePem!) },
};
await using CurlClient client = CurlClient.Create();

int exitCode = await RunLoginFlowAsync();
PrintRecordedLogins();
return exitCode;

// Step 1 logs in with Basic and reads the token from the body;
// step 2 calls the API with that token as a Bearer token.
async Task<int> RunLoginFlowAsync()
{
    var basicLogin = new CurlAuthenticationOptions
    {
        UserName = "app",
        Password = password,
        HttpAuthentication = HttpAuthenticationMethods.Basic,
    };
    (int loginStatus, string issuedToken) = await GetAsync("token.txt", basicLogin);
    Console.WriteLine($"login: {loginStatus}");
    if (loginStatus != 200)
    {
        return 1;
    }

    var bearerLogin = new CurlAuthenticationOptions
    {
        XOAuth2Bearer = tokenOverride ?? issuedToken.TrimEnd(),
        HttpAuthentication = HttpAuthenticationMethods.Bearer,
    };
    (int apiStatus, string orders) = await GetAsync("api/orders.json", bearerLogin);
    Console.WriteLine($"api: {apiStatus} {orders.TrimEnd()}".TrimEnd());
    return apiStatus == 200 ? 0 : 1;
}

// What the server recorded: every login it judged, in order.
void PrintRecordedLogins()
{
    IEnumerable<LoginJudgedEvent> judgedLogins = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged })
        .Cast<LoginJudgedEvent>();
    foreach (LoginJudgedEvent login in judgedLogins)
    {
        string verdict = login.IsAccepted ? "accepted" : "refused";
        Console.WriteLine($"recorded: {login.Mechanism} {login.Account} {verdict}");
    }
}

// One GET over HTTPS with the given login: the status, and the body when the status is 200.
async Task<(int Status, string Body)> GetAsync(string path, CurlAuthenticationOptions login)
{
    var request = new CurlRequest(HttpMethod.Get, $"{server.BoundUrl}{path}")
    {
        Tls = trustTheServerCertificate,
        Authentication = login,
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream bodyStream = response.Body;
    if (response.StatusCode != 200)
    {
        return (response.StatusCode, "");
    }

    string body = await new StreamReader(bodyStream).ReadToEndAsync();
    return (response.StatusCode, body);
}
