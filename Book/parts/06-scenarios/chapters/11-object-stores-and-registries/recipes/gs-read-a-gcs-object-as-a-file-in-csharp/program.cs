// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test that objects written through Cloud Storage can be read as files: Surl.Api serves one store as gs://
// and https://, Curl.Api writes through gs:// and reads over https://. server.pem and server.key are in the folder.
// Run: dotnet run program.cs [-- <case>]
//   write-and-read (default)  put an object through gs://, read it over https://, read the stored file
//   no-trailing-newline       an object whose last byte is not a newline
//   nested-name               an object name with slashes
//   file-is-an-object         an object that was already in the store, read through gs://
//   put-with-the-token        a put with the OAuth token, read with the HMAC key pair over https://
//   content-type              the Content-Type of an object read over https://
//   https-needs-a-login       a read over https:// with no login
//   wrong-secret              a put signed with the wrong secret
//   refused-is-not-written    the same refused put, then a read of the name
//   missing-object            a get of a name that holds nothing
//   uploads-off               a put to a server with AllowUploads off
//   uploads-off-reads         reads from that server
#:package Surly.Surl.Api@0.4.0-preview.28
#:package Surly.Curl.Api@0.4.0-preview.29

using System.Text;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Surl.Api;

string scenario = args.Length > 0 ? args[0] : "write-and-read";
byte[] greeting = "hello from gcs\n"u8.ToArray();

await using SurlServer server = await StartTheStoreAsync();

// BoundUrls holds one address per listen URL, in order: gs:// first, https:// second.
int gsPort = server.BoundUrls[0].Port;
string https = $"https://127.0.0.1:{server.BoundUrls[1].Port}";

await using CurlClient client = CurlClient.Create();
var trustTheServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = File.ReadAllBytes("server.pem") },
};
var routeToTheServer = new CurlNetworkOptions { ConnectTo = [$"::127.0.0.1:{gsPort}"] };

switch (scenario)
{
    case "no-trailing-newline":
        await CompareAnObjectWithoutATrailingNewlineAsync();
        break;
    case "nested-name":
        await ReadANestedNameAsync();
        break;
    case "file-is-an-object":
        Console.WriteLine(await DescribeAsync("get", () => GetAsync("gs://photos/seed.txt", HmacKey())));
        break;
    case "put-with-the-token":
        Console.WriteLine(await DescribeAsync("put", () => PutAsync("gs://photos/by-token.txt", greeting, OAuthToken())));
        Console.WriteLine(await DescribeAsync("read", () => GetAsync($"{https}/photos/by-token.txt", BasicLogin())));
        break;
    case "content-type":
        ObjectAnswer seed = await GetAsync($"{https}/photos/seed.txt", OAuthToken());
        Console.WriteLine($"Content-Type: {seed.ContentType}");
        break;
    case "https-needs-a-login":
        ObjectAnswer withoutLogin = await GetAsync($"{https}/photos/seed.txt", new CurlAuthenticationOptions());
        Console.WriteLine($"read with no login: {withoutLogin.Status}");
        break;
    case "wrong-secret":
        Console.WriteLine(await DescribeAsync("put", () => PutAsync("gs://photos/refused.txt", greeting, HmacKey("wrong"))));
        break;
    case "refused-is-not-written":
        await ShowThatARefusedPutWritesNothingAsync();
        break;
    case "missing-object":
        Console.WriteLine(await DescribeAsync("get", () => GetAsync("gs://photos/missing.txt", HmacKey())));
        break;
    case "uploads-off":
        Console.WriteLine(await DescribeAsync("put", () => PutAsync("gs://photos/note.txt", greeting, HmacKey())));
        break;
    case "uploads-off-reads":
        Console.WriteLine(await DescribeAsync("gs get", () => GetAsync("gs://photos/seed.txt", HmacKey())));
        Console.WriteLine(await DescribeAsync("https get", () => GetAsync($"{https}/photos/seed.txt", BasicLogin())));
        break;
    default:
        await WriteThroughCloudStorageAndReadOverHttpsAsync();
        break;
}

return 0;

// One store, served as Cloud Storage and as HTTPS, with two logins: an HMAC key pair and an OAuth token.
async Task<SurlServer> StartTheStoreAsync()
{
    bool areUploadsOff = scenario.StartsWith("uploads-off");
    var options = new SurlServerOptions
    {
        ListenUrls = { "gs://127.0.0.1:0", "https://127.0.0.1:0" },
        CertificateFile = "server.pem",
        KeyFile = "server.key",
        AllowUploads = !areUploadsOff,
    };
    options.Accounts.Add(new SurlAccount("GOOGTESTKEY", "s3cret"));
    options.Accounts.Add(new SurlAccount("", "ya29.t0ken"));
    options.Files["photos/seed.txt"] = "already here\n"u8.ToArray();
    return await SurlServer.StartAsync(options);
}

CurlAuthenticationOptions HmacKey(string secret = "s3cret") => new()
{
    UserName = "GOOGTESTKEY",
    Password = secret,
};

CurlAuthenticationOptions OAuthToken() => new()
{
    XOAuth2Bearer = "ya29.t0ken",
    HttpAuthentication = HttpAuthenticationMethods.Bearer,
};

CurlAuthenticationOptions BasicLogin() => new()
{
    UserName = "GOOGTESTKEY",
    Password = "s3cret",
    HttpAuthentication = HttpAuthenticationMethods.Basic,
};

// The write goes through gs:// with the HMAC key pair, the read over https:// with the token.
async Task WriteThroughCloudStorageAndReadOverHttpsAsync()
{
    Console.WriteLine(await DescribeAsync("put", () => PutAsync("gs://photos/note.txt", greeting, HmacKey())));
    Console.WriteLine(await DescribeAsync("read", () => GetAsync($"{https}/photos/note.txt", OAuthToken())));
    SurlFileContents stored = await server.Files.ReadAsync("/photos/note.txt");
    Console.WriteLine($"stored: {Encoding.UTF8.GetString(stored.Bytes.Span).TrimEnd()}");
}

async Task CompareAnObjectWithoutATrailingNewlineAsync()
{
    byte[] lastLineUnended = "line one\nline two"u8.ToArray();
    await PutAsync("gs://photos/tail.txt", lastLineUnended, HmacKey());
    ObjectAnswer read = await GetAsync($"{https}/photos/tail.txt", OAuthToken());
    bool isIdenticalToTheUpload = read.Body.AsSpan().SequenceEqual(lastLineUnended);
    Console.WriteLine($"read {read.Body.Length} bytes, identical to the upload: {isIdenticalToTheUpload}");
}

async Task ReadANestedNameAsync()
{
    const string NestedPath = "/photos/2026/q1/report.txt";
    await PutAsync("gs://photos/2026/q1/report.txt", "q1 totals\n"u8.ToArray(), HmacKey());
    ObjectAnswer read = await GetAsync($"{https}{NestedPath}", OAuthToken());
    Console.Write($"read: {Encoding.UTF8.GetString(read.Body)}");
    SurlFileContents stored = await server.Files.ReadAsync(NestedPath);
    Console.WriteLine($"stored at {NestedPath}: {Encoding.UTF8.GetString(stored.Bytes.Span).TrimEnd()}");
}

async Task ShowThatARefusedPutWritesNothingAsync()
{
    Console.WriteLine(await DescribeAsync("put", () => PutAsync("gs://photos/refused.txt", greeting, HmacKey("wrong"))));
    ObjectAnswer read = await GetAsync($"{https}/photos/refused.txt", OAuthToken());
    Console.WriteLine($"read over https: {read.Status}");
    try
    {
        await server.Files.ReadAsync("/photos/refused.txt");
        Console.WriteLine("store: the object is there");
    }
    catch (SurlNotFoundException)
    {
        Console.WriteLine("store: no such object");
    }
}

// A request: gs:// goes to Google's host name, so it is routed to the server; https:// names the server.
CurlRequest BuildRequest(HttpMethod method, string url, CurlAuthenticationOptions login, byte[]? upload = null)
{
    bool isCloudStorage = url.StartsWith("gs:");
    return new CurlRequest(method, url)
    {
        Network = isCloudStorage ? routeToTheServer : null,
        Tls = trustTheServerCertificate,
        Authentication = login,
        Body = upload is null ? null : CurlContent.FromBytes(upload),
    };
}

// A put, answered with its status alone.
async Task<ObjectAnswer> PutAsync(string url, byte[] upload, CurlAuthenticationOptions login)
{
    CurlRequest request = BuildRequest(HttpMethod.Put, url, login, upload);
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    return new ObjectAnswer(response.StatusCode, [], "");
}

// A get: the status, the bytes and the Content-Type header.
async Task<ObjectAnswer> GetAsync(string url, CurlAuthenticationOptions login)
{
    CurlRequest request = BuildRequest(HttpMethod.Get, url, login);
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    using var bytes = new MemoryStream();
    await body.CopyToAsync(bytes);
    string contentType = response.Headers
        .FirstOrDefault(h => h.Key.Equals("Content-Type", StringComparison.OrdinalIgnoreCase))
        .Value ?? "";
    return new ObjectAnswer(response.StatusCode, bytes.ToArray(), contentType);
}

// One line for a call: its status and text, or, when a gs:// refusal throws, the status and error code from
// the exception's message.
async Task<string> DescribeAsync(string label, Func<Task<ObjectAnswer>> call)
{
    try
    {
        ObjectAnswer answer = await call();
        string text = Encoding.UTF8.GetString(answer.Body).TrimEnd();
        string textSuffix = text.Length > 0 ? $" {text}" : "";
        return $"{label}: {answer.Status}{textSuffix}";
    }
    catch (CurlException failure)
    {
        Match refusal = Regex.Match(failure.Message, @"returned error (\d+): (\w+)");
        string status = refusal.Groups[1].Value;
        string errorCode = refusal.Groups[2].Value;
        return $"{label}: {failure.Code} {status} {errorCode}";
    }
}

record ObjectAnswer(int Status, byte[] Body, string ContentType);
