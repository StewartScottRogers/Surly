// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of moving an app's uploads from HTTP PUT to S3: one in-process server serves one store over
// HTTPS and S3, the old client and the new one each upload, and the store and the recorded logins are read.
// Run: dotnet run uploads.cs [-- across|codes|refused|cutover]
//   (no argument) one upload each way, the bucket listed, the store and the logins read back
//   across        each upload read back over the other protocol
//   codes         the status of a first upload and of a replacing one, over each protocol
//   refused       an HTTP PUT with no login, an unsigned S3 put, and one signed with the wrong secret
//   cutover       a server that takes signed requests only
// server.pem and server.key come from setup: in recipe.yml.
#:package Surly.Surl.Api@0.4.0-preview.32
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;
using Surl.Output;
using Surl.Protocol.Abstractions;

const string AccessKeyId = "AKIAIOSFODNN7EXAMPLE";
const string RightSecret = "s3cret";
const string WrongSecret = "wrong";

string scenario = args.Length > 0 ? args[0] : "move";
bool isSignedOnly = scenario == "cutover";
byte[] report = "region,total\nnorth,1200\nsouth,950\n"u8.ToArray();
byte[] summary = "total\n2150\n"u8.ToArray();

// The server: one store, an s3:// listener for the new client and an https:// one for the old, one key
// pair for both, uploads on. "cutover" takes signed requests only.
var serverLog = new StringWriter();
var options = new SurlServerOptions
{
    ListenUrls = { "s3://127.0.0.1:0", "https://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    Accounts = { new SurlAccount(AccessKeyId, RightSecret) },
    AllowUploads = true,
    ListDirectories = true,
    RecordExchanges = true,
    Log = serverLog,
    LogLevel = LogLevel.Verbose,
};
if (isSignedOnly)
{
    options.AuthenticationMethods = new List<string> { "aws-sigv4" };
}

options.Files["uploads/readme.txt"] = "uploads land here\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);
string httpsRoot = server.BoundUrls[1].ToString();
var trustTheTestCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = File.ReadAllBytes("server.pem") },
};
await using CurlClient client = CurlClient.Create();

switch (scenario)
{
    case "move":
        await UploadOnceEachWayAsync();
        break;
    case "across":
        await ReadEachUploadOverTheOtherProtocolAsync();
        break;
    case "codes":
        await SendAsync("HTTP PUT, new", HttpMethod.Put, $"{httpsRoot}uploads/again.csv", report, RightSecret);
        await SendAsync("HTTP PUT, replacing", HttpMethod.Put, $"{httpsRoot}uploads/again.csv", report, RightSecret);
        await SendAsync("S3 put, new", HttpMethod.Put, "s3://uploads/twice.csv", summary, RightSecret);
        await SendAsync("S3 put, replacing", HttpMethod.Put, "s3://uploads/twice.csv", summary, RightSecret);
        break;
    case "refused":
        await SendAsync("HTTP PUT, no login", HttpMethod.Put, $"{httpsRoot}uploads/nobody.csv", report, secret: null);
        await SendAsync("S3 put, unsigned", HttpMethod.Put, "s3://uploads/nobody.csv", summary, secret: null);
        await SendAsync("S3 put, wrong secret", HttpMethod.Put, "s3://uploads/nobody.csv", summary, WrongSecret);
        Console.WriteLine($"store: nobody.csv {await CompareStoredAsync("nobody.csv", report)}");
        break;
    case "cutover":
        await SendAsync("old client, HTTP PUT report.csv", HttpMethod.Put, $"{httpsRoot}uploads/report.csv", report, RightSecret);
        Console.WriteLine($"store: report.csv {await CompareStoredAsync("report.csv", report)}");
        await SendAsync("new client, S3 put report.csv", HttpMethod.Put, "s3://uploads/report.csv", report, RightSecret);
        Console.WriteLine($"store: report.csv {await CompareStoredAsync("report.csv", report)}");
        break;
}

return 0;

// One upload each way, the bucket listed, then the store, the server's log and its judged logins.
async Task UploadOnceEachWayAsync()
{
    await SendAsync("old client, HTTP PUT report.csv", HttpMethod.Put, $"{httpsRoot}uploads/report.csv", report, RightSecret);
    await SendAsync("new client, S3 put summary.csv", HttpMethod.Put, "s3://uploads/summary.csv", summary, RightSecret);
    string? bucketListing = await SendAsync(label: null, HttpMethod.Get, "s3://uploads/", body: null, RightSecret);
    Console.Write(bucketListing);

    string reportStored = await CompareStoredAsync("report.csv", report);
    string summaryStored = await CompareStoredAsync("summary.csv", summary);
    Console.WriteLine($"store: report.csv {reportStored}, summary.csv {summaryStored}");

    IEnumerable<string> uploadedPaths = serverLog
        .ToString()
        .Split('\n')
        .Where(line => line.Contains("* PUT /"))
        .Select(UploadedPathInLogLine);
    Console.WriteLine($"uploads logged: {string.Join(", ", uploadedPaths)}");

    IEnumerable<LoginJudgedEvent> judgedLogins = server
        .FindEvents(new SurlEventQuery { Kind = SurlEventKind.LoginJudged })
        .Cast<LoginJudgedEvent>();
    foreach (LoginJudgedEvent login in judgedLogins)
    {
        Console.WriteLine($"login judged: {login.Scheme} {login.Mechanism} {login.Account}");
    }
}

// A log line "... * PUT /uploads/report.csv, ...": the path between the method and the comma.
static string UploadedPathInLogLine(string line)
{
    int pathStart = line.IndexOf("PUT /") + 4;
    int pathEnd = line.IndexOf(',');
    return line[pathStart..pathEnd];
}

async Task ReadEachUploadOverTheOtherProtocolAsync()
{
    await SendAsync(label: null, HttpMethod.Put, $"{httpsRoot}uploads/report.csv", report, RightSecret);
    await SendAsync(label: null, HttpMethod.Put, "s3://uploads/summary.csv", summary, RightSecret);
    string reportOverS3 = await SendAsync(label: null, HttpMethod.Get, "s3://uploads/report.csv", body: null, RightSecret) ?? "";
    string summaryOverHttps = await SendAsync(label: null, HttpMethod.Get, $"{httpsRoot}uploads/summary.csv", body: null, RightSecret) ?? "";

    bool isReportIdentical = reportOverS3 == Encoding.UTF8.GetString(report);
    bool isSummaryIdentical = summaryOverHttps == Encoding.UTF8.GetString(summary);
    Console.WriteLine($"HTTP upload read over S3: {(isReportIdentical ? "identical" : "DIFFERENT")}");
    Console.WriteLine($"S3 upload read over HTTPS: {(isSummaryIdentical ? "identical" : "DIFFERENT")}");
}

// One request: an https:// URL logs in with the key pair as user and password (Basic over TLS), an s3://
// URL is signed with it and sent to the server's s3 port. A label prints the status or the refusal; the
// body comes back as text.
async Task<string?> SendAsync(string? label, HttpMethod method, string url, byte[]? body, string? secret)
{
    bool isS3 = url.StartsWith("s3:");
    var request = new CurlRequest(method, url)
    {
        Tls = trustTheTestCertificate,
        Network = isS3 ? new CurlNetworkOptions { ConnectTo = [$"::127.0.0.1:{server.BoundUrl.Port}"] } : null,
        Authentication = secret is null ? null : new CurlAuthenticationOptions { UserName = AccessKeyId, Password = secret },
        Body = body,
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream responseBody = response.Body;
        string text = await new StreamReader(responseBody).ReadToEndAsync();
        if (label is not null)
        {
            Console.WriteLine($"{label}: {response.StatusCode}");
        }

        return text;
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{label}: {(int)failure.Code} {failure.Code} ({failure.Message})");
        return null;
    }
}

// What the store holds under /uploads: the same bytes, other bytes, or nothing.
async Task<string> CompareStoredAsync(string name, byte[] expected)
{
    try
    {
        SurlFileContents stored = await server.Files.ReadAsync($"/uploads/{name}");
        bool isIdentical = stored.Bytes.Span.SequenceEqual(expected);
        return isIdentical ? "identical" : "DIFFERENT";
    }
    catch (SurlNotFoundException)
    {
        return "absent";
    }
}
