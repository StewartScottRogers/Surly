// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Calls a DPoP-protected API through Curl.Api and replays a proof. Run: dotnet run program.cs -- MODE GATE-PORT
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using Curl.Api;

string mode = args[0];
string gate = $"https://127.0.0.1:{args[1]}";
const string Token = "t0ken-bound-to-a-key";

// The client trusts exactly the certificate the API's two listeners share, so TLS verification stays on.
var trustServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityFile = "server.pem" },
};
await using CurlClient client = CurlClient.Create();

switch (mode)
{
    case "fetch":
        await PrintAsync(await SendAsync(DpopRequest("hello.txt", "dpop.pem", Token)));
        break;

    case "challenge":
        await GetTextAsync("gate/log"); // empties the log of earlier cases
        await SendAsync(DpopRequest("hello.txt", "dpop.pem", Token));
        Console.Write(await GetTextAsync("gate/log"));
        break;

    case "same-run":
        await GetTextAsync("gate/log"); // empties the log of earlier cases
        await SendAsync(DpopRequest("hello.txt", "dpop.pem", Token));
        await SendAsync(DpopRequest("hello.txt", "dpop.pem", Token));
        Console.Write(await GetTextAsync("gate/log"));
        break;

    case "proof":
        await SendAsync(DpopRequest("hello.txt?lang=en", "dpop.pem", Token));
        Console.Write(await GetTextAsync("gate/proof"));
        break;

    case "replay":
        // The proof the gate took a moment ago, sent again by hand: the token, the key and the nonce are all
        // still right, and only the proof's identifier is spent.
        await SendAsync(DpopRequest("hello.txt", "dpop.pem", Token));
        string spentProof = (await GetTextAsync("gate/last-proof")).Trim();
        var replay = new CurlRequest(HttpMethod.Get, $"{gate}/hello.txt")
        {
            Headers = [new("Authorization", $"DPoP {Token}"), new("DPoP", spentProof)],
            Tls = trustServerCertificate,
        };
        await PrintAsync(await SendAsync(replay), showChallenge: true);
        break;

    case "no-proof":
        // The token alone, as a Bearer token: no ExtensionOptions, so no proof and no DPoP scheme.
        var bearerOnly = new CurlRequest(HttpMethod.Get, $"{gate}/hello.txt")
        {
            Authentication = new CurlAuthenticationOptions { XOAuth2Bearer = Token },
            Tls = trustServerCertificate,
        };
        await PrintAsync(await SendAsync(bearerOnly), showChallenge: true);
        break;

    case "wrong-token":
        await PrintAsync(await SendAsync(DpopRequest("hello.txt", "dpop.pem", "not-the-token")));
        break;

    case "no-key":
        await PrintRefusalAsync(DpopRequest("hello.txt", "missing.pem", Token));
        break;

    case "public-key":
        await PrintRefusalAsync(DpopRequest("hello.txt", "public.pem", Token));
        break;

    case "no-value":
        var noKey = new CurlRequest(HttpMethod.Get, $"{gate}/hello.txt")
        {
            ExtensionOptions = [new("dpop", null)],
            Tls = trustServerCertificate,
        };
        await PrintRefusalAsync(noKey);
        break;

    case "unknown-option":
        var misspelt = new CurlRequest(HttpMethod.Get, $"{gate}/hello.txt")
        {
            ExtensionOptions = [new("dpops", "dpop.pem")],
            Tls = trustServerCertificate,
        };
        await PrintRefusalAsync(misspelt);
        break;
}

return 0;

// A GET with the token as the bearer token and "dpop" as the extension option naming the private key.
CurlRequest DpopRequest(string path, string keyFile, string token) =>
    new(HttpMethod.Get, $"{gate}/{path}")
    {
        Authentication = new CurlAuthenticationOptions { XOAuth2Bearer = token },
        ExtensionOptions = [new("dpop", keyFile)],
        Tls = trustServerCertificate,
    };

async Task<CurlResponse> SendAsync(CurlRequest request) =>
    await client.SendAsync(request, CancellationToken.None);

async Task<string> GetTextAsync(string path)
{
    var request = new CurlRequest(HttpMethod.Get, $"{gate}/{path}") { Tls = trustServerCertificate };
    CurlResponse response = await SendAsync(request);
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
}

// The status, the challenge if asked for, and the body of a 200.
async Task PrintAsync(CurlResponse response, bool showChallenge = false)
{
    await using Stream body = response.Body;
    string text = await new StreamReader(body).ReadToEndAsync();
    Console.Write(response.StatusCode);
    if (showChallenge)
    {
        foreach (var header in response.Headers.Where(h => h.Key.Equals("WWW-Authenticate", StringComparison.OrdinalIgnoreCase)))
        {
            Console.Write($" [{header.Value}]");
        }
    }

    Console.WriteLine(response.StatusCode == 200 ? $" {text.TrimEnd()}" : "");
}

// A request curl refuses before it sends anything throws a CurlException, which names the libcurl code.
async Task PrintRefusalAsync(CurlRequest request)
{
    try
    {
        await SendAsync(request);
        Console.WriteLine("sent");
    }
    catch (Curl.Api.Errors.CurlException refusal)
    {
        Console.WriteLine($"{refusal.Code}: {refusal.Message}");
    }
}
