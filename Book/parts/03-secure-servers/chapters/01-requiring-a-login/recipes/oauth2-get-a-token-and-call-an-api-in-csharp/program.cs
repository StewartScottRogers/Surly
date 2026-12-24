// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A C# service calls an API that wants an OAuth 2.0 Bearer token. Curl.Api gets the token itself by
// the client credentials grant, caches it, and asks again when it has expired. The API is a Surl.Api
// server holding one token; the token endpoint is a stand-in, an HttpListener in this program.
// Run: dotnet run program.cs [-- <scenario>]
//   fetch           get a token and call the API (the default)
//   what-is-sent    the token request the stand-in saw
//   cached          two calls with one token cache: how many tokens were handed out
//   expired         the same, with tokens that are already expired: asked for again
//   scope           a scope on the second call: asked for again, with the scope in the request
//   wrong-secret    a client secret the token endpoint refuses
//   no-client-id    client credentials with no client ID
//   no-cache        two calls with the cache turned off
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Net;
using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Protocol.Abstractions;

const string ApiToken = "t0ken-from-the-server";

string scenario = args.Length > 0 ? args[0] : "fetch";
bool tokensExpireAtOnce = scenario == "expired";

// The API: one account with an empty user name, whose password Surl reads as the one Bearer token.
var serverOptions = new SurlServerOptions
{
    ListenUrls = { "https://127.0.0.1:0" },
    SelfSigned = true,
    RecordExchanges = true,
    Accounts = { new SurlAccount("", ApiToken) },
};
serverOptions.Files["hello.txt"] = "hello from the API\n"u8.ToArray();
await using SurlServer api = await SurlServer.StartAsync(serverOptions);

await using var tokenServer = new StandInTokenServer(tokenExpiresInSeconds: tokensExpireAtOnce ? 1 : 3600);
string tokenCacheFolder = scenario == "no-cache" ? "" : Directory.CreateTempSubdirectory("tokens-").FullName;

// The client trusts exactly the certificate the API made, so TLS verification stays on.
var trustApiCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = Encoding.ASCII.GetBytes(api.SelfSignedCertificatePem!) },
};
await using CurlClient client = CurlClient.Create();

switch (scenario)
{
    case "fetch":
        await CallApiAsync(clientSecret: "s3cret");
        break;
    case "what-is-sent":
        await CallApiAsync(clientSecret: "s3cret");
        Console.Write(tokenServer.LastRequest);
        break;
    case "cached":
    case "expired":
    case "no-cache":
        await CallApiAsync(clientSecret: "s3cret");
        await CallApiAsync(clientSecret: "s3cret");
        Console.WriteLine($"tokens handed out: {tokenServer.TokensHandedOut}");
        break;
    case "scope":
        await CallApiAsync(clientSecret: "s3cret");
        await CallApiAsync(clientSecret: "s3cret", scope: "read");
        Console.WriteLine($"tokens handed out: {tokenServer.TokensHandedOut}");
        Console.Write(tokenServer.LastRequest);
        break;
    case "wrong-secret":
        await CallApiAsync(clientSecret: "wrong");
        break;
    case "no-client-id":
        await CallApiAsync(clientSecret: "s3cret", clientId: null);
        break;
}

return 0;

// One call to the API. The extension options are curl's --oauth2-client-credentials and its
// companions, named as curl --extended-help names them, with a null value for a flag.
async Task CallApiAsync(string clientSecret, string? clientId = "app", string? scope = null)
{
    List<KeyValuePair<string, string?>> oauth2Options =
    [
        new("oauth2-client-credentials", tokenServer.TokenEndpoint),
        new("oauth2-client-secret", clientSecret),
        new("oauth2-token-cache", tokenCacheFolder),
    ];
    if (clientId is not null)
    {
        oauth2Options.Add(new("oauth2-client-id", clientId));
    }

    if (scope is not null)
    {
        oauth2Options.Add(new("oauth2-scope", scope));
    }

    var request = new CurlRequest(HttpMethod.Get, $"{api.BoundUrl}hello.txt") { ExtensionOptions = [.. oauth2Options], Tls = trustApiCertificate };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string text = await new StreamReader(body).ReadToEndAsync();
        Console.Write($"status {response.StatusCode}: {text}");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{failure.Code}: {failure.Message}");
        Console.WriteLine($"requests the API received: {api.Exchanges.Count}");
    }
}

// A token endpoint for tests: it knows one client, app with the secret s3cret, and one grant,
// client_credentials. It answers every good request with the one token the API holds.
sealed class StandInTokenServer : IAsyncDisposable
{
    private const string ApiToken = "t0ken-from-the-server";
    private readonly HttpListener listener = new();
    private readonly Task serving;
    private readonly int expiresInSeconds;

    public StandInTokenServer(int tokenExpiresInSeconds)
    {
        expiresInSeconds = tokenExpiresInSeconds;
        int port = FindFreePort();
        TokenEndpoint = $"http://127.0.0.1:{port}/token";
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();
        serving = ServeAsync();
    }

    public string TokenEndpoint { get; }

    public int TokensHandedOut { get; private set; }

    /// <summary>The last token request: the Authorization scheme, then the form body.</summary>
    public string LastRequest { get; private set; } = "";

    public async ValueTask DisposeAsync()
    {
        listener.Stop();
        try
        {
            await serving;
        }
        catch (HttpListenerException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private static int FindFreePort()
    {
        var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        int port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }

    private async Task ServeAsync()
    {
        while (listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await listener.GetContextAsync();
            }
            catch (Exception stopped) when (stopped is HttpListenerException or ObjectDisposedException)
            {
                return;
            }

            try
            {
                await AnswerAsync(context);
            }
            catch (Exception failure)
            {
                Console.Error.WriteLine($"stand-in failed: {failure}");
                context.Response.Abort();
            }
        }
    }

    private async Task AnswerAsync(HttpListenerContext context)
    {
        string form = await new StreamReader(context.Request.InputStream).ReadToEndAsync();
        string authorization = context.Request.Headers["Authorization"] ?? "";
        LastRequest = $"{authorization.Split(' ')[0]}\n{form}\n";

        (int status, string answer) = Judge(authorization, form);
        byte[] json = Encoding.UTF8.GetBytes(answer);
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json";
        context.Response.Headers["Cache-Control"] = "no-store";
        await context.Response.OutputStream.WriteAsync(json);
        context.Response.Close();
    }

    private (int Status, string Answer) Judge(string authorization, string form)
    {
        string[] pair = authorization.Split(' ');
        string credentials = pair.Length == 2 && pair[0] == "Basic"
            ? Encoding.UTF8.GetString(Convert.FromBase64String(pair[1]))
            : "";
        if (credentials != "app:s3cret")
        {
            return (401, """{"error":"invalid_client","error_description":"unknown client or wrong secret"}""");
        }

        string[] fields = form.Split('&');
        if (!fields.Contains("grant_type=client_credentials"))
        {
            return (400, """{"error":"unsupported_grant_type"}""");
        }

        TokensHandedOut++;
        return (200, $$"""{"access_token":"{{ApiToken}}","token_type":"Bearer","expires_in":{{expiresInSeconds}}}""");
    }
}
