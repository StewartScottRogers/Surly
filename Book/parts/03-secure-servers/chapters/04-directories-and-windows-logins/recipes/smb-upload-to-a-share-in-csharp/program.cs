// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
// Serves one directory over SMB and HTTP with Surl.Api, uploads to it over SMB with Curl.Api,
// and reads the file back over HTTP and SMB.
// Run: dotnet run program.cs -- allow    (also: closed, small)
#:package Surly.Surl.Api@0.4.0-preview.33
#:package Surly.Curl.Api@0.4.0-preview.31

using System.Text;
using Curl.Api;
using Curl.Api.Errors;
using Curl.Api.Options.Authentication;
using Surl.Api;

// allow: uploads on. closed: the default, read-only. small: uploads on, but only 10 bytes of them.
string mode = args[0];
bool shouldAllowUploads = mode != "closed";
bool isFileSizeCapped = mode == "small";
bool isUploadAllowedAndUncapped = mode == "allow";

// The served directory: each folder in it is an SMB share, so docs is one.
string root = Path.Combine(Path.GetTempPath(), "smb-upload-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(Path.Combine(root, "docs"));
string reportPath = Path.Combine(root, "docs", "report.txt");

// One server, two listeners on one directory. NTLMv1 is the login curl makes in an SMB session
// setup (--auth ntlmv1); Digest is the HTTP login.
var options = new SurlServerOptions
{
    ListenUrls = { "smb://127.0.0.1:0", "http://127.0.0.1:0" },
    DataDirectory = root,
    Accounts = { new SurlAccount("alice", "s3cret") },
    AuthenticationMethods = ["ntlmv1", "digest"],
    AllowUploads = shouldAllowUploads,
    MaxFileSize = isFileSizeCapped ? 10 : null,
};
await using SurlServer server = await SurlServer.StartAsync(options);
string smbReportUrl = server.BoundUrls[0] + "docs/report.txt";
string httpReportUrl = server.BoundUrls[1] + "docs/report.txt";

await using CurlClient client = CurlClient.Create();
var smbLogin = new CurlAuthenticationOptions { UserName = "alice", Password = "s3cret" };
var httpLogin = new CurlAuthenticationOptions
{
    UserName = "alice",
    Password = "s3cret",
    HttpAuthentication = HttpAuthenticationMethods.Digest,
};

Console.WriteLine($"upload: {await UploadAsync(client, smbReportUrl, "quarterly numbers\n", smbLogin)}");
Console.WriteLine($"on disk: {DescribeFileOnDisk(reportPath)}");
if (isUploadAllowedAndUncapped)
{
    Console.WriteLine($"read over HTTP: {await DownloadAsync(client, httpReportUrl, httpLogin)}");
}

Console.WriteLine($"read over SMB: {await DownloadAsync(client, smbReportUrl, smbLogin)}");
if (isUploadAllowedAndUncapped)
{
    Console.WriteLine($"upload again: {await UploadAsync(client, smbReportUrl, "revised numbers\n", smbLogin)}");
    Console.WriteLine($"read over SMB: {await DownloadAsync(client, smbReportUrl, smbLogin)}");
}

return 0;

// An upload is a PUT with a body. SMB has no status, so an upload that threw nothing is "stored".
static async Task<string> UploadAsync(CurlClient client, string url, string uploadText, CurlAuthenticationOptions login)
{
    var request = new CurlRequest(HttpMethod.Put, url)
    {
        Authentication = login,
        Body = Encoding.UTF8.GetBytes(uploadText),
    };
    try
    {
        await ReadBodyAsync(client, request);
        return "stored";
    }
    catch (CurlException failure)
    {
        return DescribeFailure(failure);
    }
}

// A download answers the body read back.
static async Task<string> DownloadAsync(CurlClient client, string url, CurlAuthenticationOptions login)
{
    var request = new CurlRequest(HttpMethod.Get, url) { Authentication = login };
    try
    {
        string body = await ReadBodyAsync(client, request);
        return body.Trim();
    }
    catch (CurlException failure)
    {
        return DescribeFailure(failure);
    }
}

static string DescribeFailure(CurlException failure) => $"CurlException {(int)failure.Code} {failure.Code}";

static async Task<string> ReadBodyAsync(CurlClient client, CurlRequest request)
{
    CurlResponse response = await client.SendAsync(request, CancellationToken.None);
    await using Stream body = response.Body;
    return await new StreamReader(body).ReadToEndAsync();
}

static string DescribeFileOnDisk(string filePath)
{
    if (!File.Exists(filePath))
    {
        return "no file";
    }

    return File.ReadAllText(filePath).Trim();
}
