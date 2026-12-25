// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// A test of an S3 client's signing: put, list and delete with one key pair, then the same steps
// with a wrong secret, against an in-process Surl.Api server. server.pem and server.key are in the folder.
// Run: dotnet run program.cs [-- <case>]
//   (none)           the run with the right secret, then each step with the wrong one (the default)
//   s3-delete        a DELETE on an s3:// URL, with the wrong secret and the right one
//   read-only        the run against a server with uploads off
#:package Surly.Surl.Api@0.4.0-preview.35
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using System.Text.RegularExpressions;
using Curl.Api;
using Curl.Api.Errors;
using Surl.Api;

const string AccessKey = "AKIAIOSFODNN7EXAMPLE";
const string BucketUrl = "https://reports.s3.us-east-1.amazonaws.com/";

string testCase = args.Length > 0 ? args[0] : "run";

// The server: one key pair, uploads (unless read-only) and listings on, and one report already in the bucket.
var options = new SurlServerOptions
{
    ListenUrls = { "s3://127.0.0.1:0" },
    CertificateFile = "server.pem",
    KeyFile = "server.key",
    Accounts = { new SurlAccount(AccessKey, "s3cret") },
    AllowUploads = testCase != "read-only",
    ListDirectories = true,
};
options.Files["reports/2026-q2.csv"] = "region,total\nnorth,1100\n"u8.ToArray();
await using SurlServer server = await SurlServer.StartAsync(options);

await using CurlClient client = CurlClient.Create();
var sendEveryHostToTheServer = new CurlNetworkOptions { ConnectTo = [$"::127.0.0.1:{server.BoundUrl.Port}"] };
var trustTheServerCertificate = new CurlTlsOptions
{
    Origin = new CurlTlsPeerOptions { CertificateAuthorityBlob = File.ReadAllBytes("server.pem") },
};

if (testCase == "s3-delete")
{
    await DeleteOverAnS3UrlAsync();
    return 0;
}

// The run: put this quarter's report, list, delete last quarter's, list. First with a wrong secret, then the right one.
string[] secretsToTry = ["wrong", "s3cret"];
foreach (string secret in secretsToTry)
{
    await RunTheStepsAsync(secret);
}

return 0;

async Task DeleteOverAnS3UrlAsync()
{
    await StepAsync("delete over s3://, wrong secret", HttpMethod.Delete, "s3://reports/2026-q2.csv", "wrong");
    await StepAsync("delete over s3://", HttpMethod.Delete, "s3://reports/2026-q2.csv", "s3cret");
    SurlFolderPage objectsLeft = await server.Files.ListAsync("/reports");
    Console.WriteLine($"store: {objectsLeft.Entries.Count} objects");
}

async Task RunTheStepsAsync(string secret)
{
    Console.WriteLine($"-- secret {secret}");
    await StepAsync("put", HttpMethod.Put, "s3://reports/2026-q3.csv", secret, "region,total\nnorth,1200\n");
    await StepAsync("list", HttpMethod.Get, "s3://reports/", secret);
    await StepAsync("delete", HttpMethod.Delete, BucketUrl + "2026-q2.csv", secret);
    await StepAsync("list", HttpMethod.Get, "s3://reports/", secret);

    // What the server holds after the run, read from its store rather than over S3.
    SurlFolderPage page = await server.Files.ListAsync("/reports");
    IEnumerable<string> objectNames = page.Entries.Select(entry => entry.Name);
    Console.WriteLine($"store: {string.Join(", ", objectNames)}");
}

// One signed request. s3:// URLs are signed from the login alone; the https:// DELETE names AwsSigV4.
async Task StepAsync(string label, HttpMethod method, string url, string secret, string? upload = null)
{
    bool isHttpsUrl = url.StartsWith("https:");
    var request = new CurlRequest(method, url)
    {
        Network = sendEveryHostToTheServer,
        Tls = trustTheServerCertificate,
        Authentication = new CurlAuthenticationOptions
        {
            UserName = AccessKey,
            Password = secret,
            AwsSigV4 = isHttpsUrl ? "aws:amz:us-east-1:s3" : null,
        },
        Body = upload is null ? null : Encoding.UTF8.GetBytes(upload),
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        await using Stream body = response.Body;
        string bodyText = await new StreamReader(body).ReadToEndAsync();
        Console.WriteLine($"{label}: {response.StatusCode} {DescribeBody(bodyText)}".TrimEnd());
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{label}: {failure.Code} {failure.Message}");
    }
}

// An https:// answer carries an S3 error document; s3:// listings are one key a line.
string DescribeBody(string bodyText)
{
    Match errorCode = Regex.Match(bodyText, "<Code>(\\w+)</Code>");
    if (errorCode.Success)
    {
        return errorCode.Groups[1].Value;
    }

    string[] keys = bodyText.Split('\n', StringSplitOptions.RemoveEmptyEntries);
    return string.Join(" ", keys);
}
