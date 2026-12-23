// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Logs in to Cloud Storage with an HMAC key and with an OAuth token, refuses the wrong ones, and shows that
// writes need AllowUploads, with Curl.Api against two Surl.Api servers in one process. Run: dotnet run program.cs
#:package Surly.Surl.Api@0.4.0-preview.29
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Surl.Api;

await using SurlServer readOnlyServer = await StartStorageServerAsync(allowsUploads: false);
await using SurlServer writableServer = await StartStorageServerAsync(allowsUploads: true);

await using CurlClient client = CurlClient.Create();
var trustTheServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = File.ReadAllBytes("server.pem") },
};

const string HelloObject = "gs://photos/hello.txt";
await SendAsync("hmac", readOnlyServer, HelloObject, HmacKey("GOOGTESTKEY", "s3cret"));
await SendAsync("bearer", readOnlyServer, HelloObject, OAuthToken("ya29.t0ken"));
await SendAsync("wrong secret", readOnlyServer, HelloObject, HmacKey("GOOGTESTKEY", "wrong"));
await SendAsync("unknown key", readOnlyServer, HelloObject, HmacKey("GOOGOTHERKEY", "s3cret"));
await SendAsync("unknown token", readOnlyServer, HelloObject, OAuthToken("ya29.other"));
await SendAsync("no login", readOnlyServer, HelloObject, new CurlAuthenticationOptions());

// A put goes over https:// to Google's host, as any HTTP client sends it, with the token. Over https:// a
// refusal is an ordinary response, not an exception.
const string PhotosOnGooglesHost = "https://storage.googleapis.com/photos/";
await SendAsync("uploads off bearer", readOnlyServer, PhotosOnGooglesHost + "note.txt", OAuthToken("ya29.t0ken"), "a note");
await SendAsync("uploads on bearer", writableServer, PhotosOnGooglesHost + "note.txt", OAuthToken("ya29.t0ken"), "a note");
await SendAsync("uploads on unknown token", writableServer, PhotosOnGooglesHost + "other.txt", OAuthToken("ya29.other"), "a note");

// The accepted put is an object in the writable server's store; the refused ones left nothing.
await ShowWhatIsStoredAsync("writable", writableServer, "note.txt");
await ShowWhatIsStoredAsync("main", readOnlyServer, "note.txt");
await ShowWhatIsStoredAsync("writable", writableServer, "other.txt");
return 0;

// Two servers on the same object, in memory. Both hold two accounts: an HMAC key pair, and an empty name
// whose password is an OAuth token. The writable one also allows uploads. server.pem and server.key are in
// the folder.
Task<SurlServer> StartStorageServerAsync(bool allowsUploads)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "gs://127.0.0.1:0" },
        CertificateFile = "server.pem",
        KeyFile = "server.key",
        AllowUploads = allowsUploads,
    };
    options.Accounts.Add(new SurlAccount("GOOGTESTKEY", "s3cret"));
    options.Accounts.Add(new SurlAccount("", "ya29.t0ken"));
    options.Files["photos/hello.txt"] = "hello from surl\n"u8.ToArray();
    return SurlServer.StartAsync(options);
}

CurlAuthenticationOptions HmacKey(string accessKey, string secret)
{
    return new CurlAuthenticationOptions { UserName = accessKey, Password = secret };
}

// Over a gs:// URL the token alone is sent as Bearer; over https:// the method must be named as well.
CurlAuthenticationOptions OAuthToken(string token)
{
    return new CurlAuthenticationOptions
    {
        XOAuth2Bearer = token,
        HttpAuthentication = HttpAuthenticationMethods.Bearer,
    };
}

// One request, a get, or a put when there is a body. An answer prints its status and body, or the error code
// in an error body; a gs:// refusal throws CurlException, named from the status and error code in the message.
async Task SendAsync(string label, SurlServer server, string url, CurlAuthenticationOptions login, string? upload = null)
{
    bool isUpload = upload is not null;
    var request = new CurlRequest(isUpload ? HttpMethod.Put : HttpMethod.Get, url)
    {
        Network = new CurlNetworkOptions { ConnectTo = [$"::127.0.0.1:{server.BoundUrl.Port}"] },
        Tls = trustTheServerCertificate,
        Authentication = login,
        Body = isUpload ? Encoding.UTF8.GetBytes(upload!) : null,
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string bodyText = (await new StreamReader(body).ReadToEndAsync()).TrimEnd();
        Match errorCode = Regex.Match(bodyText, @"<Code>(\w+)</Code>");
        string shown = errorCode.Success ? errorCode.Groups[1].Value : bodyText;
        Console.WriteLine($"{label}: {response.StatusCode} {shown}");
    }
    catch (CurlException failure)
    {
        Match statusAndErrorCode = Regex.Match(failure.Message, @"returned error (\d+): (\w+)");
        string status = statusAndErrorCode.Groups[1].Value;
        string errorCode = statusAndErrorCode.Groups[2].Value;
        Console.WriteLine($"{label}: {failure.Code} {status} {errorCode}");
    }
}

async Task ShowWhatIsStoredAsync(string label, SurlServer server, string objectName)
{
    try
    {
        SurlFileContents stored = await server.Files.ReadAsync($"/photos/{objectName}");
        string storedText = Encoding.UTF8.GetString(stored.Bytes.Span).TrimEnd();
        Console.WriteLine($"stored {label} {objectName}: {storedText}");
    }
    catch (SurlNotFoundException)
    {
        Console.WriteLine($"stored {label} {objectName}: nothing");
    }
}
