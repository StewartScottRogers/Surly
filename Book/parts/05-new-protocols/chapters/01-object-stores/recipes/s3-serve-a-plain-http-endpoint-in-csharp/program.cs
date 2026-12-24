// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves S3 as plain HTTP with Surl.Api and reaches it with Curl.Api over http://, signed, in one process.
// Run: dotnet run program.cs
#:package Surly.Surl.Api@0.4.0-preview.30
#:package Surly.Curl.Api@0.4.0-preview.30

using System.Text;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;

// The read-only server's log is kept to read the start-up warning from.
var startUpLog = new StringWriter();
await using SurlServer readOnlyServer = await StartPlainHttpServerAsync(allowsUploads: false, startUpLog);
await using SurlServer writableServer = await StartPlainHttpServerAsync(allowsUploads: true, log: null);

// The start-up warning goes to the log, byte for byte as surl writes it.
string warning = startUpLog.ToString()
    .Split('\n')
    .First(line => line.Contains("--s3-plaintext"))
    .Trim();
Console.WriteLine($"warning: {warning}");

await ShowThatAnS3ListenerWithoutACertificateIsRefusedAsync();

await using CurlClient client = CurlClient.Create();

const string AccessKey = "AKIAIOSFODNN7EXAMPLE";
const string Upload = "uploaded over plain http\n";
await SendAsync("signed", readOnlyServer, PathStyleUrl(readOnlyServer, "photos/hello.txt"), SigV4Login(AccessKey, "s3cret"));
// An SDK that puts the bucket in the host name: ConnectTo sends the connection to the server.
await SendAsync("virtual host", readOnlyServer, "http://photos.s3.us-east-1.amazonaws.com/hello.txt", SigV4Login(AccessKey, "s3cret"));
await SendAsync("unsigned", readOnlyServer, PathStyleUrl(readOnlyServer, "photos/hello.txt"), new CurlAuthenticationOptions());
await SendAsync("wrong secret", readOnlyServer, PathStyleUrl(readOnlyServer, "photos/hello.txt"), SigV4Login(AccessKey, "wrong"));
await SendAsync("unknown key", readOnlyServer, PathStyleUrl(readOnlyServer, "photos/hello.txt"), SigV4Login("AKIAOTHEREXAMPLE", "s3cret"));
await SendAsync("missing key", readOnlyServer, PathStyleUrl(readOnlyServer, "photos/missing.txt"), SigV4Login(AccessKey, "s3cret"));
await SendAsync("uploads off", readOnlyServer, PathStyleUrl(readOnlyServer, "photos/up.txt"), SigV4Login(AccessKey, "s3cret"), Upload);
await SendAsync("uploads on", writableServer, PathStyleUrl(writableServer, "photos/up.txt"), SigV4Login(AccessKey, "s3cret"), Upload);

SurlFileContents stored = await writableServer.Files.ReadAsync("/photos/up.txt");
string storedText = Encoding.UTF8.GetString(stored.Bytes.Span).TrimEnd();
Console.WriteLine($"stored: {storedText}");

await ShowThatCurlsOwnS3UrlCannotReachItAsync();
return 0;

// Two servers on the same object, in memory, each one account. AdditionalArguments takes any surl option as
// surl's own words, here --s3-plaintext: no certificate is needed. The writable one also allows uploads.
Task<SurlServer> StartPlainHttpServerAsync(bool allowsUploads, TextWriter? log)
{
    var options = new SurlServerOptions
    {
        ListenUrls = { "s3://127.0.0.1:0" },
        AllowUploads = allowsUploads,
        AdditionalArguments = { "--s3-plaintext" },
        Log = log,
        LogLevel = LogLevel.Info,
    };
    options.Accounts.Add(new SurlAccount("AKIAIOSFODNN7EXAMPLE", "s3cret"));
    options.Files["photos/hello.txt"] = "hello from surl\n"u8.ToArray();
    return SurlServer.StartAsync(options);
}

// Without --s3-plaintext the same listen URL, with no certificate, is refused: surl would exit 58.
async Task ShowThatAnS3ListenerWithoutACertificateIsRefusedAsync()
{
    try
    {
        var optionsWithoutACertificate = new SurlServerOptions { ListenUrls = { "s3://127.0.0.1:0" } };
        await using SurlServer serverThatShouldNotStart = await SurlServer.StartAsync(optionsWithoutACertificate);
    }
    catch (SurlServerStartException failure)
    {
        string reason = Regex.Match(failure.Lines[0], @"^\(\d+\) s3://\S+ needs a certificate").Value;
        Console.WriteLine($"no certificate: exit {(int)failure.ExitCode}, {reason}");
    }
}

CurlAuthenticationOptions SigV4Login(string accessKey, string secret)
{
    return new CurlAuthenticationOptions
    {
        UserName = accessKey,
        Password = secret,
        AwsSigV4 = "aws:amz:us-east-1:s3",
    };
}

// An http:// URL on the loopback address, path style: the bucket is the first segment of the path.
string PathStyleUrl(SurlServer server, string path)
{
    return $"http://127.0.0.1:{server.BoundUrl.Port}/{path}";
}

// One request, a get, or a put when there is a body. Over http:// a refusal is an ordinary response, with the
// status and the S3 error code in its XML body, not an exception.
async Task SendAsync(string label, SurlServer server, string url, CurlAuthenticationOptions login, string? upload = null)
{
    bool isUpload = upload is not null;
    var request = new CurlRequest(isUpload ? HttpMethod.Put : HttpMethod.Get, url)
    {
        Network = new CurlNetworkOptions { ConnectTo = [$"::127.0.0.1:{server.BoundUrl.Port}"] },
        Authentication = login,
        Body = isUpload ? Encoding.UTF8.GetBytes(upload!) : null,
    };
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    string bodyText = (await new StreamReader(body).ReadToEndAsync()).TrimEnd();
    Match errorCode = Regex.Match(bodyText, @"<Code>(\w+)</Code>");
    string shown = errorCode.Success ? errorCode.Groups[1].Value : bodyText;
    Console.WriteLine($"{label}: {response.StatusCode} {shown}");
}

// curl's own s3:// URL is TLS from the first byte, so it cannot talk to the plain-HTTP listener.
async Task ShowThatCurlsOwnS3UrlCannotReachItAsync()
{
    var request = new CurlRequest(HttpMethod.Get, "s3://photos/hello.txt")
    {
        Network = new CurlNetworkOptions { ConnectTo = [$"::127.0.0.1:{readOnlyServer.BoundUrl.Port}"] },
        Authentication = SigV4Login(AccessKey, "s3cret"),
    };
    try
    {
        await client.SendAsync(request, CancellationToken.None);
        Console.WriteLine("s3 url: served");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"s3 url: {failure.Code}");
    }
}
