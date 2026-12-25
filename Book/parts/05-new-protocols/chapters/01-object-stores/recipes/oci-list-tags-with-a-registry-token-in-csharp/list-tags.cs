// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A deploy tool's tag listing, tested against an in-process registry: it logs in at the token
// endpoint with Basic for a token scoped to pull the repository, then asks for the tag list with
// the token as a Bearer credential.
// Run: dotnet run list-tags.cs [-- <case>]
//   (no argument)  a token, then the tag list
//   no-token       the tag list with no token
//   password       the tag list with the password sent as Basic
//   wrong          a wrong password at the token endpoint
//   scope          a token scoped to another repository
//   pages          the tag list two at a time, following the Link header
//   anonymous      a registry with AllowAnonymous and no account, listed with no token
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using System.Text.Json;
using Curl.Api;
using Curl.Api.Options.Authentication;
using Surl.Api;

const string TagListPath = "/v2/demo/app/tags/list";
const string ManifestDigest = "sha256:267a1a95fbd5b9ea80c16d403cfb6c46dfa46b3abc615dafa13acb32e452c275";
const string Manifest = "{\"schemaVersion\":2,\"mediaType\":\"application/vnd.oci.image.manifest.v1+json\",\"config\":{\"mediaType\":\"application/vnd.oci.empty.v1+json\",\"digest\":\"sha256:44136fa355b3678a1146ad16f7e8649e94fb4fc21fe77e8310c060f61caaff8a\",\"size\":2},\"layers\":[{\"mediaType\":\"text/plain\",\"digest\":\"sha256:33984613b0129bf0f7350dad5e7e372ccbfd585857d4cc9da2f1e333ac5b7603\",\"size\":13}]}\n";

string scenario = args.Length > 0 ? args[0] : "";
bool isAnonymous = scenario == "anonymous";

await using SurlServer server = await StartRegistryAsync();
string registryUrl = $"https://127.0.0.1:{server.BoundUrl.Port}";

// The client trusts exactly the certificate the server made, so verification stays on.
var trustTheServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = Encoding.ASCII.GetBytes(server.SelfSignedCertificatePem!) },
};
await using CurlClient client = CurlClient.Create();
string password = scenario == "wrong" ? "wrong" : "s3cret";
var basicLogin = new CurlAuthenticationOptions
{
    UserName = "alice",
    Password = password,
    HttpAuthentication = HttpAuthenticationMethods.Basic,
};

return scenario switch
{
    "no-token" => await ShowTheChallengeWithNoTokenAsync(),
    "anonymous" => await ListTheTagsAnonymouslyAsync(),
    "password" => await ListTheTagsWithThePasswordAsBasicAsync(),
    _ => await ListTheTagsWithATokenAsync(),
};

// The registry: TLS with a certificate it makes, one account (none when anonymous), and the repository demo/app seeded
// as an OCI image layout in memory, one manifest under three tags.
Task<SurlServer> StartRegistryAsync()
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "oci://127.0.0.1:0" },
        SelfSigned = true,
        AllowAnonymous = isAnonymous,
    };
    if (!isAnonymous)
    {
        options.Accounts.Add(new SurlAccount("alice", "s3cret"));
    }

    string manifestBlobName = ManifestDigest["sha256:".Length..];
    options.Files["demo/app/oci-layout"] = "{\"imageLayoutVersion\":\"1.0.0\"}"u8.ToArray();
    options.Files[$"demo/app/blobs/sha256/{manifestBlobName}"] = Encoding.ASCII.GetBytes(Manifest);
    options.Files["demo/app/index.json"] = Encoding.ASCII.GetBytes(ImageIndexWithTags("latest", "1.0", "1.1"));
    return SurlServer.StartAsync(options);
}

// The index points each tag at the one manifest.
string ImageIndexWithTags(params string[] tags)
{
    IEnumerable<string> manifestEntries = tags.Select(tag =>
        $"{{\"mediaType\":\"application/vnd.oci.image.manifest.v1+json\",\"digest\":\"{ManifestDigest}\",\"size\":359,\"annotations\":{{\"org.opencontainers.image.ref.name\":\"{tag}\"}}}}");
    return "{\"schemaVersion\":2,\"mediaType\":\"application/vnd.oci.image.index.v1+json\",\"manifests\":["
        + string.Join(",", manifestEntries)
        + "]}";
}

async Task<int> ShowTheChallengeWithNoTokenAsync()
{
    (CurlResponse refused, _) = await GetAsync(TagListPath, login: null);
    Console.WriteLine($"{refused.StatusCode} {HeaderValue(refused, "WWW-Authenticate")}");
    return 0;
}

async Task<int> ListTheTagsAnonymouslyAsync()
{
    (CurlResponse listed, string tagList) = await GetAsync(TagListPath, login: null);
    Console.WriteLine($"{listed.StatusCode} {tagList}");
    return 0;
}

async Task<int> ListTheTagsWithThePasswordAsBasicAsync()
{
    (CurlResponse response, _) = await GetAsync(TagListPath, basicLogin);
    Console.WriteLine($"{response.StatusCode}");
    return 0;
}

// The token: a Basic login at the token endpoint, for a token scoped to pull the repository. Then the tag
// list with the token; with pages, two at a time, following each Link header.
async Task<int> ListTheTagsWithATokenAsync()
{
    string? token = await RequestATokenAsync();
    if (token is null)
    {
        return 1;
    }

    var bearerLogin = new CurlAuthenticationOptions { XOAuth2Bearer = token, HttpAuthentication = HttpAuthenticationMethods.Bearer };
    string? nextPage = scenario == "pages" ? $"{TagListPath}?n=2" : TagListPath;
    int lastStatus = 0;
    while (nextPage is not null)
    {
        (CurlResponse listed, string tagList) = await GetAsync(nextPage, bearerLogin);
        lastStatus = (int)listed.StatusCode;
        string? link = HeaderValue(listed, "Link");
        string linkLine = link is null ? "" : $"\nLink: {link}";
        Console.WriteLine($"{lastStatus} {tagList}{linkLine}");
        nextPage = link?.Split('<', '>')[1];
    }

    bool isListed = lastStatus == 200;
    return isListed ? 0 : 1;
}

async Task<string?> RequestATokenAsync()
{
    string scope = scenario == "scope" ? "repository:other/app:pull" : "repository:demo/app:pull";
    (CurlResponse issued, string answer) = await GetAsync($"/token?service=surl&scope={scope}", basicLogin);
    if (issued.StatusCode != 200)
    {
        Console.WriteLine($"token endpoint: {issued.StatusCode}, no token");
        return null;
    }

    using JsonDocument json = JsonDocument.Parse(answer);
    string token = json.RootElement.GetProperty("token").GetString()!;
    JsonElement secondsValid = json.RootElement.GetProperty("expires_in");
    Console.WriteLine($"token endpoint: {issued.StatusCode}, a token good for {secondsValid} s");
    return token;
}

async Task<(CurlResponse Response, string Body)> GetAsync(string path, CurlAuthenticationOptions? login)
{
    var request = new CurlRequest(HttpMethod.Get, registryUrl + path)
    {
        Tls = trustTheServerCertificate,
        Authentication = login,
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string bodyText = await new StreamReader(body).ReadToEndAsync();
    return (response, bodyText);
}

static string? HeaderValue(CurlResponse response, string name)
{
    return response.Headers
        .Where(header => header.Key.Equals(name, StringComparison.OrdinalIgnoreCase))
        .Select(header => header.Value)
        .FirstOrDefault();
}
